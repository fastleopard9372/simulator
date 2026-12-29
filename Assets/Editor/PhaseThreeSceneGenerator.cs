using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.Aircraft;
using UAVSimulator.CameraSystem;
using UAVSimulator.Core;
using UAVSimulator.FlightPhysics;
using UAVSimulator.InputSystem;
using UAVSimulator.UI;
using UAVSimulator.AnimationSystem;

public static class PhaseThreeSceneGenerator
{
    private const string QuadScene = "Assets/Scenes/MultirotorPrototype.unity";
    private const string WingScene = "Assets/Scenes/FixedWingPrototype.unity";
    private const string QuadProfile = "Assets/Resources/Profiles/TrainingQuad.asset";
    private const string WingProfile = "Assets/Resources/Profiles/TrainingWing.asset";

    [MenuItem("UAV Simulator/Generate Flight Prototypes")]
    public static void Generate()
    {
        EnsureFolders();
        FlightProfile quad = GetProfile(QuadProfile, true);
        FlightProfile wing = GetProfile(WingProfile, false);
        if (!File.Exists(QuadScene)) GenerateScene(QuadScene, quad, true);
        else Debug.Log("Preserved existing multirotor prototype scene.");
        if (!File.Exists(WingScene)) GenerateScene(WingScene, wing, false);
        else Debug.Log("Preserved existing fixed-wing prototype scene.");
        AddBuildScene(QuadScene);
        AddBuildScene(WingScene);
        AssetDatabase.SaveAssets();
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Profiles")) AssetDatabase.CreateFolder("Assets/Resources", "Profiles");
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
    }

    private static FlightProfile GetProfile(string path, bool quad)
    {
        FlightProfile existing = AssetDatabase.LoadAssetAtPath<FlightProfile>(path);
        if (existing != null) return existing;
        FlightProfile profile = ScriptableObject.CreateInstance<FlightProfile>();
        profile.aircraftName = quad ? "Training multirotor" : "Survey fixed wing";
        profile.mass = quad ? 1.5f : 2f;
        profile.maxThrust = quad ? 30f : 22f;
        profile.motorResponse = quad ? 2.5f : 1.2f;
        profile.pitchTorque = quad ? 3f : 2.5f;
        profile.rollTorque = quad ? 3f : 3f;
        profile.yawTorque = quad ? 2f : 1.2f;
        profile.stabilityTorque = quad ? 4f : 1.5f;
        profile.dragCoefficient = quad ? 0.4f : 0.025f;
        profile.liftCoefficient = quad ? 0f : 0.1f;
        profile.stallSpeed = quad ? 0f : 8f;
        profile.maxLift = quad ? 0f : 35f;
        profile.crashSpeed = quad ? 7f : 10f;
        AssetDatabase.CreateAsset(profile, path);
        return profile;
    }

