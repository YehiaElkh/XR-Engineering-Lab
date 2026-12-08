// =====================================================================================
//  InteractionUI.cs
//  Responsibility: the on-screen HUD and the experiment control panel.
//  Implemented with IMGUI (OnGUI) on purpose: zero scene setup, works with both input
//  systems, ideal for a lab tool. Texts are rebuilt 4x per second (not every frame) to
//  limit string allocations; IMGUI itself still allocates a little (documented in README).
// =====================================================================================
using System.Text;
using UnityEngine;

namespace TP4
{
    [DisallowMultipleComponent]
    public class InteractionUI : MonoBehaviour
    {
        [SerializeField] private ObjectGrabber grabber;
        [SerializeField] private PerformanceMonitor monitor;
        [SerializeField] private PhysicsExperimentManager experiments;
        [SerializeField] private DoorController door;
        [SerializeField] private LeverController lever;
        [SerializeField] private CameraOrbit cameraOrbit;

        // Rectangles (in GUI coordinates) used to stop the mouse from grabbing through the HUD.
        private static Rect hudRect, panelRect;
        private static bool hudVisible = true;

        public static bool IsPointerOverHud(Vector2 screenPointer)
        {
            if (!hudVisible) return false;
            Vector2 p = new Vector2(screenPointer.x, Screen.height - screenPointer.y);
            return hudRect.Contains(p) || panelRect.Contains(p);
        }

        private GUIStyle label, header, button, box;
        private readonly StringBuilder sb = new StringBuilder(512);
        private string statsText = "", resultsText = "";
        private float nextRefresh;
        private Vector2 scroll;

        private void Awake()
        {
            if (grabber == null) grabber = FindFirstObjectByType<ObjectGrabber>();
            if (monitor == null) monitor = FindFirstObjectByType<PerformanceMonitor>();
            if (experiments == null) experiments = FindFirstObjectByType<PhysicsExperimentManager>();
            if (door == null) door = FindFirstObjectByType<DoorController>();
            if (lever == null) lever = FindFirstObjectByType<LeverController>();
            if (cameraOrbit == null) cameraOrbit = FindFirstObjectByType<CameraOrbit>();
        }

        private void Update()
        {
            if (InputCompat.KeyDown(HotKey.ToggleHud)) hudVisible = !hudVisible;
            if (InputCompat.KeyDown(HotKey.ResetPieces)) ObjectInteraction.ResetAll();
            if (monitor == null) return;
            if (Time.unscaledTime >= nextRefresh) { nextRefresh = Time.unscaledTime + 0.25f; RebuildTexts(); }
        }

        private void RebuildTexts()
        {
            sb.Clear();
            sb.Append("FPS: ").Append(monitor.Fps.ToString("0")).Append("   frame: ").Append(monitor.FrameMs.ToString("0.0")).Append(" ms\n");
            sb.Append("Physics step: ").Append(float.IsNaN(monitor.PhysicsMs) ? "n/a (F3 = ON)" : monitor.PhysicsMs.ToString("0.000") + " ms").Append('\n');
            sb.Append("CPU main thread: ").Append(float.IsNaN(monitor.CpuMainMs) ? "n/a" : monitor.CpuMainMs.ToString("0.0") + " ms").Append('\n');
            sb.Append("Rigidbodies: ").Append(monitor.BodiesAwake).Append(" awake / ").Append(monitor.BodiesTotal).Append(" tracked\n");
            sb.Append("Collision events/s: ").Append(monitor.CollisionsPerSecond.ToString("0")).Append('\n');
            sb.Append("Selected: ").Append(grabber != null && grabber.Selected != null ? grabber.Selected.DisplayName : "-").Append('\n');
            if (door != null) sb.Append("Door: ").Append(door.StateLabel).Append(' ').Append(door.Angle.ToString("0")).Append("°\n");
            if (lever != null) sb.Append("Lever: ").Append(lever.StateLabel).Append(' ').Append(lever.AngleDegrees.ToString("0")).Append("°\n");
            sb.Append("Experiment: ").Append(experiments != null ? experiments.Status : "-");
            statsText = sb.ToString();

            sb.Clear();
            if (experiments != null)
            {
                var list = experiments.Results;
                int start = Mathf.Max(0, list.Count - 14);
                for (int i = start; i < list.Count; i++)
                {
                    ExperimentResult r = list[i];
                    sb.Append(r.experiment.Substring(0, 1)).Append(" | ").Append(r.label)
                      .Append(" | ").Append(r.summary.AvgFps.ToString("0")).Append(" FPS | phys ")
                      .Append(float.IsNaN(r.summary.AvgPhysicsMs) ? "n/a" : r.summary.AvgPhysicsMs.ToString("0.00") + " ms")
                      .Append(" | ").Append(r.summary.CollisionsPerSecond.ToString("0")).Append(" col/s\n");
                    if (r.experiment.StartsWith("C")) sb.Append("    ").Append(r.notes).Append('\n');
                }
            }
            resultsText = sb.ToString();
        }

