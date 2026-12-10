using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

// ============================================================
// TP5SceneBuilder.cs  (script d'ÉDITEUR, dossier Assets/Editor)
// Rôle : construire automatiquement la scène complète du TP5 :
// arène, robot, capteur, voyant, gyrophare, 4 AudioSource 3D,
// opérateur, systèmes, HUD 2D + HUD 3D, et relier toutes les références.
// Menu : TP5 > Construire la scène complète
// ============================================================
public static class TP5SceneBuilder
{
    private const string ScenePath = "Assets/Scenes/MainScene.unity";
    private static DefaultControls.Resources uiResources;

    [MenuItem("TP5/Construire la scène complète")]
    public static void BuildScene()
    {
        if (!EditorUtility.DisplayDialog("TP5",
            "Cette commande crée la scène « MainScene » et remplace la scène ouverte. Continuer ?",
            "Oui", "Annuler")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        AssetDatabase.Refresh();
        EnsureFolder("Assets/Scenes");
        EnsureFolder("Assets/Materials");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        PrepareUiResources();

        // ---------------- Matériaux ----------------
        Material matFloor = MakeMaterial("M_Floor", new Color(0.35f, 0.38f, 0.42f));
        Material matWall = MakeMaterial("M_Wall", new Color(0.55f, 0.6f, 0.68f));
        Material matRobot = MakeMaterial("M_RobotBody", new Color(0.15f, 0.4f, 0.85f));
        Material matNose = MakeMaterial("M_RobotNose", new Color(1f, 0.85f, 0.1f));
        Material matMarker = MakeMaterial("M_Waypoint", new Color(1f, 0.85f, 0.1f));
        Material matObstacle = MakeMaterial("M_Obstacle", new Color(0.85f, 0.2f, 0.6f));
        Material matLamp = MakeMaterial("M_StatusLamp", Color.gray);
        Material matBeacon = MakeMaterial("M_BeaconDome", new Color(0.25f, 0.05f, 0.05f));

        // ---------------- Lumière et ambiance ----------------
        GameObject sun = new GameObject("Directional Light");
        Light sunLight = sun.AddComponent<Light>();
        sunLight.type = LightType.Directional;
        sunLight.intensity = 1f;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.5f);

        // ---------------- Environnement ----------------
        GameObject environment = new GameObject("Environment");
        MakePrimitive(PrimitiveType.Cube, "Floor", environment.transform, new Vector3(0f, -0.1f, 0f), new Vector3(20f, 0.2f, 20f), matFloor, true);
        MakePrimitive(PrimitiveType.Cube, "Wall_North", environment.transform, new Vector3(0f, 1f, 10.25f), new Vector3(20.5f, 2f, 0.5f), matWall, true);
        MakePrimitive(PrimitiveType.Cube, "Wall_South", environment.transform, new Vector3(0f, 1f, -10.25f), new Vector3(20.5f, 2f, 0.5f), matWall, true);
        MakePrimitive(PrimitiveType.Cube, "Wall_East", environment.transform, new Vector3(10.25f, 1f, 0f), new Vector3(0.5f, 2f, 20.5f), matWall, true);
        MakePrimitive(PrimitiveType.Cube, "Wall_West", environment.transform, new Vector3(-10.25f, 1f, 0f), new Vector3(0.5f, 2f, 20.5f), matWall, true);

        GameObject obstacle = MakePrimitive(PrimitiveType.Cube, "Obstacle", null, new Vector3(0f, 0.5f, 0f), Vector3.one, matObstacle, true);
        obstacle.SetActive(false);   // activé depuis le panneau Réglages

        GameObject waypointsRoot = new GameObject("Waypoints");
        Transform waypointA = MakeWaypoint("Waypoint_A", waypointsRoot.transform, new Vector3(-6f, 0f, 0f), matMarker);
        Transform waypointB = MakeWaypoint("Waypoint_B", waypointsRoot.transform, new Vector3(6f, 0f, 0f), matMarker);

        // ---------------- Robot ----------------
        GameObject robotObject = new GameObject("Robot");
        robotObject.transform.position = new Vector3(-6f, 0.05f, 0f);
        robotObject.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
        Rigidbody robotBody = robotObject.AddComponent<Rigidbody>();
        robotBody.mass = 20f;
        BoxCollider robotCollider = robotObject.AddComponent<BoxCollider>();
        robotCollider.center = new Vector3(0f, 0.25f, 0f);
        robotCollider.size = new Vector3(1f, 0.5f, 1.2f);

        MakePrimitive(PrimitiveType.Cube, "Body", robotObject.transform, new Vector3(0f, 0.25f, 0f), new Vector3(1f, 0.5f, 1.2f), matRobot, false);
        MakePrimitive(PrimitiveType.Cube, "FrontMarker", robotObject.transform, new Vector3(0f, 0.3f, 0.5f), new Vector3(0.6f, 0.1f, 0.2f), matNose, false);

        RobotController robotController = robotObject.AddComponent<RobotController>();
        CollisionDetector collisionDetector = robotObject.AddComponent<CollisionDetector>();
        robotController.waypoints = new Transform[] { waypointA, waypointB };
        collisionDetector.robot = robotController;

        // Capteur de distance (devant le robot)
        GameObject sensorObject = new GameObject("DistanceSensorOrigin");
        sensorObject.transform.SetParent(robotObject.transform, false);
        sensorObject.transform.localPosition = new Vector3(0f, 0.25f, 0.65f);
        DistanceSensor distanceSensor = sensorObject.AddComponent<DistanceSensor>();

        // Voyant d'état
        GameObject lampObject = MakePrimitive(PrimitiveType.Sphere, "StatusLamp", robotObject.transform, new Vector3(-0.3f, 0.62f, -0.3f), new Vector3(0.25f, 0.25f, 0.25f), matLamp, false);
        GameObject lampLightObject = new GameObject("StatusLampLight");
        lampLightObject.transform.SetParent(lampObject.transform, false);
        Light lampLight = lampLightObject.AddComponent<Light>();
        lampLight.type = LightType.Point;
        lampLight.range = 3f;
        lampLight.intensity = 1.5f;
        StatusLight statusLight = lampObject.AddComponent<StatusLight>();
        statusLight.robot = robotController;
        statusLight.lampRenderer = lampObject.GetComponent<Renderer>();
        statusLight.lampLight = lampLight;

        // Gyrophare
        GameObject beaconObject = new GameObject("Beacon");
        beaconObject.transform.SetParent(robotObject.transform, false);
        beaconObject.transform.localPosition = new Vector3(0.3f, 0.5f, -0.3f);
        GameObject domeObject = MakePrimitive(PrimitiveType.Sphere, "BeaconDome", beaconObject.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.3f, 0.3f, 0.3f), matBeacon, false);
        GameObject rotorObject = new GameObject("BeaconRotor");
        rotorObject.transform.SetParent(beaconObject.transform, false);
        rotorObject.transform.localPosition = new Vector3(0f, 0.12f, 0f);
        Light beaconLight = rotorObject.AddComponent<Light>();
        beaconLight.type = LightType.Spot;
        beaconLight.color = Color.red;
        beaconLight.range = 8f;
        beaconLight.spotAngle = 60f;
        beaconLight.intensity = 5f;
        beaconLight.enabled = false;
        BeaconLight beacon = beaconObject.AddComponent<BeaconLight>();
        beacon.rotor = rotorObject.transform;
        beacon.domeRenderer = domeObject.GetComponent<Renderer>();
        beacon.beaconLight = beaconLight;

