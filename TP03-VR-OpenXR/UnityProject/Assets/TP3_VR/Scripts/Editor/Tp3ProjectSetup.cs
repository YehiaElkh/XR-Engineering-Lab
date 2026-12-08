using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace TP3VR.EditorTools
{
    /// <summary>Project setup helpers (samples, OpenXR settings) and a scene validator.</summary>
    public static class Tp3ProjectSetup
    {
        [MenuItem("Tools/TP3 VR/1 - Import XRI Samples (Starter Assets + Simulator)", false, 1)]
        public static void ImportSamples()
        {
            int imported = 0;
            try
            {
                foreach (var s in Sample.FindByPackage("com.unity.xr.interaction.toolkit", null))
                {
                    bool wanted = s.displayName.Contains("Starter Assets") || s.displayName.Contains("Simulator");
                    if (!wanted) continue;
                    if (s.isImported) { Debug.Log($"[TP3] Sample already imported: {s.displayName}"); continue; }
                    if (s.Import(Sample.ImportOptions.HideImportWindow)) { imported++; Debug.Log($"[TP3] Imported sample: {s.displayName}"); }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[TP3] Sample import failed: " + e.Message + "\nImport manually: Window > Package Manager > XR Interaction Toolkit > Samples > Import 'Starter Assets' and 'XR Interaction Simulator'.");
                return;
            }
            Debug.Log($"[TP3] {imported} sample(s) imported. Wait for compilation, then run 'Generate Complete Scene'.");
        }

        [MenuItem("Tools/TP3 VR/2 - Open XR Plug-in Management (tick OpenXR)", false, 2)]
        public static void OpenXrSettings()
        {
            SettingsService.OpenProjectSettings("Project/XR Plug-in Management");
            Debug.Log("[TP3] In the Standalone (PC/Linux) tab tick 'OpenXR'. The simulator works without an OpenXR runtime or headset.");
        }

        [MenuItem("Tools/TP3 VR/Validate Scene", false, 20)]
        public static void ValidateScene()
        {
            int problems = 0;
            void Check(bool ok, string okMsg, string badMsg)
            {
                if (ok) Debug.Log("[TP3] OK  - " + okMsg); else { Debug.LogWarning("[TP3] KO  - " + badMsg); problems++; }
            }

            Check(Tp3Assets.UsesUrp, "URP active", "URP not active");
            Check(ActiveInputHandlerOk(), "Input System is active", "Project Settings > Player > Active Input Handling must be 'Input System Package' or 'Both'");
            Check(Object.FindFirstObjectByType<XROrigin>() != null, "XR Origin present", "XR Origin missing");
            Check(Object.FindFirstObjectByType<XRInteractionManager>() != null, "XR Interaction Manager present", "XR Interaction Manager missing");
            var directs = Object.FindObjectsByType<XRDirectInteractor>(FindObjectsSortMode.None);
            var rays = Object.FindObjectsByType<XRRayInteractor>(FindObjectsSortMode.None)
                             .Where(r => !r.gameObject.name.ToLowerInvariant().Contains("teleport")).ToArray();
            Check(directs.Length >= 2, $"{directs.Length} XR Direct Interactor(s)", $"expected 2 direct interactors, found {directs.Length}");
            Check(rays.Length >= 2, $"{rays.Length} XR Ray Interactor(s)", $"expected 2 ray interactors, found {rays.Length}");
            var grabs = Object.FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None);
            Check(grabs.Length > 0 && grabs.All(g => g.GetComponent<Rigidbody>() != null && g.GetComponent<Collider>() != null),
                  $"{grabs.Length} grabbable object(s) with Rigidbody + Collider", "grabbables missing or without Rigidbody/Collider");
            Check(Object.FindFirstObjectByType<RobotArmController>() != null, "Robot arm present", "Robot arm missing");
            bool sim = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
                             .Any(m => m != null && m.GetType().Name.Contains("Simulator"));
            Check(sim, "XR simulator component found", "XR Interaction Simulator not found in the scene");
            Debug.Log(problems == 0 ? "[TP3] Validation finished: no problem detected (static checks only, not a runtime test)."
                                    : $"[TP3] Validation finished: {problems} problem(s).");
        }

        private static bool ActiveInputHandlerOk()
        {
            try
            {
                var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (assets == null || assets.Length == 0) return true;
                var p = new SerializedObject(assets[0]).FindProperty("activeInputHandler");
                return p == null || p.intValue != 0; // 0 = old Input Manager only
            }
            catch { return true; }
        }
    }
}
