// =====================================================================================
//  PerformanceMonitor.cs   (TP4 - Part 4: measuring)
//  Responsibility: measure, from real execution,
//    - FPS and frame time (smoothed over a refresh window),
//    - PHYSICS STEP TIME: when "physics timing" is ON, the monitor switches the engine to
//      SimulationMode.Script and runs Physics.Simulate(fixedDeltaTime) itself inside a
//      Stopwatch. That time includes broad phase, narrow phase, solver AND the collision
//      callbacks dispatched during the step.
//    - main-thread CPU time through FrameTimingManager (may be unavailable: see README),
//    - number of tracked / awake rigidbodies, collision events per second,
//    - averaged summaries over a sampling window (used by the experiments).
//  Unity Stats window and Profiler remain the reference tools; this is the in-game mirror.
//
//  Cost notes: no per-frame allocations (arrays are reused; no LINQ, no string building).
// =====================================================================================
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace TP4
{
    [DefaultExecutionOrder(10000)] // FixedUpdate of this script runs after the other scripts' forces
    [DisallowMultipleComponent]
    public class PerformanceMonitor : MonoBehaviour
    {
        public struct Summary
        {
            public float Duration;
            public int Frames;
            public float AvgFps;
            public float AvgFrameMs;
            public float MaxFrameMs;
            public float AvgPhysicsMs;     // NaN when timing was not active
            public float MaxPhysicsMs;     // NaN when timing was not active
            public float AvgCpuMainMs;     // NaN when FrameTimingManager gives nothing
            public float CollisionsPerSecond;
            public float AvgAwakeBodies;
        }

        // ---- static registry (so any script can register without holding a reference) ----
        private static readonly List<Rigidbody> Tracked = new List<Rigidbody>(256);
        public static int CollisionEvents;
        public static void Register(Rigidbody rb) { if (rb != null && !Tracked.Contains(rb)) Tracked.Add(rb); }
        public static void Unregister(Rigidbody rb) { Tracked.Remove(rb); }
        public static void NotifyCollision() { CollisionEvents++; }

        public static PerformanceMonitor Instance { get; private set; }

        [SerializeField] private bool physicsTimingOnStart = false;
        [SerializeField] private float refreshInterval = 0.5f;

        // ---- live values for the HUD ----
        public float Fps { get; private set; }
        public float FrameMs { get; private set; }
        public float PhysicsMs { get; private set; } = float.NaN;
        public float CpuMainMs { get; private set; } = float.NaN;
        public float CollisionsPerSecond { get; private set; }
        public int BodiesTotal { get; private set; }
        public int BodiesAwake { get; private set; }
        public bool PhysicsTimingEnabled { get; private set; }

        // ---- window accumulators ----
        private float winTime; private int winFrames;
        private double winPhysicsSum; private int winPhysicsSteps;
        private int winCollisionsStart;

        // ---- sampling accumulators ----
        private bool sampling;
        private float sTime, sMaxFrame; private int sFrames;
        private double sPhysSum; private float sPhysMax; private int sPhysSteps;
        private double sCpuSum; private int sCpuCount;
        private double sAwakeSum; private int sAwakeCount;
        private int sCollisionsStart;

        private readonly Stopwatch stopwatch = new Stopwatch();
        private readonly FrameTiming[] timings = new FrameTiming[1];

        private void Awake()
        {
            Instance = this;
            winCollisionsStart = CollisionEvents;
        }

        private void Start() => SetPhysicsTiming(physicsTimingOnStart);

        private void OnDisable()
        {
            // Always give the engine back its normal automatic simulation.
            Physics.simulationMode = SimulationMode.FixedUpdate;
            if (Instance == this) Instance = null;
        }

        public void SetPhysicsTiming(bool enabled)
        {
            PhysicsTimingEnabled = enabled;
            Physics.simulationMode = enabled ? SimulationMode.Script : SimulationMode.FixedUpdate;
            if (!enabled) PhysicsMs = float.NaN;
        }

        public void TogglePhysicsTiming() => SetPhysicsTiming(!PhysicsTimingEnabled);

        // Physics must advance in FixedUpdate; here we drive it manually only to time it.
        private void FixedUpdate()
        {
            if (!PhysicsTimingEnabled) return;

            stopwatch.Restart();
            Physics.Simulate(Time.fixedDeltaTime);
            stopwatch.Stop();

            float ms = (float)stopwatch.Elapsed.TotalMilliseconds;
            winPhysicsSum += ms; winPhysicsSteps++;
            if (sampling)
            {
                sPhysSum += ms; sPhysSteps++;
                if (ms > sPhysMax) sPhysMax = ms;
            }
        }

        private void Update()
        {
            if (InputCompat.KeyDown(HotKey.TogglePhysicsTiming)) TogglePhysicsTiming();

            float dt = Time.unscaledDeltaTime;
            winTime += dt; winFrames++;

            // Main-thread CPU time (requires Player Settings > "Frame Timing Stats"; 0 otherwise).
            float cpu = float.NaN;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].cpuMainThreadFrameTime > 0.0)
                cpu = (float)timings[0].cpuMainThreadFrameTime;

            if (sampling)
            {
                sTime += dt; sFrames++;
                float frameMs = dt * 1000f;
                if (frameMs > sMaxFrame) sMaxFrame = frameMs;
                if (!float.IsNaN(cpu)) { sCpuSum += cpu; sCpuCount++; }
            }

            if (winTime >= refreshInterval) RefreshWindow(cpu);
        }

        private void RefreshWindow(float lastCpu)
        {
            Fps = winFrames / winTime;
            FrameMs = 1000f * winTime / winFrames;
            PhysicsMs = winPhysicsSteps > 0 ? (float)(winPhysicsSum / winPhysicsSteps) : float.NaN;
            CpuMainMs = lastCpu;
            CollisionsPerSecond = (CollisionEvents - winCollisionsStart) / winTime;

            int awake = 0;
            for (int i = 0; i < Tracked.Count; i++)
                if (Tracked[i] != null && !Tracked[i].IsSleeping()) awake++;
            BodiesTotal = Tracked.Count;
            BodiesAwake = awake;
            if (sampling) { sAwakeSum += awake; sAwakeCount++; }

            winTime = 0f; winFrames = 0; winPhysicsSum = 0; winPhysicsSteps = 0;
            winCollisionsStart = CollisionEvents;
        }

        // ------------------------------------------------------------------------------
        //  Sampling API (used by PhysicsExperimentManager)
        // ------------------------------------------------------------------------------
        public void StartSampling()
        {
            sTime = 0f; sFrames = 0; sMaxFrame = 0f;
            sPhysSum = 0; sPhysMax = 0f; sPhysSteps = 0;
            sCpuSum = 0; sCpuCount = 0; sAwakeSum = 0; sAwakeCount = 0;
            sCollisionsStart = CollisionEvents;
            sampling = true;
        }

        public Summary StopSampling()
        {
            sampling = false;
            float t = Mathf.Max(sTime, 0.0001f);
            return new Summary
            {
                Duration = sTime,
                Frames = sFrames,
                AvgFps = sFrames / t,
                AvgFrameMs = 1000f * t / Mathf.Max(sFrames, 1),
                MaxFrameMs = sMaxFrame,
                AvgPhysicsMs = sPhysSteps > 0 ? (float)(sPhysSum / sPhysSteps) : float.NaN,
                MaxPhysicsMs = sPhysSteps > 0 ? sPhysMax : float.NaN,
                AvgCpuMainMs = sCpuCount > 0 ? (float)(sCpuSum / sCpuCount) : float.NaN,
                CollisionsPerSecond = (CollisionEvents - sCollisionsStart) / t,
                AvgAwakeBodies = sAwakeCount > 0 ? (float)(sAwakeSum / sAwakeCount) : BodiesAwake
            };
        }
    }
}