        private void InitStyles()
        {
            if (label != null) return;
            label = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, richText = true };
            header = new GUIStyle(label) { fontSize = 16, fontStyle = FontStyle.Bold };
            button = new GUIStyle(GUI.skin.button) { fontSize = 14 };
            box = new GUIStyle(GUI.skin.box);
        }

        private void OnGUI()
        {
            if (monitor == null) return;
            InitStyles();

            if (!hudVisible)
            {
                hudRect = panelRect = new Rect(0, 0, 0, 0);
                GUI.Label(new Rect(10, 10, 300, 24), "H : show HUD", label);
                return;
            }

            // ---------------- left HUD ----------------
            hudRect = new Rect(10, 10, 380, 400);
            GUI.Box(hudRect, GUIContent.none, box);
            GUILayout.BeginArea(new Rect(hudRect.x + 8, hudRect.y + 6, hudRect.width - 16, hudRect.height - 12));
            GUILayout.Label("TP4 - Mechanical workstation", header);
            GUILayout.Label(statsText, label);
            GUILayout.Space(4);
            GUILayout.Label("<b>Mouse</b>: left drag = grab / move / drop pieces, door, lever\n" +
                            "Wheel (while carrying) = raise / lower   |   Right drag = orbit   |   Wheel = zoom\n" +
                            "<b>Keys</b>: O door   R reset pieces   F3 physics timing   1/2 view   H HUD   Esc cancel", label);
            GUILayout.EndArea();

            // ---------------- right panel ----------------
            panelRect = new Rect(Screen.width - 410, 10, 400, Mathf.Min(Screen.height - 20, 520));
            GUI.Box(panelRect, GUIContent.none, box);
            GUILayout.BeginArea(new Rect(panelRect.x + 8, panelRect.y + 6, panelRect.width - 16, panelRect.height - 12));
            GUILayout.Label("Experiments (Part 4)", header);

            GUI.enabled = experiments != null && !experiments.IsRunning;
            if (GUILayout.Button("A - Object quantity (5/20/50/100)", button)) experiments.RunExperiment(ExperimentKind.A_ObjectCount);
            if (GUILayout.Button("B - Collider geometry", button)) experiments.RunExperiment(ExperimentKind.B_ColliderGeometry);
            if (GUILayout.Button("C - Collision detection modes", button)) experiments.RunExperiment(ExperimentKind.C_CollisionDetection);
            GUI.enabled = true;

            GUILayout.BeginHorizontal();
            GUI.enabled = experiments != null && experiments.IsRunning;
            if (GUILayout.Button("Cancel", button)) experiments.Cancel();
            GUI.enabled = experiments != null && experiments.Results.Count > 0;
            if (GUILayout.Button("Export CSV", button)) experiments.ExportCsv();
            if (GUILayout.Button("Clear", button)) experiments.ClearResults();
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Door open/close", button) && door != null) door.ToggleDoor();
            if (GUILayout.Button("View: workstation", button) && cameraOrbit != null) cameraOrbit.FocusWorkstation();
            if (GUILayout.Button("View: test cell", button) && cameraOrbit != null) cameraOrbit.FocusTestCell();
            GUILayout.EndHorizontal();

            if (experiments != null && !string.IsNullOrEmpty(experiments.LastExportPath))
                GUILayout.Label("CSV: " + experiments.LastExportPath, label);

            GUILayout.Label("Results (measured, last 14)", header);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(string.IsNullOrEmpty(resultsText) ? "No result yet. Run an experiment." : resultsText, label);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
