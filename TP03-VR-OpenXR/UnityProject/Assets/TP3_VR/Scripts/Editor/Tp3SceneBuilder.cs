using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TP3VR.EditorTools
{
    /// <summary>Menu: Tools > TP3 VR > Generate Complete Scene</summary>
    public static class Tp3SceneBuilder
    {
        private const string ScenePath = Tp3Assets.ScenesFolder + "/TP3_VR_Workcell.unity";
        private const float TableTop = 0.80f;

        [MenuItem("Tools/TP3 VR/Generate Complete Scene", false, 10)]
        public static void Generate()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Tp3Assets.EnsureFolder(Tp3Assets.ScenesFolder);
            if (!Tp3Assets.UsesUrp)
                Debug.LogWarning("[TP3] URP is NOT the active render pipeline: Standard shader is used. Create the project from the 'Universal 3D' template (or assign a URP asset) to meet the TP.");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var env = Tp3Assets.Group("Environment");
            var cell = Tp3Assets.Group("Workcell");
            var robotGroup = Tp3Assets.Group("Robot");
            var items = Tp3Assets.Group("Interactables");
            var xr = Tp3Assets.Group("XR");
            var managers = Tp3Assets.Group("Managers");
            var ui = Tp3Assets.Group("UI");

            BuildEnvironment(env);
            BuildWorkcell(cell);
            var robot = Tp3RobotBuilder.Build(robotGroup, new Vector3(0f, TableTop, 1.75f), 180f);
            var tool = BuildInteractables(items, out TargetZone zone);
            Tp3RigBuilder.Build(xr);

            var reset = new GameObject("ResetManager").AddComponent<ResetManager>();
            reset.transform.SetParent(managers, false);
            reset.Configure(robot.Arm);

            BuildHud(ui, robot, tool, zone);

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[TP3] Scene generated: " + ScenePath + ". Run 'Tools > TP3 VR > Validate Scene', then press Play.");
        }

        // ---------------- environment ----------------
        private static void BuildEnvironment(Transform env)
        {
            var floorMat = Tp3Assets.Mat("Floor_Concrete", new Color(0.42f, 0.43f, 0.45f), 0f, 0.2f);
            var wallMat = Tp3Assets.Mat("Wall_Light", new Color(0.78f, 0.8f, 0.82f), 0f, 0.1f);
            Tp3Assets.Prim(PrimitiveType.Cube, "Floor", env, new Vector3(0, -0.05f, 2), new Vector3(12, 0.1f, 12), floorMat);
            Tp3Assets.Prim(PrimitiveType.Cube, "Wall_Back", env, new Vector3(0, 1.75f, 8), new Vector3(12, 3.5f, 0.2f), wallMat);
            Tp3Assets.Prim(PrimitiveType.Cube, "Wall_Front", env, new Vector3(0, 1.75f, -4), new Vector3(12, 3.5f, 0.2f), wallMat);
            Tp3Assets.Prim(PrimitiveType.Cube, "Wall_Left", env, new Vector3(-6, 1.75f, 2), new Vector3(0.2f, 3.5f, 12), wallMat);
            Tp3Assets.Prim(PrimitiveType.Cube, "Wall_Right", env, new Vector3(6, 1.75f, 2), new Vector3(0.2f, 3.5f, 12), wallMat);

            var lightGo = new GameObject("Directional Light");
            lightGo.transform.SetParent(env, false);
            lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);
            var l = lightGo.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.1f; l.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.62f);
        }

        private static void BuildWorkcell(Transform cell)
        {
            var wood = Tp3Assets.Mat("Table_Top", new Color(0.55f, 0.4f, 0.25f), 0f, 0.3f);
            var steel = Tp3Assets.Mat("Table_Legs", new Color(0.3f, 0.3f, 0.33f), 0.6f, 0.4f);
            var yellow = Tp3Assets.Mat("Safety_Yellow", new Color(1f, 0.85f, 0.05f), 0f, 0.3f);

            Tp3Assets.Prim(PrimitiveType.Cube, "Table_Top", cell, new Vector3(0, 0.77f, 1.3f), new Vector3(2.0f, 0.06f, 1.2f), wood);
            foreach (float x in new[] { -0.94f, 0.94f })
                foreach (float z in new[] { 0.76f, 1.84f })
                    Tp3Assets.Prim(PrimitiveType.Cube, "Table_Leg", cell, new Vector3(x, 0.385f, z), new Vector3(0.06f, 0.77f, 0.06f), steel);

            Tp3Assets.Prim(PrimitiveType.Cube, "Cell_FloorMarking", cell, new Vector3(0, 0.006f, 1.3f), new Vector3(3.4f, 0.01f, 2.6f), yellow, false);
            foreach (float x in new[] { -1.7f, 1.7f })
                foreach (float z in new[] { 0f, 2.6f })
                    Tp3Assets.Cyl("Safety_Post", cell, new Vector3(x, 0.5f, z), 0.06f, 1.0f, yellow);
            // Rails: back and both sides (front is open for the operator)
            Tp3Assets.Prim(PrimitiveType.Cube, "Safety_Rail_Back", cell, new Vector3(0, 0.9f, 2.6f), new Vector3(3.4f, 0.04f, 0.04f), yellow);
            Tp3Assets.Prim(PrimitiveType.Cube, "Safety_Rail_Left", cell, new Vector3(-1.7f, 0.9f, 1.3f), new Vector3(0.04f, 0.04f, 2.6f), yellow);
            Tp3Assets.Prim(PrimitiveType.Cube, "Safety_Rail_Right", cell, new Vector3(1.7f, 0.9f, 1.3f), new Vector3(0.04f, 0.04f, 2.6f), yellow);
        }

        // ---------------- interactables ----------------
        private static Transform BuildInteractables(Transform parent, out TargetZone zone)
        {
            var bouncy = Tp3Assets.BouncyMaterial();
            float z = 0.95f;
            Grabbable(PrimitiveType.Cube, "Cube_Red", parent, new Vector3(-0.75f, TableTop + 0.042f, z), Vector3.one * 0.08f, Tp3Assets.Mat("Obj_Red", new Color(0.9f, 0.15f, 0.15f)), 0.4f);
            Grabbable(PrimitiveType.Cube, "Cube_Blue", parent, new Vector3(-0.55f, TableTop + 0.042f, z), Vector3.one * 0.08f, Tp3Assets.Mat("Obj_Blue", new Color(0.15f, 0.3f, 0.9f)), 0.4f);
            Grabbable(PrimitiveType.Cube, "Cube_Green", parent, new Vector3(-0.35f, TableTop + 0.042f, z), Vector3.one * 0.08f, Tp3Assets.Mat("Obj_Green", new Color(0.15f, 0.7f, 0.25f)), 0.4f);
            Grabbable(PrimitiveType.Cylinder, "Cylinder_Orange", parent, new Vector3(-0.15f, TableTop + 0.062f, z), new Vector3(0.07f, 0.06f, 0.07f), Tp3Assets.Mat("Obj_Orange", new Color(1f, 0.55f, 0.1f)), 0.5f);
            Grabbable(PrimitiveType.Cylinder, "Cylinder_Cyan", parent, new Vector3(0.05f, TableTop + 0.062f, z), new Vector3(0.07f, 0.06f, 0.07f), Tp3Assets.Mat("Obj_Cyan", new Color(0.1f, 0.8f, 0.85f)), 0.5f);
            Grabbable(PrimitiveType.Sphere, "Ball_Bouncy", parent, new Vector3(0.25f, TableTop + 0.042f, z), Vector3.one * 0.08f, Tp3Assets.Mat("Obj_White", Color.white), 0.2f, bouncy);

            // Grabbable control gizmo / tool: a small block with RGB axes (acts as a target frame for the TCP)
            var toolGo = new GameObject("ToolGizmo_Target");
            toolGo.transform.SetParent(parent, false);
            toolGo.transform.position = new Vector3(0.45f, TableTop + 0.04f, 1.3f);
            var box = toolGo.AddComponent<BoxCollider>(); box.size = Vector3.one * 0.07f;
            var rb = toolGo.AddComponent<Rigidbody>(); rb.mass = 0.3f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var grab = toolGo.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.throwOnDetach = true;
            toolGo.AddComponent<ResettableObject>();
            toolGo.AddComponent<TcpMarker>();
            Tp3Assets.Prim(PrimitiveType.Cube, "ToolBody", toolGo.transform, Vector3.zero, Vector3.one * 0.06f, Tp3Assets.Mat("Tool_Grey", new Color(0.35f, 0.35f, 0.4f)), false);
            Tp3Assets.AxisArms(toolGo.transform, 0.12f, 0.008f);

            // Target zone
            var zoneGo = new GameObject("TargetZone");
            zoneGo.transform.SetParent(parent, false);
            zoneGo.transform.position = new Vector3(0.65f, TableTop + 0.125f, 0.95f);
            var trig = zoneGo.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.size = new Vector3(0.28f, 0.25f, 0.28f);
            var plate = Tp3Assets.Prim(PrimitiveType.Cube, "Plate", zoneGo.transform, new Vector3(0, -0.12f, 0), new Vector3(0.28f, 0.01f, 0.28f),
                                       Tp3Assets.Mat("Zone_Dim", new Color(0.1f, 0.4f, 0.15f)), false);
            zone = zoneGo.AddComponent<TargetZone>();
            zone.Configure(plate.GetComponent<Renderer>());
            return toolGo.transform;
        }

        private static GameObject Grabbable(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale,
                                            Material mat, float mass, PhysicsMaterial physics = null)
        {
            var go = Tp3Assets.Prim(type, name, parent, pos, scale, mat);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            if (physics != null) go.GetComponent<Collider>().sharedMaterial = physics;
            var grab = go.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.throwOnDetach = true;
            go.AddComponent<ResettableObject>();
            return go;
        }

        // ---------------- HUD ----------------
        private static void BuildHud(Transform parent, RobotBuildResult robot, Transform tool, TargetZone zone)
        {
            var canvasGo = new GameObject("HUD_Canvas");
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            const string controls =
                "<b>CONTROLES</b>\n" +
                "<b>Simulateur XR</b> : voir son panneau a l'ecran (deplacement, tete, mains,\n" +
                "  gachette, grip) - touches affichees par le simulateur.\n" +
                "<b>Robot</b> : 1-4 choisir l'articulation | Haut/Bas tourner | Home = pose initiale\n" +
                "<b>Rayon</b> : viser un maillon du robot + gachette = selectionner l'articulation\n" +
                "<b>Mains</b> : grip pres d'un objet (direct) ou gachette en visant (rayon)\n" +
                "<b>Reset global</b> : Backspace";
            MakePanel(canvasGo.transform, "ControlsPanel", new Vector2(0, 1), new Vector2(700, 230), controls, 22);
            var status = MakePanel(canvasGo.transform, "StatusPanel", new Vector2(1, 1), new Vector2(760, 230), "", 22);

            var hud = canvasGo.AddComponent<Tp3Hud>();
            hud.Configure(status, robot.Arm, robot.Tcp, tool, zone);
        }

        private static Text MakePanel(Transform canvas, string name, Vector2 anchor, Vector2 size, string text, int fontSize)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas, false);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = anchor; rt.sizeDelta = size;
            rt.anchoredPosition = new Vector2(anchor.x < 0.5f ? 20 : -20, -20);
            var img = panel.GetComponent<Image>(); img.color = new Color(0, 0, 0, 0.6f); img.raycastTarget = false;

            var tgo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tgo.transform.SetParent(panel.transform, false);
            var trt = tgo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14, 10); trt.offsetMax = new Vector2(-14, -10);
            var t = tgo.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize; t.color = Color.white; t.alignment = TextAnchor.UpperLeft;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true; t.raycastTarget = false; t.text = text;
            return t;
        }

        private static void AddToBuildSettings(string path)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == path)) list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