        // Sons 3D (Spatial Blend = 1)
        AudioClip clipMotor = LoadClip("motor_loop.wav");
        AudioClip clipMovement = LoadClip("movement_loop.wav");
        AudioClip clipWarning = LoadClip("warning_loop.wav");
        AudioClip clipCollision = LoadClip("collision.wav");
        AudioSource motorSource = MakeAudioSource(robotObject.transform, "AudioMotor", clipMotor, true, 0.6f);
        AudioSource movementSource = MakeAudioSource(robotObject.transform, "AudioMovement", clipMovement, true, 0.8f);
        AudioSource warningSource = MakeAudioSource(robotObject.transform, "AudioWarning", clipWarning, true, 0.7f);
        AudioSource collisionSource = MakeAudioSource(robotObject.transform, "AudioCollision", clipCollision, false, 1f);

        // HUD 3D au-dessus du robot
        GameObject worldCanvasObject = new GameObject("WorldStatusCanvas", typeof(RectTransform), typeof(Canvas));
        worldCanvasObject.transform.SetParent(robotObject.transform, false);
        worldCanvasObject.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        worldCanvasObject.transform.localScale = Vector3.one * 0.005f;
        worldCanvasObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        worldCanvasObject.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 200f);
        Image worldBackground = worldCanvasObject.AddComponent<Image>();
        worldBackground.color = new Color(0.02f, 0.12f, 0.3f, 0.85f);
        Text worldText = MakeText(worldCanvasObject.transform, "WorldStateText", "", 60, TextAnchor.MiddleCenter, Color.white);
        StretchRect(worldText.gameObject, 10f);
        worldCanvasObject.AddComponent<BillboardLabel>();

        // ---------------- Opérateur (caméra + AudioListener) ----------------
        GameObject operatorObject = new GameObject("Operator");
        operatorObject.transform.position = new Vector3(0f, 1.7f, -8f);
        operatorObject.transform.rotation = Quaternion.Euler(10f, 0f, 0f);
        operatorObject.tag = "MainCamera";
        Camera operatorCamera = operatorObject.AddComponent<Camera>();
        operatorCamera.clearFlags = CameraClearFlags.SolidColor;
        operatorCamera.backgroundColor = new Color(0.1f, 0.12f, 0.16f);
        operatorCamera.fieldOfView = 60f;
        operatorObject.AddComponent<AudioListener>();
        operatorObject.AddComponent<OperatorController>();

        // ---------------- Systèmes ----------------
        GameObject systems = new GameObject("Systems");

        GameObject safetyObject = new GameObject("SafetyManager");
        safetyObject.transform.SetParent(systems.transform, false);
        SafetyManager safetyManager = safetyObject.AddComponent<SafetyManager>();
        safetyManager.robot = robotController;
        safetyManager.sensor = distanceSensor;
        safetyManager.collisionDetector = collisionDetector;
        robotController.safety = safetyManager;
        beacon.safety = safetyManager;

        GameObject dispatcherObject = new GameObject("CommandDispatcher");
        dispatcherObject.transform.SetParent(systems.transform, false);
        CommandDispatcher dispatcher = dispatcherObject.AddComponent<CommandDispatcher>();
        dispatcher.robot = robotController;

        GameObject audioObject = new GameObject("AudioManager");
        audioObject.transform.SetParent(systems.transform, false);
        RobotAudioManager audioManager = audioObject.AddComponent<RobotAudioManager>();
        audioManager.robot = robotController;
        audioManager.safety = safetyManager;
        audioManager.collisionDetector = collisionDetector;
        audioManager.motorSource = motorSource;
        audioManager.movementSource = movementSource;
        audioManager.warningSource = warningSource;
        audioManager.collisionSource = collisionSource;

        GameObject voiceObject = new GameObject("VoiceSystem");
        voiceObject.transform.SetParent(systems.transform, false);
        MicrophoneInput microphone = voiceObject.AddComponent<MicrophoneInput>();
        VoiceCommandRecognizer voice = voiceObject.AddComponent<VoiceCommandRecognizer>();
        voice.dispatcher = dispatcher;
        voice.microphone = microphone;

        // ---------------- HUD 2D ----------------
        GameObject canvasObject = new GameObject("Canvas_HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Color panelColor = new Color(0.02f, 0.12f, 0.3f, 0.85f);

        GameObject statusPanel = MakePanel(canvasObject.transform, "StatusPanel", panelColor);
        SetRect(statusPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(720f, 430f));
        Text statusText = MakeText(statusPanel.transform, "StatusText", "", 24, TextAnchor.UpperLeft, Color.white);
        StretchRect(statusText.gameObject, 15f);

        GameObject logPanel = MakePanel(canvasObject.transform, "LogPanel", panelColor);
        SetRect(logPanel, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(720f, 300f));
        Text logText = MakeText(logPanel.transform, "LogText", "", 20, TextAnchor.UpperLeft, Color.white);
        StretchRect(logText.gameObject, 15f);

        Button startButton = MakeButton(canvasObject.transform, "Button_Start", "DÉMARRER", new Color(0.1f, 0.6f, 0.25f), -560f);
        Button stopButton = MakeButton(canvasObject.transform, "Button_Stop", "ARRÊTER", new Color(0.9f, 0.55f, 0.1f), -280f);
        Button emergencyButton = MakeButton(canvasObject.transform, "Button_Emergency", "URGENCE", new Color(0.8f, 0.1f, 0.1f), 0f);
        Button resetButton = MakeButton(canvasObject.transform, "Button_Reset", "RÉINITIALISER", new Color(0.2f, 0.4f, 0.8f), 280f);
        Button settingsButton = MakeButton(canvasObject.transform, "Button_Settings", "RÉGLAGES", new Color(0.35f, 0.4f, 0.5f), 560f);

        Text hintText = MakeText(canvasObject.transform, "HintText",
            "Opérateur : W/S avancer, A/D côté, Q/E tourner  |  Voix : « Démarrer », « Arrêter », « Urgence »",
            22, TextAnchor.LowerLeft, Color.white);
        SetRect(hintText.gameObject, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 120f), new Vector2(1400f, 40f));

        // Panneau de réglages
        GameObject settingsRoot = MakePanel(canvasObject.transform, "SettingsPanel", new Color(0.02f, 0.12f, 0.3f, 0.92f));
        SetRect(settingsRoot, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-20f, -60f), new Vector2(560f, 560f));
        Text settingsTitle = MakeText(settingsRoot.transform, "Title", "<b>RÉGLAGES</b>", 30, TextAnchor.MiddleCenter, Color.white);
        SetRect(settingsTitle.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -15f), new Vector2(520f, 40f));

        Text speedLabel = MakeRowLabel(settingsRoot.transform, "SpeedLabel", -70f);
        Slider speedSlider = MakeSlider(settingsRoot.transform, "SpeedSlider", 0.5f, 4f, 2f, false, -112f);
        Text latencyLabel = MakeRowLabel(settingsRoot.transform, "LatencyLabel", -170f);
        Slider latencySlider = MakeSlider(settingsRoot.transform, "LatencySlider", 0f, 1500f, 300f, true, -212f);
        Text safetyLabel = MakeRowLabel(settingsRoot.transform, "SafetyLabel", -270f);
        Slider safetySlider = MakeSlider(settingsRoot.transform, "SafetySlider", 0f, 3f, 1.5f, false, -312f);
        Text volumeLabel = MakeRowLabel(settingsRoot.transform, "VolumeLabel", -370f);
        Slider volumeSlider = MakeSlider(settingsRoot.transform, "VolumeSlider", 0f, 1f, 1f, false, -412f);

        GameObject toggleObject = DefaultControls.CreateToggle(uiResources);
        toggleObject.name = "ObstacleToggle";
        toggleObject.transform.SetParent(settingsRoot.transform, false);
        SetRect(toggleObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -475f), new Vector2(500f, 30f));
        Toggle obstacleToggle = toggleObject.GetComponent<Toggle>();
        obstacleToggle.isOn = false;
        Text toggleLabel = toggleObject.GetComponentInChildren<Text>();
        toggleLabel.text = "Obstacle sur le trajet du robot";
        toggleLabel.color = Color.white;
        toggleLabel.fontSize = 24;
        toggleLabel.font = GetUiFont();

        // Scripts du HUD (sur Canvas_HUD)
        SettingsPanel settingsPanel = canvasObject.AddComponent<SettingsPanel>();
        settingsPanel.panelRoot = settingsRoot;
        settingsPanel.robot = robotController;
        settingsPanel.dispatcher = dispatcher;
        settingsPanel.safety = safetyManager;
        settingsPanel.obstacle = obstacle;
        settingsPanel.speedSlider = speedSlider;
        settingsPanel.latencySlider = latencySlider;
        settingsPanel.safetySlider = safetySlider;
        settingsPanel.volumeSlider = volumeSlider;
        settingsPanel.obstacleToggle = obstacleToggle;
        settingsPanel.speedLabel = speedLabel;
        settingsPanel.latencyLabel = latencyLabel;
        settingsPanel.safetyLabel = safetyLabel;
        settingsPanel.volumeLabel = volumeLabel;

        HudManager hud = canvasObject.AddComponent<HudManager>();
        hud.robot = robotController;
        hud.dispatcher = dispatcher;
        hud.safety = safetyManager;
        hud.sensor = distanceSensor;
        hud.voice = voice;
        hud.microphone = microphone;
        hud.settingsPanel = settingsPanel;
        hud.startButton = startButton;
        hud.stopButton = stopButton;
        hud.emergencyButton = emergencyButton;
        hud.resetButton = resetButton;
        hud.settingsButton = settingsButton;
        hud.statusText = statusText;
        hud.logText = logText;
        hud.worldStateText = worldText;

        // ---------------- EventSystem (clics sur le HUD) ----------------
        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
        eventSystemObject.AddComponent<InputSystemUIInputModule>();
