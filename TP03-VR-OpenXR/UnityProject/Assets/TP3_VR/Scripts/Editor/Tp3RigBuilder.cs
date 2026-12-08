using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;

namespace TP3VR.EditorTools
{
    /// <summary>
    /// Creates the XR rig. Strategy (most robust first):
    ///  1. Instantiate the Starter Assets rig prefab (pre-wired input actions).
    ///  2. Otherwise call the XRI editor menu "GameObject/XR/XR Origin (VR)".
    /// Then it adds, on each hand, one XRDirectInteractor (grip) and one XRRayInteractor (trigger),
    /// copying the input bindings from the rig's existing interactor, and adds the XR Interaction Simulator prefab.
    /// </summary>
    public static class Tp3RigBuilder
    {
        public static GameObject Build(Transform parent)
        {
            GameObject rigGo = InstantiateRigPrefab() ?? CreateRigFromMenu();
            if (rigGo == null)
            {
                Debug.LogError("[TP3] Could not create an XR Origin. Run 'Tools > TP3 VR > 1 - Import XRI Samples', wait for compilation, then retry.");
                return null;
            }
            rigGo.transform.SetParent(parent, false);

            var origin = rigGo.GetComponentInChildren<XROrigin>(true) ?? Object.FindFirstObjectByType<XROrigin>();
            if (origin == null) { Debug.LogError("[TP3] No XROrigin component found on the created rig."); return rigGo; }
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            origin.transform.SetPositionAndRotation(new Vector3(0, 0, -0.3f), Quaternion.identity);

            EnsureInteractionManager();
            EnsureInputActionManager();

            foreach (bool left in new[] { true, false })
            {
                var controller = FindHand(origin.transform, left ? "Left" : "Right");
                if (controller == null) { Debug.LogWarning($"[TP3] {(left ? "Left" : "Right")} controller not found in the rig."); continue; }
                AddHandInteractors(controller, left);
            }

            AddSimulator(parent);
            return rigGo;
        }

        // ---------- rig creation ----------
        private static GameObject InstantiateRigPrefab()
        {
            foreach (var name in new[] { "XR Origin (XR Rig)", "Complete XR Origin Set Up", "XR Origin (VR)" })
            {
                var prefab = FindAsset<GameObject>(name, "t:Prefab");
                if (prefab != null) return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            }
            return null;
        }

        private static GameObject CreateRigFromMenu()
        {
            foreach (var menu in new[] { "GameObject/XR/XR Origin (VR)", "GameObject/XR/XR Origin (Action-based)" })
            {
                if (EditorApplication.ExecuteMenuItem(menu) && Selection.activeGameObject != null)
                    return Selection.activeGameObject;
            }
            return null;
        }

        private static void EnsureInteractionManager()
        {
            if (Object.FindFirstObjectByType<XRInteractionManager>() != null) return;
            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
        }

        /// <summary>Makes sure the XRI default input actions are enabled at runtime.</summary>
        private static void EnsureInputActionManager()
        {
            var asset = FindAsset<InputActionAsset>("XRI Default Input Actions", "t:InputActionAsset");
            if (asset == null) { Debug.LogWarning("[TP3] 'XRI Default Input Actions' not found (import Starter Assets)."); return; }
            var mgr = Object.FindFirstObjectByType<InputActionManager>();
            if (mgr == null) mgr = new GameObject("Input Action Manager").AddComponent<InputActionManager>();
            if (mgr.actionAssets == null) mgr.actionAssets = new System.Collections.Generic.List<InputActionAsset>();
            if (!mgr.actionAssets.Contains(asset)) mgr.actionAssets.Add(asset);
        }

        // ---------- hands ----------
        private static Transform FindHand(Transform origin, string side)
        {
            var all = origin.GetComponentsInChildren<Transform>(true);
            return all.FirstOrDefault(t => t.name == side + " Controller")
                ?? all.FirstOrDefault(t => t.name.StartsWith(side) && t.name.Contains("Controller")
                                           && !t.name.Contains("Visual") && !t.name.Contains("Interactor"));
        }

        private static XRBaseInputInteractor FindSourceInteractor(Transform controller)
        {
            XRBaseInputInteractor fallback = null;
            foreach (var i in controller.GetComponentsInChildren<XRBaseInputInteractor>(true))
            {
                string type = i.GetType().Name, n = i.gameObject.name.ToLowerInvariant();
                if (n.Contains("teleport") || n.Contains("poke") || type.Contains("Teleport")) continue;
                if (type == "NearFarInteractor") return i;
                if (fallback == null) fallback = i;
            }
            return fallback;
        }

