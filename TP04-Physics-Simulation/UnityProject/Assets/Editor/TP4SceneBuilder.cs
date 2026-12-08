// =====================================================================================
//  TP4SceneBuilder.cs   (Editor automation)
//  Menu:  TP4 > Build Main Scene
//  Creates materials, physics materials, piece prefabs, the full hierarchy, configures every
//  Rigidbody / Collider / HingeJoint / ConfigurableJoint, wires the scripts and saves
//  Assets/Scenes/TP4_MainScene.unity. Safe to run again: it rebuilds everything.
//  All dimensions are in METRES (1 Unity unit = 1 m).
// =====================================================================================
#if UNITY_EDITOR
using System.IO;
using TP4;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class TP4SceneBuilder
{
    private const string ScenePath = "Assets/Scenes/TP4_MainScene.unity";
    private static Material steel, aluminium, rubber, yellow, concrete, wood, belt, dark, redMat, glowMat, doorMat, bluePaint;
    private static PhysicsMaterial pmSteel, pmRubber, pmBelt, pmSlippery, pmFloor;

    [MenuItem("TP4/Build Main Scene")]
    public static void Build()
    {
        foreach (string f in new[] { "Scenes", "Materials", "Prefabs", "Models", "Documentation" })
            Directory.CreateDirectory(Path.Combine(Application.dataPath, f));
        AssetDatabase.Refresh();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateMaterials();

        // ---------------- hierarchy roots ----------------
        Transform root = new GameObject("TP4_Workstation").transform;
        Transform env = Child(root, "Environment"), table = Child(root, "WorkTable"), conv = Child(root, "Conveyor"),
                  bin = Child(root, "SortingBin"), doorAsm = Child(root, "DoorAssembly"), panel = Child(root, "ControlPanel"),
                  pieces = Child(root, "Pieces");

        // ---------------- floor + partition wall ----------------
        Box("Floor", env, new Vector3(0, -0.1f, 0), new Vector3(26, 0.2f, 14), concrete, pmFloor);
        Box("Wall_Left", doorAsm, new Vector3(-2.25f, 1.3f, 1.2f), new Vector3(2.5f, 2.6f, 0.1f), wood, pmFloor);
        Box("Wall_Right", doorAsm, new Vector3(1.75f, 1.3f, 1.2f), new Vector3(3.5f, 2.6f, 0.1f), wood, pmFloor);
        Box("Wall_Lintel", doorAsm, new Vector3(-0.5f, 2.3f, 1.2f), new Vector3(1.0f, 0.6f, 0.1f), wood, pmFloor);

        // ---------------- work table (top surface at y = 0.85 m) ----------------
        Box("TableTop", table, new Vector3(-1.4f, 0.825f, 0), new Vector3(1.6f, 0.05f, 0.8f), wood, pmFloor);
        foreach (float x in new[] { -2.15f, -0.65f }) foreach (float z in new[] { -0.35f, 0.35f })
            Box("TableLeg", table, new Vector3(x, 0.4f, z), new Vector3(0.06f, 0.8f, 0.06f), dark, pmFloor);

        // ---------------- conveyor (x from -0.6 to 1.8, belt surface y = 0.85) ----------------
        Box("ConveyorFrame", conv, new Vector3(0.6f, 0.77f, 0), new Vector3(2.4f, 0.1f, 0.6f), dark, pmFloor);
        GameObject beltGo = Box("Belt", conv, new Vector3(0.6f, 0.835f, 0), new Vector3(2.4f, 0.03f, 0.5f), belt, pmBelt);
        Box("RailFront", conv, new Vector3(0.6f, 0.88f, -0.265f), new Vector3(2.4f, 0.06f, 0.03f), yellow, pmFloor);
        Box("RailBack", conv, new Vector3(0.6f, 0.88f, 0.265f), new Vector3(2.4f, 0.06f, 0.03f), yellow, pmFloor);
        foreach (float x in new[] { -0.57f, 1.77f }) foreach (float z in new[] { -0.27f, 0.27f })
            Box("ConveyorLeg", conv, new Vector3(x, 0.385f, z), new Vector3(0.06f, 0.77f, 0.06f), dark, pmFloor);
        foreach (float x in new[] { -0.55f, 1.75f })
        {
            GameObject roller = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            roller.name = "Roller"; roller.transform.SetParent(conv, false);
            roller.transform.localPosition = new Vector3(x, 0.80f, 0);
            roller.transform.localRotation = Quaternion.Euler(90, 0, 0);
            roller.transform.localScale = new Vector3(0.1f, 0.25f, 0.1f);
            roller.GetComponent<Renderer>().sharedMaterial = steel;
            Object.DestroyImmediate(roller.GetComponent<Collider>()); // visual only
        }

        // ---------------- sorting bin (open on the belt side) ----------------
        Box("BinFloor", bin, new Vector3(2.15f, 0.025f, 0), new Vector3(0.7f, 0.05f, 0.66f), bluePaint, pmFloor);
        Box("BinFar", bin, new Vector3(2.485f, 0.275f, 0), new Vector3(0.03f, 0.5f, 0.66f), bluePaint, pmFloor);
        Box("BinSideL", bin, new Vector3(2.15f, 0.275f, -0.315f), new Vector3(0.7f, 0.5f, 0.03f), bluePaint, pmFloor);
        Box("BinSideR", bin, new Vector3(2.15f, 0.275f, 0.315f), new Vector3(0.7f, 0.5f, 0.03f), bluePaint, pmFloor);

        // ---------------- DOOR : Rigidbody + HingeJoint ----------------
        GameObject door = new GameObject("Door");
        door.transform.SetParent(doorAsm, false);
        door.transform.localPosition = new Vector3(-0.98f, 0f, 1.2f);   // exactly on the hinge line
        Box("Panel", door.transform, new Vector3(0.48f, 1.0f, 0f), new Vector3(0.96f, 1.96f, 0.04f), doorMat, pmFloor);
        Box("Handle", door.transform, new Vector3(0.86f, 1.0f, -0.045f), new Vector3(0.04f, 0.14f, 0.05f), steel, pmSteel);
        Rigidbody doorRb = door.AddComponent<Rigidbody>();
        doorRb.mass = 12f; doorRb.angularDamping = 1.5f; doorRb.linearDamping = 0.05f;
        doorRb.interpolation = RigidbodyInterpolation.Interpolate;
        door.AddComponent<HingeJoint>();
        DoorController dc = door.AddComponent<DoorController>();
        dc.ApplyJointConfiguration(null);              // anchor, axis, limits (see DoorController)
        ObjectInteraction doorOi = door.AddComponent<ObjectInteraction>();
        SetStr(doorOi, "displayName", "Mechanical door (Hinge Joint)");
        SetEnum(doorOi, "dragMode", (int)ObjectInteraction.DragMode.Articulated);

        // ---------------- LEVER : Rigidbody + ConfigurableJoint ----------------
        GameObject stand = Box("ControlStand", panel, new Vector3(0.4f, 0.45f, -0.7f), new Vector3(0.4f, 0.9f, 0.25f), yellow, pmSteel);
        Rigidbody standRb = stand.AddComponent<Rigidbody>(); standRb.isKinematic = true;
        GameObject lampGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lampGo.name = "StatusLamp"; lampGo.transform.SetParent(panel, false);
        lampGo.transform.localPosition = new Vector3(0.55f, 0.93f, -0.7f); lampGo.transform.localScale = Vector3.one * 0.06f;
        lampGo.GetComponent<Renderer>().sharedMaterial = redMat; Object.DestroyImmediate(lampGo.GetComponent<Collider>());

        GameObject lever = new GameObject("Lever");
        lever.transform.SetParent(panel, false);
        lever.transform.localPosition = new Vector3(0.4f, 0.9f, -0.7f);    // exactly on the pivot
        GameObject rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rod.name = "Rod"; rod.transform.SetParent(lever.transform, false);
        rod.transform.localPosition = new Vector3(0, 0.12f, 0); rod.transform.localScale = new Vector3(0.03f, 0.12f, 0.03f);
        rod.GetComponent<Renderer>().sharedMaterial = steel;
        GameObject knob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        knob.name = "Knob"; knob.transform.SetParent(lever.transform, false);
        knob.transform.localPosition = new Vector3(0, 0.26f, 0); knob.transform.localScale = Vector3.one * 0.07f;
        knob.GetComponent<Renderer>().sharedMaterial = redMat;
        Rigidbody leverRb = lever.AddComponent<Rigidbody>();
        leverRb.mass = 0.4f; leverRb.useGravity = false;   // pivot friction/detent: lever stays where released
        leverRb.angularDamping = 2f; leverRb.interpolation = RigidbodyInterpolation.Interpolate;
        lever.AddComponent<ConfigurableJoint>();
        LeverController lc = lever.AddComponent<LeverController>();
        lc.ApplyJointConfiguration(standRb);
        ObjectInteraction leverOi = lever.AddComponent<ObjectInteraction>();
        SetStr(leverOi, "displayName", "Control lever (Configurable Joint)");
        SetEnum(leverOi, "dragMode", (int)ObjectInteraction.DragMode.Articulated);

        ConveyorBelt cb = beltGo.AddComponent<ConveyorBelt>();
        SetRef(cb, "lever", lc); SetRef(cb, "indicator", lampGo.GetComponent<Renderer>());

        // ---------------- manipulable pieces (8) ----------------
        Mesh gearMesh = ProceduralMeshes.Gear(24, 0.07f, 0.055f, 0.025f);
        AssetDatabase.CreateAsset(gearMesh, "Assets/Models/Gear_24.asset");
        float y = 0.85f;
        Piece(pieces, "Steel block", PrimitiveType.Cube, new Vector3(-1.95f, y + 0.04f, 0.15f), Vector3.one * 0.08f, 2.0f, steel, pmSteel);
        Piece(pieces, "Aluminium block", PrimitiveType.Cube, new Vector3(-1.75f, y + 0.035f, -0.15f), Vector3.one * 0.07f, 0.9f, aluminium, pmSteel);
        Piece(pieces, "Shaft", PrimitiveType.Cylinder, new Vector3(-1.55f, y + 0.03f, 0.2f), new Vector3(0.05f, 0.075f, 0.05f), 0.7f, steel, pmSteel, true);
        Piece(pieces, "Ball bearing", PrimitiveType.Sphere, new Vector3(-1.35f, y + 0.03f, -0.2f), Vector3.one * 0.06f, 0.25f, steel, pmSteel);
        Piece(pieces, "Plate", PrimitiveType.Cube, new Vector3(-1.15f, y + 0.01f, 0.05f), new Vector3(0.16f, 0.02f, 0.10f), 0.5f, aluminium, pmSteel);
        GameObject gear = Piece(pieces, "Gear", null, new Vector3(-0.95f, y + 0.02f, -0.1f), Vector3.one, 0.4f, steel, pmSteel);
        gear.AddComponent<MeshFilter>().sharedMesh = gearMesh;
        gear.AddComponent<MeshRenderer>().sharedMaterial = steel;
        MeshCollider gc = gear.AddComponent<MeshCollider>(); gc.convex = true; gc.sharedMesh = gearMesh; gc.sharedMaterial = pmSteel;
        Piece(pieces, "Rubber block", PrimitiveType.Cube, new Vector3(-1.65f, y + 0.035f, -0.28f), Vector3.one * 0.07f, 0.3f, rubber, pmRubber);
        Piece(pieces, "Slippery puck", PrimitiveType.Cylinder, new Vector3(-0.8f, y + 0.015f, 0.25f), new Vector3(0.08f, 0.015f, 0.08f), 0.2f, yellow, pmSlippery, true);

        // ---------------- TestCell (experiment arena, 3 m x 3 m inner) ----------------
        Transform cell = new GameObject("TestCell").transform;
        cell.position = new Vector3(7f, 0f, 0f);
        Box("CellFloorMark", cell, new Vector3(0, 0.002f, 0), new Vector3(3f, 0.004f, 3f), bluePaint, pmFloor).GetComponent<Collider>().enabled = false;
        Box("CellWall_N", cell, new Vector3(0, 0.75f, 1.55f), new Vector3(3.2f, 1.5f, 0.1f), concrete, pmFloor);
        Box("CellWall_S", cell, new Vector3(0, 0.75f, -1.55f), new Vector3(3.2f, 1.5f, 0.1f), concrete, pmFloor);
        Box("CellWall_E", cell, new Vector3(1.55f, 0.75f, 0), new Vector3(0.1f, 1.5f, 3f), concrete, pmFloor);
        Box("CellWall_W", cell, new Vector3(-1.55f, 0.75f, 0), new Vector3(0.1f, 1.5f, 3f), concrete, pmFloor);

        // ---------------- camera, light, managers ----------------
        Transform focusWs = new GameObject("Focus_Workstation").transform; focusWs.position = new Vector3(0.3f, 0.9f, 0f);
        Transform focusCell = new GameObject("Focus_TestCell").transform; focusCell.position = new Vector3(7f, 0.6f, 0f);

        GameObject camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        Camera cam = camGo.AddComponent<Camera>(); camGo.AddComponent<AudioListener>();
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 80f; cam.fieldOfView = 55f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.65f, 0.75f);
        camGo.transform.position = new Vector3(0.3f, 2.5f, -4f);
        camGo.transform.LookAt(focusWs.position);
        ObjectGrabber grabber = camGo.AddComponent<ObjectGrabber>();
        SetRef(grabber, "cam", cam);
        CameraOrbit orbit = camGo.AddComponent<CameraOrbit>();
        SetRef(orbit, "pivot", focusWs); SetRef(orbit, "workstationFocus", focusWs); SetRef(orbit, "testCellFocus", focusCell); SetRef(orbit, "grabber", grabber);

        GameObject lightGo = new GameObject("Directional Light");
        Light l = lightGo.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.2f; l.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);

        GameObject mgr = new GameObject("_Managers");
        PerformanceMonitor pm = mgr.AddComponent<PerformanceMonitor>();
        PhysicsExperimentManager em = mgr.AddComponent<PhysicsExperimentManager>();
        SetRef(em, "arenaCenter", cell); SetRef(em, "monitor", pm); SetRef(em, "unitMaterial", pmSteel); SetRef(em, "unitVisualMaterial", yellow);
        InteractionUI ui = mgr.AddComponent<InteractionUI>();
        SetRef(ui, "grabber", grabber); SetRef(ui, "monitor", pm); SetRef(ui, "experiments", em);
        SetRef(ui, "door", dc); SetRef(ui, "lever", lc); SetRef(ui, "cameraOrbit", orbit);

        // ---------------- prefabs for the pieces, save scene ----------------
        for (int i = 0; i < pieces.childCount; i++)
            PrefabUtility.SaveAsPrefabAssetAndConnect(pieces.GetChild(i).gameObject, "Assets/Prefabs/" + pieces.GetChild(i).name.Replace(' ', '_') + ".prefab", InteractionMode.AutomatedAction);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[TP4] Scene built: " + ScenePath + "  -> press Play.");
    }

    // ------------------------------------------------------------------ helpers
    private static Transform Child(Transform parent, string name)
    {
        Transform t = new GameObject(name).transform; t.SetParent(parent, false); return t;
    }

    private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material m, PhysicsMaterial pm)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = m;
        if (pm != null) go.GetComponent<Collider>().sharedMaterial = pm;
        return go;
    }

    /// <summary>Creates a pickable piece: Rigidbody + Collider + ObjectInteraction.</summary>
    private static GameObject Piece(Transform parent, string name, PrimitiveType? type, Vector3 pos, Vector3 scale, float mass,
                                    Material m, PhysicsMaterial pm, bool keepCapsule = false)
    {
        GameObject go = type.HasValue ? GameObject.CreatePrimitive(type.Value) : new GameObject();
        go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = pos; go.transform.localScale = scale;
        if (type.HasValue)
        {
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.GetComponent<Collider>().sharedMaterial = pm;
        }
        Rigidbody rb = go.AddComponent<Rigidbody>();
        rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        ObjectInteraction oi = go.AddComponent<ObjectInteraction>();
        SetStr(oi, "displayName", name);
        return go;
    }

    private static void SetRef(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(field);
        if (p == null) { Debug.LogWarning("[TP4] Field not found: " + field); return; }
        p.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void SetStr(Object target, string field, string value)
    {
        var so = new SerializedObject(target); so.FindProperty(field).stringValue = value; so.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void SetEnum(Object target, string field, int value)
    {
        var so = new SerializedObject(target); so.FindProperty(field).enumValueIndex = value; so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Material Mat(string name, Color c, float metallic, float smooth)
    {
        bool urp = GraphicsSettings.currentRenderPipeline != null;
        Shader sh = urp ? Shader.Find("Universal Render Pipeline/Lit") : null;
        if (sh == null) sh = Shader.Find("Standard");
        var m = new Material(sh) { name = name };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        string path = "Assets/Materials/" + name + ".mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static PhysicsMaterial PMat(string name, float dyn, float stat, float bounce, PhysicsMaterialCombine fc, PhysicsMaterialCombine bc)
    {
        var p = new PhysicsMaterial(name) { dynamicFriction = dyn, staticFriction = stat, bounciness = bounce, frictionCombine = fc, bounceCombine = bc };
        string path = "Assets/Materials/" + name + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(p, path);
        return p;
    }

    private static void CreateMaterials()
    {
        steel = Mat("M_Steel", new Color(0.62f, 0.64f, 0.68f), 0.9f, 0.6f);
        aluminium = Mat("M_Aluminium", new Color(0.80f, 0.82f, 0.85f), 0.8f, 0.5f);
        rubber = Mat("M_Rubber", new Color(0.12f, 0.12f, 0.12f), 0f, 0.2f);
        yellow = Mat("M_SafetyYellow", new Color(0.95f, 0.75f, 0.1f), 0f, 0.4f);
        concrete = Mat("M_Concrete", new Color(0.55f, 0.55f, 0.55f), 0f, 0.1f);
        wood = Mat("M_Wood", new Color(0.55f, 0.38f, 0.22f), 0f, 0.2f);
        belt = Mat("M_Belt", new Color(0.08f, 0.08f, 0.09f), 0f, 0.1f);
        dark = Mat("M_DarkMetal", new Color(0.2f, 0.22f, 0.25f), 0.6f, 0.4f);
        redMat = Mat("M_Red", new Color(0.85f, 0.1f, 0.1f), 0f, 0.5f);
        glowMat = Mat("M_Green", new Color(0.1f, 0.8f, 0.2f), 0f, 0.5f);
        doorMat = Mat("M_Door", new Color(0.25f, 0.45f, 0.7f), 0.2f, 0.4f);
        bluePaint = Mat("M_BluePaint", new Color(0.2f, 0.35f, 0.6f), 0f, 0.3f);

        pmSteel = PMat("PM_Steel", 0.4f, 0.5f, 0.10f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Average);
        pmRubber = PMat("PM_Rubber", 0.9f, 1.0f, 0.60f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Average);
        pmBelt = PMat("PM_Belt", 0.8f, 0.9f, 0.0f, PhysicsMaterialCombine.Maximum, PhysicsMaterialCombine.Minimum);
        pmSlippery = PMat("PM_Slippery", 0.05f, 0.08f, 0.05f, PhysicsMaterialCombine.Minimum, PhysicsMaterialCombine.Average);
        pmFloor = PMat("PM_Floor", 0.6f, 0.7f, 0.05f, PhysicsMaterialCombine.Average, PhysicsMaterialCombine.Average);
    }
}
#endif