    private static void GenerateScene(string path, FlightProfile profile, bool quad)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject sun = new GameObject("Sun");
        sun.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        sun.AddComponent<Light>().type = LightType.Directional;
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Collider ground";
        ground.transform.localScale = new Vector3(20f, 1f, 20f);
        ground.GetComponent<Renderer>().sharedMaterial = GetMaterial("PrototypeGround", new Color(0.25f, 0.42f, 0.25f));
        if (!quad) {
            GameObject runway = GameObject.CreatePrimitive(PrimitiveType.Cube);
            runway.name = "Runway";
            runway.transform.position = new Vector3(0f, 0.03f, 0f);
            runway.transform.localScale = new Vector3(7f, 0.05f, 140f);
            runway.GetComponent<Renderer>().sharedMaterial = GetMaterial("PrototypeRunway", new Color(0.24f, 0.25f, 0.27f));
        }
        GameObject inputObject = new GameObject("Controller input");
        ControllerInputManager input = inputObject.AddComponent<ControllerInputManager>();
        inputObject.AddComponent<RuntimeConfiguration>();
        GameObject craft = new GameObject(quad ? "Multirotor prototype" : "Fixed-wing prototype");
        craft.transform.position = quad ? new Vector3(0f, 2f, 0f) : new Vector3(0f, 0.8f, -30f);
        Rigidbody body = craft.AddComponent<Rigidbody>();
        body.drag = quad ? 0.2f : 0f;
        body.angularDrag = quad ? 0.6f : 0.3f;
        BoxCollider collider = craft.AddComponent<BoxCollider>();
        collider.size = quad ? new Vector3(1.8f, 0.35f, 1.8f) : new Vector3(2f, 0.55f, 2.5f);
        SimulationAircraft flight = quad ? (SimulationAircraft)craft.AddComponent<MultirotorSimulation>() :
            (SimulationAircraft)craft.AddComponent<FixedWingSimulation>();
        flight.inputManager = input;
        flight.profile = profile;
        if (quad) CreateQuadVisual(craft.transform, flight);
        else CreateWingVisual(craft.transform, flight);
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = craft.transform.position + new Vector3(0f, 4f, -9f);
        cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        PrototypeCameraRig cameraRig = cameraObject.AddComponent<PrototypeCameraRig>();
        cameraRig.target = craft.transform;
        cameraRig.inputManager = input;
        Canvas canvas = CreateCanvas();
        GameObject ui = new GameObject("Flight controls");
        PrototypeFlightPanel panel = ui.AddComponent<PrototypeFlightPanel>();
        panel.inputManager = input;
        panel.aircraft = flight;
        panel.cameraRig = cameraRig;
        panel.status = Text(canvas.transform, "Flight status", new Vector2(0f, 320f), 18, 1200f);
        panel.deviceText = Text(canvas.transform, "Selected device", new Vector2(0f, 265f), 17, 1000f);
        Button(canvas.transform, "Refresh", new Vector2(-520f, -310f), panel.RefreshDevices);
        Button(canvas.transform, "Next device", new Vector2(-350f, -310f), panel.NextDevice);
        Button(canvas.transform, "Connect", new Vector2(-180f, -310f), panel.Connect);
        Button(canvas.transform, "Keyboard", new Vector2(-10f, -310f), panel.UseKeyboard);
        Button(canvas.transform, "Resume", new Vector2(160f, -310f), panel.Resume);
        Button(canvas.transform, "Reset", new Vector2(330f, -310f), panel.ResetAircraft);
        Button(canvas.transform, "Camera", new Vector2(500f, -310f), panel.NextCamera);
        Text(canvas.transform, "WASD pitch/roll | Q/E yaw | Up/Down throttle | 1/2/3 mode | C camera | R reset", new Vector2(0f, -255f), 16, 1200f);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
    }

    private static void CreateQuadVisual(Transform root, SimulationAircraft flight)
    {
        Material body = GetMaterial("PrototypeBlue", new Color(0.12f, 0.42f, 0.72f));
        Material dark = GetMaterial("PrototypeDark", new Color(0.06f, 0.07f, 0.09f));
        Part(root, PrimitiveType.Cube, "Body", Vector3.zero, new Vector3(0.9f, 0.25f, 1.1f), body);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2) {
                Part(root, PrimitiveType.Cube, "Arm", new Vector3(x * 0.58f, 0f, z * 0.58f),
                    new Vector3(0.12f, 0.1f, 1.4f), dark).transform.localRotation = Quaternion.Euler(0f, x * z * 45f, 0f);
                Part(root, PrimitiveType.Cylinder, "Motor", new Vector3(x, 0.12f, z),
                    new Vector3(0.25f, 0.16f, 0.25f), dark);
                GameObject propeller = Part(root, PrimitiveType.Cube, "Propeller", new Vector3(x, 0.22f, z),
                    new Vector3(0.75f, 0.015f, 0.08f), body);
                PrototypePropeller spinner = propeller.AddComponent<PrototypePropeller>();
                spinner.aircraft = flight;
                spinner.direction = x * z;
            }
    }

    private static void CreateWingVisual(Transform root, SimulationAircraft flight)
    {
        Material white = GetMaterial("PrototypeWhite", new Color(0.78f, 0.82f, 0.85f));
        Material blue = GetMaterial("PrototypeBlue", new Color(0.12f, 0.42f, 0.72f));
        Part(root, PrimitiveType.Cube, "Fuselage", Vector3.zero, new Vector3(0.6f, 0.5f, 3.2f), white);
        Part(root, PrimitiveType.Cube, "Main wing", new Vector3(0f, 0.1f, 0.2f), new Vector3(5f, 0.12f, 0.9f), blue);
        Part(root, PrimitiveType.Cube, "Horizontal tail", new Vector3(0f, 0.15f, -1.25f), new Vector3(2f, 0.1f, 0.45f), white);
        Part(root, PrimitiveType.Cube, "Vertical tail", new Vector3(0f, 0.5f, -1.25f), new Vector3(0.12f, 0.8f, 0.5f), blue);
        GameObject propeller = Part(root, PrimitiveType.Cube, "Propeller", new Vector3(0f, 0f, 1.7f),
            new Vector3(0.12f, 1.2f, 0.08f), DarkMaterial());
        PrototypePropeller spinner = propeller.AddComponent<PrototypePropeller>();
        spinner.aircraft = flight;
        spinner.localAxis = Vector3.forward;
    }

    private static Material DarkMaterial() { return GetMaterial("PrototypeDark", new Color(0.06f, 0.07f, 0.09f)); }

    private static GameObject Part(Transform parent, PrimitiveType shape, string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        Object.DestroyImmediate(part.GetComponent<Collider>());
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }

    private static Material GetMaterial(string name, Color color)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        Material material = new Material(Shader.Find("Diffuse"));
        material.color = color;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Canvas CreateCanvas()
    {
        GameObject obj = new GameObject("Canvas");
        Canvas canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = obj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        obj.AddComponent<GraphicRaycaster>();
        GameObject events = new GameObject("EventSystem");
        events.AddComponent<UnityEngine.EventSystems.EventSystem>();
        events.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        return canvas;
    }

    private static Text Text(Transform parent, string value, Vector2 position, int size, float width)
    {
        GameObject obj = new GameObject(value);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, 48f);
        rect.anchoredPosition = position;
        Text text = obj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = value;
        return text;
    }

    private static void Button(Transform parent, string label, Vector2 position, UnityAction action)
    {
        GameObject obj = new GameObject(label);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(155f, 48f);
        rect.anchoredPosition = position;
        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.08f, 0.42f, 0.62f);
        UnityEngine.UI.Button button = obj.AddComponent<UnityEngine.UI.Button>();
        Text labelText = Text(obj.transform, label, Vector2.zero, 17, 150f);
        labelText.raycastTarget = false;
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static void AddBuildScene(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene scene in scenes) if (scene.path == path) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}

