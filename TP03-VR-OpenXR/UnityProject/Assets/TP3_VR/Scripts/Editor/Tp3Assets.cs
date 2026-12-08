using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TP3VR.EditorTools
{
    /// <summary>Helpers: folders, materials (URP or Standard), primitives.</summary>
    public static class Tp3Assets
    {
        public const string Root = "Assets/TP3_VR";
        public const string MaterialsFolder = Root + "/Materials";
        public const string ScenesFolder = Root + "/Scenes";

        public static void EnsureFolder(string path)
        {
            var parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        public static bool UsesUrp => GraphicsSettings.currentRenderPipeline != null;

        public static Material Mat(string name, Color color, float metallic = 0f, float smoothness = 0.35f)
        {
            EnsureFolder(MaterialsFolder);
            string path = $"{MaterialsFolder}/{name}.mat";
            Shader shader = UsesUrp ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.color = color;
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>Simple material for XR ray lines (works in URP and Built-in).</summary>
        public static Material LineMat()
        {
            EnsureFolder(MaterialsFolder);
            string path = MaterialsFolder + "/RayLine.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        public static PhysicsMaterial BouncyMaterial()
        {
            EnsureFolder(MaterialsFolder);
            string path = MaterialsFolder + "/Bouncy_PhysicsMaterial.asset";
            var pm = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (pm == null)
            {
                pm = new PhysicsMaterial("Bouncy") { bounciness = 0.75f, dynamicFriction = 0.4f, staticFriction = 0.4f,
                                                     bounceCombine = PhysicsMaterialCombine.Maximum };
                AssetDatabase.CreateAsset(pm, path);
            }
            return pm;
        }

        public static Transform Group(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            return go.transform;
        }

        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos,
                                      Vector3 localScale, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        /// <summary>Unity cylinder is 2 units high with diameter 1: this takes real diameter/height.</summary>
        public static GameObject Cyl(string name, Transform parent, Vector3 localPos, float diameter, float height,
                                     Material mat, bool collider = true)
            => Prim(PrimitiveType.Cylinder, name, parent, localPos, new Vector3(diameter, height / 2f, diameter), mat, collider);

        /// <summary>RGB axes (X red, Y green, Z blue) built from thin cubes without colliders.</summary>
        public static void AxisArms(Transform parent, float length, float thickness)
        {
            Prim(PrimitiveType.Cube, "Axis_X", parent, new Vector3(length / 2f, 0, 0), new Vector3(length, thickness, thickness), Mat("Axis_X", Color.red), false);
            Prim(PrimitiveType.Cube, "Axis_Y", parent, new Vector3(0, length / 2f, 0), new Vector3(thickness, length, thickness), Mat("Axis_Y", Color.green), false);
            Prim(PrimitiveType.Cube, "Axis_Z", parent, new Vector3(0, 0, length / 2f), new Vector3(thickness, thickness, length), Mat("Axis_Z", Color.blue), false);
        }
    }
}
