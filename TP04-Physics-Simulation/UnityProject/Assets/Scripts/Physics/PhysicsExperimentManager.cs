// =====================================================================================
//  PhysicsExperimentManager.cs   (TP4 - Part 4: collisions, forces, performance)
//  Responsibility: run three reproducible experiments inside the "TestCell" arena and
//  store the REAL measured results (nothing is hard-coded), with CSV export.
//
//   A  Object quantity      : 5 / 20 / 50 / 100 falling boxes & spheres (primitive colliders)
//   B  Collider geometry    : same N gears with Primitive Box, Compound Boxes, Convex Mesh
//                             (low detail), Convex Mesh (high detail), and primitives falling
//                             on a dense NON-convex static Mesh terrain.
//                             (Unity forbids non-convex MeshColliders on dynamic Rigidbodies,
//                              so non-convex is only tested as a static collider.)
//   C  Collision detection  : fast small spheres fired at a thin static wall and a thin
//                             (position-frozen) dynamic plate, for each Rigidbody
//                             Collision Detection mode. We count tunnelling.
//
//  Method for A/B/C: spawn -> warm-up -> sampling window -> average (PerformanceMonitor).
//  Physics timing is switched ON automatically during experiments.
// =====================================================================================
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace TP4
{
    public enum ExperimentKind { None, A_ObjectCount, B_ColliderGeometry, C_CollisionDetection }

    [System.Serializable]
    public class ExperimentResult
    {
        public string experiment;
        public string label;
        public int objects;
        public PerformanceMonitor.Summary summary;
        public string notes;
    }

    [DisallowMultipleComponent]
    public class PhysicsExperimentManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform arenaCenter;               // floor-level centre of the test cell
        [SerializeField] private PerformanceMonitor monitor;
        [SerializeField] private PhysicsMaterial unitMaterial;        // material of spawned objects
        [SerializeField] private Material unitVisualMaterial;

        [Header("Common")]
        [SerializeField] private float warmupSeconds = 0.5f;
        [SerializeField] private float sampleSeconds = 4f;
        [SerializeField] private int randomSeed = 1234;
        [Tooltip("ON: bodies never go to sleep, so the solver keeps working during the whole sample (stress test).")]
        [SerializeField] private bool disableSleeping = true;

        [Header("Experiment A")]
        [SerializeField] private int[] objectCounts = { 5, 20, 50, 100 };

        [Header("Experiment B")]
        [SerializeField] private int geometryObjectCount = 60;
        [SerializeField] private int lowDetailTeeth = 12;
        [SerializeField] private int highDetailTeeth = 96;
        [SerializeField] private int terrainResolution = 120;

        [Header("Experiment C")]
        [SerializeField] private float projectileSpeed = 60f;
        [SerializeField] private float projectileRadius = 0.04f;
        [SerializeField] private float wallThickness = 0.02f;
        [SerializeField] private float shotDuration = 1.5f;

        public bool IsRunning { get; private set; }
        public string Status { get; private set; } = "Idle";
        public ExperimentKind Current { get; private set; }
        public IReadOnlyList<ExperimentResult> Results => results;
        public string LastExportPath { get; private set; }

        private readonly List<ExperimentResult> results = new List<ExperimentResult>();
        private readonly List<GameObject> spawned = new List<GameObject>();
        private Transform container;
        private Coroutine routine;
        private bool timingBefore;
        private PerformanceMonitor.Summary lastSummary;

        private const float UnitMass = 0.3f;
        private const float GearOuter = 0.07f, GearRoot = 0.055f, GearThickness = 0.025f;

        private void Awake()
        {
            if (monitor == null) monitor = FindFirstObjectByType<PerformanceMonitor>();
            if (arenaCenter == null) arenaCenter = transform;
            if (unitVisualMaterial == null) unitVisualMaterial = ProceduralMeshes.CreateDefaultMaterial(new Color(0.85f, 0.55f, 0.15f));
            container = new GameObject("ExperimentObjects").transform;
            container.SetParent(arenaCenter, false);
        }

        private void Update()
        {
            if (IsRunning && InputCompat.KeyDown(HotKey.Cancel)) Cancel();
        }

        // ------------------------------------------------------------------ public API
        public void RunExperiment(ExperimentKind kind)
        {
            if (IsRunning || monitor == null) return;
            routine = StartCoroutine(RunWrapper(kind));
        }

        public void Cancel()
        {
            if (!IsRunning) return;
            if (routine != null) StopCoroutine(routine);
            Finish("Cancelled");
        }

        public void ClearResults() => results.Clear();

        /// <summary>Writes all results to a CSV file and returns its path (null on failure).</summary>
        public string ExportCsv()
        {
            if (results.Count == 0) { Status = "Nothing to export"; return null; }
            try
            {
#if UNITY_EDITOR
                string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TP4_Results"));
#else
                string dir = Path.Combine(Application.persistentDataPath, "TP4_Results");
#endif
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "TP4_results_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv");

                var sb = new StringBuilder();
                sb.AppendLine("Experiment,Label,Objects,AvgFPS,AvgFrameMs,MaxFrameMs,AvgPhysicsMs,MaxPhysicsMs,AvgCpuMainMs,CollisionEventsPerSec,AvgAwakeBodies,DurationS,Notes");
                foreach (ExperimentResult r in results)
                {
                    PerformanceMonitor.Summary s = r.summary;
                    sb.Append(Csv(r.experiment)).Append(',').Append(Csv(r.label)).Append(',').Append(r.objects).Append(',')
                      .Append(F(s.AvgFps)).Append(',').Append(F(s.AvgFrameMs)).Append(',').Append(F(s.MaxFrameMs)).Append(',')
                      .Append(F(s.AvgPhysicsMs)).Append(',').Append(F(s.MaxPhysicsMs)).Append(',').Append(F(s.AvgCpuMainMs)).Append(',')
                      .Append(F(s.CollisionsPerSecond)).Append(',').Append(F(s.AvgAwakeBodies)).Append(',').Append(F(s.Duration)).Append(',')
                      .AppendLine(Csv(r.notes));
                }
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
                LastExportPath = path;
                Status = "CSV saved";
                Debug.Log("[TP4] Results exported to " + path);
                return path;
            }
            catch (System.Exception e)
            {
                Status = "CSV export failed";
                Debug.LogError("[TP4] CSV export failed: " + e.Message);
                return null;
            }
        }

        private static string F(float v) => float.IsNaN(v) ? "" : v.ToString("0.###", CultureInfo.InvariantCulture);
        private static string Csv(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";

        // ------------------------------------------------------------------ orchestration
        private IEnumerator RunWrapper(ExperimentKind kind)
        {
            IsRunning = true; Current = kind;
            timingBefore = monitor.PhysicsTimingEnabled;
            monitor.SetPhysicsTiming(true);
            Random.InitState(randomSeed);

            switch (kind)
            {
                case ExperimentKind.A_ObjectCount: yield return RunA(); break;
                case ExperimentKind.B_ColliderGeometry: yield return RunB(); break;
                case ExperimentKind.C_CollisionDetection: yield return RunC(); break;
            }
            Finish("Finished " + kind);
        }

        private void Finish(string message)
        {
            ClearSpawned();
            monitor.SetPhysicsTiming(timingBefore);
            IsRunning = false; Current = ExperimentKind.None; routine = null;
            Status = message;
        }

        private IEnumerator Sample()
        {
            yield return new WaitForSeconds(warmupSeconds);
            monitor.StartSampling();
            yield return new WaitForSeconds(sampleSeconds);
            lastSummary = monitor.StopSampling();
        }

        private void Add(string exp, string label, int objects, string notes)
        {
            results.Add(new ExperimentResult { experiment = exp, label = label, objects = objects, summary = lastSummary, notes = notes });
        }

        // ------------------------------------------------------------------ Experiment A
        private IEnumerator RunA()
        {
            for (int i = 0; i < objectCounts.Length; i++)
            {
                int n = objectCounts[i];
                Status = $"A: {n} objects ({i + 1}/{objectCounts.Length})";
                ClearSpawned();
                for (int k = 0; k < n; k++) SpawnPrimitiveUnit(k, n);
                yield return Sample();
                Add("A_ObjectCount", $"{n} objects", n, "boxes+spheres, primitive colliders, Discrete");
            }
        }

        private void SpawnPrimitiveUnit(int index, int total)
        {
            bool sphere = (index & 1) == 1;
            GameObject go = GameObject.CreatePrimitive(sphere ? PrimitiveType.Sphere : PrimitiveType.Cube);
            go.name = (sphere ? "Sphere_" : "Box_") + index;
            go.transform.SetParent(container, false);
            go.transform.position = SpawnPosition(index);
            go.transform.localScale = Vector3.one * 0.12f;
            go.GetComponent<Renderer>().sharedMaterial = unitVisualMaterial;
            go.GetComponent<Collider>().sharedMaterial = unitMaterial;
            SetupBody(go);
            spawned.Add(go);
        }

        // ------------------------------------------------------------------ Experiment B
        private enum GeoVariant { PrimitiveBox, CompoundBoxes, ConvexLow, ConvexHigh, PrimitiveOnMeshTerrain }

        private IEnumerator RunB()
        {
            var visual = ProceduralMeshes.Gear(24, GearOuter, GearRoot, GearThickness);
            var low = ProceduralMeshes.Gear(lowDetailTeeth, GearOuter, GearRoot, GearThickness);
            var high = ProceduralMeshes.Gear(highDetailTeeth, GearOuter, GearRoot, GearThickness);
            var variants = (GeoVariant[])System.Enum.GetValues(typeof(GeoVariant));

            for (int i = 0; i < variants.Length; i++)
            {
                GeoVariant v = variants[i];
                Status = $"B: {v} ({i + 1}/{variants.Length})";
                ClearSpawned();

                string notes = "";
                if (v == GeoVariant.PrimitiveOnMeshTerrain)
                {
                    Mesh terrain = ProceduralMeshes.Terrain(3f, 3f, terrainResolution, 0.08f);
                    GameObject t = new GameObject("MeshTerrain");
                    t.transform.SetParent(container, false);
                    t.transform.localPosition = new Vector3(0f, 0.001f, 0f);
                    t.AddComponent<MeshFilter>().sharedMesh = terrain;
                    t.AddComponent<MeshRenderer>().sharedMaterial = unitVisualMaterial;
                    MeshCollider tc = t.AddComponent<MeshCollider>();   // convex=false: allowed because it is STATIC
                    tc.sharedMesh = terrain;
                    tc.sharedMaterial = unitMaterial;
                    spawned.Add(t);
                    notes = $"static non-convex terrain {ProceduralMeshes.TriangleCount(terrain)} tris + box colliders on dynamic gears";
                }
                else if (v == GeoVariant.ConvexLow) notes = $"collider mesh {ProceduralMeshes.TriangleCount(low)} tris (hull is built by PhysX)";
                else if (v == GeoVariant.ConvexHigh) notes = $"collider mesh {ProceduralMeshes.TriangleCount(high)} tris (hull limited by PhysX)";
                else if (v == GeoVariant.CompoundBoxes) notes = "3 BoxColliders per gear (child colliders, one Rigidbody)";
                else notes = "1 BoxCollider per gear";

                for (int k = 0; k < geometryObjectCount; k++) SpawnGear(k, v, visual, low, high);
                yield return Sample();
                Add("B_ColliderGeometry", v.ToString(), geometryObjectCount, notes);
            }
            Destroy(visual); Destroy(low); Destroy(high);
        }

        private void SpawnGear(int index, GeoVariant v, Mesh visual, Mesh low, Mesh high)
        {
            GameObject go = new GameObject("Gear_" + index);
            go.transform.SetParent(container, false);
            go.transform.position = SpawnPosition(index);
            go.transform.rotation = Random.rotation;
            go.AddComponent<MeshFilter>().sharedMesh = visual;
            go.AddComponent<MeshRenderer>().sharedMaterial = unitVisualMaterial;

            switch (v)
            {
                case GeoVariant.PrimitiveBox:
                case GeoVariant.PrimitiveOnMeshTerrain:
                    {
                        BoxCollider b = go.AddComponent<BoxCollider>();
                        b.size = new Vector3(GearOuter * 2f, GearThickness, GearOuter * 2f);
                        b.sharedMaterial = unitMaterial;
                        break;
                    }
                case GeoVariant.CompoundBoxes:
                    for (int c = 0; c < 3; c++)
                    {
                        GameObject child = new GameObject("Part" + c);
                        child.transform.SetParent(go.transform, false);
                        child.transform.localRotation = Quaternion.Euler(0f, c * 60f, 0f);
                        BoxCollider b = child.AddComponent<BoxCollider>();
                        b.size = new Vector3(GearOuter * 2f, GearThickness, GearOuter * 1.1f);
                        b.sharedMaterial = unitMaterial;
                    }
                    break;
                case GeoVariant.ConvexLow:
                case GeoVariant.ConvexHigh:
                    {
                        MeshCollider m = go.AddComponent<MeshCollider>();
                        m.convex = true;                       // REQUIRED on a dynamic Rigidbody
                        m.sharedMesh = v == GeoVariant.ConvexLow ? low : high;
                        m.sharedMaterial = unitMaterial;
                        break;
                    }
            }
            SetupBody(go);
            spawned.Add(go);
        }

        // ------------------------------------------------------------------ Experiment C
        private IEnumerator RunC()
        {
            CollisionDetectionMode[] modes =
            {
                CollisionDetectionMode.Discrete,
                CollisionDetectionMode.Continuous,
                CollisionDetectionMode.ContinuousDynamic,
                CollisionDetectionMode.ContinuousSpeculative
            };

            for (int m = 0; m < modes.Length; m++)
            {
                Status = $"C: {modes[m]} ({m + 1}/{modes.Length})";
                ClearSpawned();

                const float wallZ = 0.5f;
                CreateWall("StaticWall", new Vector3(-0.7f, 0.5f, wallZ), false);
                CreateWall("DynamicPlate", new Vector3(0.7f, 0.5f, wallZ), true);

                var shots = new List<Rigidbody>(20);
                var lane = new List<int>(20);
                for (int lanes = 0; lanes < 2; lanes++)
                    for (int row = 0; row < 2; row++)
                        for (int col = 0; col < 5; col++)
                        {
                            float x = (lanes == 0 ? -0.7f : 0.7f) + (col - 2) * 0.2f;
                            float y = 0.35f + row * 0.3f;
                            shots.Add(CreateProjectile(new Vector3(x, y, -1.2f), modes[m]));
                            lane.Add(lanes);
                        }

                var tunneled = new bool[shots.Count];
                monitor.StartSampling();
                float t = 0f;
                while (t < shotDuration)
                {
                    yield return new WaitForFixedUpdate();
                    t += Time.fixedDeltaTime;
                    for (int i = 0; i < shots.Count; i++)
                        if (!tunneled[i] && arenaCenter.InverseTransformPoint(shots[i].position).z > wallZ + wallThickness * 2.5f)
                            tunneled[i] = true;
                }
                lastSummary = monitor.StopSampling();

                int ts = 0, td = 0;
                for (int i = 0; i < tunneled.Length; i++) if (tunneled[i]) { if (lane[i] == 0) ts++; else td++; }
                Add("C_CollisionDetection", modes[m].ToString(), shots.Count,
                    $"speed {projectileSpeed} m/s, wall {wallThickness * 100f:0.#} cm; tunnelled through static wall {ts}/10, through dynamic plate {td}/10");
            }
        }

        private void CreateWall(string name, Vector3 localPos, bool dynamicBody)
        {
            GameObject w = GameObject.CreatePrimitive(PrimitiveType.Cube);
            w.name = name;
            w.transform.SetParent(container, false);
            w.transform.localPosition = localPos;
            w.transform.localScale = new Vector3(1f, 1f, wallThickness);
            w.GetComponent<Renderer>().sharedMaterial = unitVisualMaterial;
            w.GetComponent<Collider>().sharedMaterial = unitMaterial;
            if (dynamicBody)
            {
                Rigidbody rb = w.AddComponent<Rigidbody>();
                rb.mass = 50f; rb.useGravity = false;
                rb.constraints = RigidbodyConstraints.FreezeAll;  // still a DYNAMIC body for CCD purposes
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                w.AddComponent<CollisionCounter>();
            }
            spawned.Add(w);
        }

        private Rigidbody CreateProjectile(Vector3 localPos, CollisionDetectionMode mode)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.name = "Projectile";
            p.transform.SetParent(container, false);
            p.transform.localPosition = localPos;
            p.transform.localScale = Vector3.one * projectileRadius * 2f;
            p.GetComponent<Renderer>().sharedMaterial = unitVisualMaterial;
            p.GetComponent<Collider>().sharedMaterial = unitMaterial;
            Rigidbody rb = p.AddComponent<Rigidbody>();
            rb.mass = 0.05f; rb.useGravity = false;
            rb.collisionDetectionMode = mode;
            rb.sleepThreshold = 0f;
            p.AddComponent<CollisionCounter>();
            rb.linearVelocity = arenaCenter.forward * projectileSpeed;   // fired along the cell's +Z
            spawned.Add(p);
            return rb;
        }

        // ------------------------------------------------------------------ helpers
        private void SetupBody(GameObject go)
        {
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.mass = UnitMass;
            rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            if (disableSleeping) rb.sleepThreshold = 0f;
            go.AddComponent<CollisionCounter>();
        }

        /// <summary>Grid of 5x5 per layer above the floor, small deterministic jitter.</summary>
        private Vector3 SpawnPosition(int index)
        {
            int layer = index / 25, k = index % 25, row = k / 5, col = k % 5;
            Vector3 local = new Vector3((col - 2) * 0.45f + Random.Range(-0.05f, 0.05f),
                                        0.6f + layer * 0.3f,
                                        (row - 2) * 0.45f + Random.Range(-0.05f, 0.05f));
            return arenaCenter.TransformPoint(local);
        }

        private void ClearSpawned()
        {
            for (int i = 0; i < spawned.Count; i++) if (spawned[i] != null) Destroy(spawned[i]);
            spawned.Clear();
        }
    }
}