#else
        eventSystemObject.AddComponent<StandaloneInputModule>();
#endif

        // ---------------- Sauvegarde ----------------
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();

        string missingSounds = "";
        if (clipMotor == null || clipMovement == null || clipWarning == null || clipCollision == null)
        {
            missingSounds = "\n\nATTENTION : des fichiers .wav sont absents de Assets/Audio. Lancez Tools/generate_audio.py puis reconstruisez la scène.";
        }
        EditorUtility.DisplayDialog("TP5", "Scène créée : " + ScenePath + "\nAppuyez sur Play pour tester." + missingSounds, "OK");
    }

    // ============================================================
    // Fonctions utilitaires
    // ============================================================
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

    private static Shader GetDefaultShader()
    {
        RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
        if (pipeline != null && pipeline.defaultMaterial != null) return pipeline.defaultMaterial.shader;
        return Shader.Find("Standard");
    }

    private static Material MakeMaterial(string name, Color color)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(GetDefaultShader());
            AssetDatabase.CreateAsset(material, path);
        }
        material.color = color;
        return material;
    }

    private static GameObject MakePrimitive(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material, bool keepCollider)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static Transform MakeWaypoint(string name, Transform parent, Vector3 position, Material markerMaterial)
    {
        GameObject waypoint = new GameObject(name);
        waypoint.transform.SetParent(parent, false);
        waypoint.transform.position = position;
        MakePrimitive(PrimitiveType.Cylinder, "Marker", waypoint.transform, new Vector3(0f, 0.01f, 0f), new Vector3(0.8f, 0.01f, 0.8f), markerMaterial, false);
        return waypoint.transform;
    }

    private static AudioClip LoadClip(string fileName)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + fileName);
        if (clip == null) Debug.LogWarning("TP5 : son manquant Assets/Audio/" + fileName);
        return clip;
    }

    private static AudioSource MakeAudioSource(Transform parent, string name, AudioClip clip, bool loop, float volume)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        AudioSource source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = loop;
        source.playOnAwake = false;
        source.volume = volume;
        source.spatialBlend = 1f;                        // 1 = son entièrement 3D
        source.rolloffMode = AudioRolloffMode.Linear;    // le volume baisse linéairement avec la distance
        source.minDistance = 1f;                         // volume maximal en dessous de 1 m
        source.maxDistance = 18f;                        // silence au-delà de 18 m
        source.dopplerLevel = 0f;
        return source;
    }

    // ---------------- Fonctions UI ----------------
    private static Font GetUiFont()
    {
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private static void PrepareUiResources()
    {
        uiResources = new DefaultControls.Resources();
        uiResources.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        uiResources.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        uiResources.inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");
        uiResources.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        uiResources.checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        uiResources.dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
        uiResources.mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd");
    }

    private static GameObject MakePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        go.GetComponent<Image>().color = color;
        return go;
    }

    private static Text MakeText(Transform parent, string name, string content, int fontSize, TextAnchor anchor, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.font = GetUiFont();
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = anchor;
        text.color = color;
        text.supportRichText = true;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static void SetRect(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPosition, Vector2 size)
    {
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    private static void StretchRect(GameObject go, float padding)
    {
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    private static Button MakeButton(Transform parent, string name, string label, Color color, float x)
    {
        GameObject go = DefaultControls.CreateButton(uiResources);
        go.name = name;
        go.transform.SetParent(parent, false);
        SetRect(go, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 30f), new Vector2(260f, 80f));
        go.GetComponent<Image>().color = color;
        Text text = go.GetComponentInChildren<Text>();
        text.text = label;
        text.font = GetUiFont();
        text.fontSize = 28;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
        return go.GetComponent<Button>();
    }

    private static Text MakeRowLabel(Transform parent, string name, float y)
    {
        Text text = MakeText(parent, name, "", 24, TextAnchor.MiddleLeft, Color.white);
        SetRect(text.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(500f, 36f));
        return text;
    }

    private static Slider MakeSlider(Transform parent, string name, float min, float max, float value, bool wholeNumbers, float y)
    {
        GameObject go = DefaultControls.CreateSlider(uiResources);
        go.name = name;
        go.transform.SetParent(parent, false);
        SetRect(go, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(500f, 28f));
        Slider slider = go.GetComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = wholeNumbers;
        slider.value = value;
        return slider;
    }
}