        private static void AddHandInteractors(Transform controller, bool left)
        {
            string side = left ? "Left" : "Right";
            var source = FindSourceInteractor(controller);
            if (source == null)
                Debug.LogWarning($"[TP3] No existing interactor on {side} controller to copy input bindings from: assign Select/Activate inputs manually on the new interactors.");

            // Direct interactor: touches objects with the hand, grip to grab.
            var directGo = new GameObject($"{side} Direct Interactor");
            directGo.transform.SetParent(controller, false);
            var sphere = directGo.AddComponent<SphereCollider>(); sphere.isTrigger = true; sphere.radius = 0.07f;
            var rb = directGo.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var direct = directGo.AddComponent<XRDirectInteractor>();

            // Ray interactor: points at objects, trigger to select.
            var rayGo = new GameObject($"{side} Ray Interactor");
            rayGo.transform.SetParent(controller, false);
            var ray = rayGo.AddComponent<XRRayInteractor>();
            var lineVisualType = FindType("XRInteractorLineVisual");
            if (lineVisualType != null)
            {
                var visual = rayGo.AddComponent(lineVisualType);
                var lr = rayGo.GetComponent<LineRenderer>();
                if (lr != null) lr.sharedMaterial = Tp3Assets.LineMat();
                SetFloat(visual, "m_LineWidth", 0.008f);
            }
            SetFloat(ray, "m_MaxRaycastDistance", 8f);

            if (source != null)
            {
                CopyReader(source, "m_SelectInput", direct, "m_SelectInput");      // grip
                CopyReader(source, "m_ActivateInput", direct, "m_ActivateInput");
                if (!CopyReader(source, "m_ActivateInput", ray, "m_SelectInput"))   // trigger
                    CopyReader(source, "m_SelectInput", ray, "m_SelectInput");
                CopyReader(source, "m_UIPressInput", ray, "m_UIPressInput", quiet: true);
                source.enabled = false; // replaced by the explicit direct + ray pair
            }

            // Simple visible "hand"
            var hand = Tp3Assets.Prim(PrimitiveType.Sphere, $"{side} Hand Visual", controller, Vector3.zero,
                                      Vector3.one * 0.06f,
                                      Tp3Assets.Mat(left ? "Hand_Left" : "Hand_Right", left ? new Color(0.2f, 0.5f, 1f) : new Color(1f, 0.3f, 0.3f)),
                                      false);
        }

        // ---------- simulator ----------
        private static void AddSimulator(Transform parent)
        {
            var prefab = FindAsset<GameObject>("XR Interaction Simulator", "t:Prefab")
                      ?? FindAsset<GameObject>("XR Device Simulator", "t:Prefab");
            if (prefab == null)
            {
                Debug.LogWarning("[TP3] Simulator prefab not found. Import the sample via 'Tools > TP3 VR > 1 - Import XRI Samples' and rebuild.");
                return;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
        }

        // ---------- utilities ----------
        private static T FindAsset<T>(string exactName, string filter) where T : Object
        {
            foreach (var guid in AssetDatabase.FindAssets(exactName + " " + filter))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) != exactName) continue;
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) return asset;
            }
            return null;
        }

        private static System.Type FindType(string name)
        {
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                System.Type[] types;
                try { types = asm.GetTypes(); } catch { continue; }
                var t = types.FirstOrDefault(x => x.Name == name && typeof(Component).IsAssignableFrom(x));
                if (t != null) return t;
            }
            return null;
        }

        private static void SetFloat(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(property);
            if (p == null) { Debug.LogWarning($"[TP3] Property {property} not found on {target.GetType().Name} (package version difference). Set it in the Inspector if needed."); return; }
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static bool CopyReader(Object src, string srcProp, Object dst, string dstProp, bool quiet = false)
        {
            var s = new SerializedObject(src); var d = new SerializedObject(dst);
            var sp = s.FindProperty(srcProp); var dp = d.FindProperty(dstProp);
            if (sp == null || dp == null)
            {
                if (!quiet) Debug.LogWarning($"[TP3] Cannot copy {srcProp} -> {dstProp} ({src.GetType().Name} -> {dst.GetType().Name}). Assign the input manually.");
                return false;
            }
            try
            {
                if (srcProp == dstProp) d.CopyFromSerializedProperty(sp);
                else dp.boxedValue = sp.boxedValue;
                d.ApplyModifiedPropertiesWithoutUndo();
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[TP3] Copy {srcProp} -> {dstProp} failed: {e.Message}");
                return false;
            }
        }
    }
}
