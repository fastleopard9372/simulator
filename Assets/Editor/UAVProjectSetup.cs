using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UAVSimulator.InputSystem;
using UAVSimulator.FlightPhysics;
using UAVSimulator.UI;
using UAVSimulator.Core;

public static class UAVProjectSetup
{
    private const string MenuPath = "Assets/Scenes/MainMenu.unity";
    private const string TestPath = "Assets/Scenes/PhaseOneTest.unity";
    private const string ControllerPath = "Assets/Scenes/ControllerLab.unity";
    private const string TouchPath = "Assets/Scenes/TouchTest.unity";

    [MenuItem("UAV Simulator/Setup Project")]
    public static void SetupProject()
    {
        PlayerSettings.productName = "Civilian UAV Simulator";
        PlayerSettings.companyName = "UAV Simulator";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.uavsimulator.training");
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetDevice = AndroidTargetDevice.ARMv7;
        QualitySettings.vSyncCount = 0;
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        string[] playable = { "Assets/Scenes/SimulatorHub.unity", "Assets/Scenes/ModernCity.unity",
            "Assets/Scenes/CivilianAirport.unity", ControllerPath };
        foreach (string path in playable) if (File.Exists(path)) scenes.Add(new EditorBuildSettingsScene(path, true));
        // Scenes that were added by hand stay in the list.
        foreach (EditorBuildSettingsScene added in EditorBuildSettings.scenes)
            if (System.Array.IndexOf(playable, added.path) < 0 && File.Exists(added.path)) scenes.Add(added);
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("Simulator settings updated. Open Assets/Scenes/SimulatorHub.unity.");
    }

    [MenuItem("UAV Simulator/Generate Demo Scenes")]
    public static void GenerateDemoScenes()
    {
        if (!File.Exists(MenuPath)) GenerateMainMenu();
        if (!File.Exists(TestPath)) GenerateTestScene();
    }

    [MenuItem("UAV Simulator/Generate Controller Lab")]
    public static void GenerateControllerLab()
    {
        if (File.Exists(ControllerPath)) {
            AddControllerSceneToBuild();
            Debug.Log("Controller Lab already exists; preserving it.");
            return;
        }
        ControllerSetupBuilder.Create();
        AddControllerSceneToBuild();
    }

    private static void AddControllerSceneToBuild()
    {
        EditorBuildSettingsScene[] oldScenes = EditorBuildSettings.scenes;
        bool listed = false;
        for (int i = 0; i < oldScenes.Length; i++) {
            if (oldScenes[i].path == ControllerPath) {
                oldScenes[i].enabled = true;
                listed = true;
            }
        }
        if (!listed) {
            EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[oldScenes.Length + 1];
            oldScenes.CopyTo(scenes, 0);
            scenes[oldScenes.Length] = new EditorBuildSettingsScene(ControllerPath, true);
            EditorBuildSettings.scenes = scenes;
        } else EditorBuildSettings.scenes = oldScenes;
    }

    private static void AddButton(Transform parent, string label, Vector2 position, UnityAction action)
    {
        Button button = CreateButton(parent, label, position);
        button.GetComponent<RectTransform>().sizeDelta = new Vector2(155f, 44f);
        button.GetComponentInChildren<Text>().rectTransform.sizeDelta = new Vector2(155f, 44f);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    [MenuItem("UAV Simulator/Generate Touch Test")]
    public static void GenerateTouchTest()
    {
        if (File.Exists(TouchPath)) {
            AddSceneToBuild(TouchPath);
            Debug.Log("Touch Test already exists; preserving it.");
            return;
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Camera camera = CreateCamera(new Vector3(0f, 5f, -12f));
        camera.transform.LookAt(new Vector3(0f, 2f, 0f));
        GameObject sun = new GameObject("Sun");
        sun.AddComponent<Light>().type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.transform.localScale = new Vector3(5f, 1f, 5f);
        GameObject craft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        craft.name = "Touch input test craft";
        craft.transform.position = new Vector3(0f, 2f, 0f);
        craft.transform.localScale = new Vector3(1.2f, 0.25f, 1.5f);
        craft.AddComponent<Rigidbody>().drag = 0.5f;
        GameObject logic = new GameObject("Touch Test Logic");
        ControllerInputManager manager = logic.AddComponent<ControllerInputManager>();
        logic.AddComponent<RuntimeConfiguration>();
        craft.AddComponent<PhaseOneTestAircraft>().inputManager = manager;
        TouchControlPanel panel = logic.AddComponent<TouchControlPanel>();
        panel.inputManager = manager;
        Canvas canvas = CreateCanvas();
        CreateText(canvas.transform, "Touch control test", 30, new Vector2(0f, 305f));
        panel.status = CreateText(canvas.transform, "Touch Mode", 22, new Vector2(0f, 245f));
        panel.left = CreateStick(canvas.transform, "Left stick", new Vector2(-350f, -160f));
        panel.right = CreateStick(canvas.transform, "Right stick", new Vector2(350f, -160f));
        AddButton(canvas.transform, "Mode 1 / 2", new Vector2(-180f, -295f), panel.ToggleMode);
        AddButton(canvas.transform, "Arm / Disarm", new Vector2(0f, -295f), panel.ToggleArm);
        AddButton(canvas.transform, "Touch / Keyboard", new Vector2(180f, -295f), panel.ToggleInput);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), TouchPath);
        AddSceneToBuild(TouchPath);
    }

    private static VirtualStick CreateStick(Transform parent, string label, Vector2 position)
    {
        GameObject obj = new GameObject(label);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(260f, 260f);
        rect.anchoredPosition = position;
        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.1f, 0.4f, 0.6f, 0.6f);
        Text text = CreateText(obj.transform, label, 20, Vector2.zero);
        text.rectTransform.sizeDelta = new Vector2(250f, 50f);
        text.raycastTarget = false;
        return obj.AddComponent<VirtualStick>();
    }

    private static void AddSceneToBuild(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        for (int i = 0; i < scenes.Count; i++) {
            if (scenes[i].path == path) {
                scenes[i].enabled = true;
                EditorBuildSettings.scenes = scenes.ToArray();
                return;
            }
        }
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    [MenuItem("UAV Simulator/Validate Foundation")]
    public static void ValidateProject()
    {
        bool scenesExist = File.Exists(MenuPath) && File.Exists(TestPath);
        bool settingsMatch = PlayerSettings.Android.minSdkVersion == AndroidSdkVersions.AndroidApiLevel24 &&
            PlayerSettings.Android.targetDevice == AndroidTargetDevice.ARMv7 &&
            PlayerSettings.defaultInterfaceOrientation == UIOrientation.LandscapeLeft &&
            PlayerSettings.defaultScreenWidth == 1280 && PlayerSettings.defaultScreenHeight == 720;
        bool scenesInBuild = EditorBuildSettings.scenes.Length >= 2 &&
            EditorBuildSettings.scenes[0].path == MenuPath && EditorBuildSettings.scenes[0].enabled &&
            EditorBuildSettings.scenes[1].path == TestPath && EditorBuildSettings.scenes[1].enabled;
        if (scenesExist && settingsMatch && scenesInBuild)
            Debug.Log("Phase 1 configuration check passed. Play Mode and Android behavior still require testing.");
        else
            Debug.LogError("Phase 1 configuration check failed: scenes=" + scenesExist +
                ", settings=" + settingsMatch + ", build scenes=" + scenesInBuild);
    }

    private static void GenerateMainMenu()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Camera camera = CreateCamera(new Vector3(0f, 3f, -8f));
        camera.backgroundColor = new Color(0.04f, 0.09f, 0.16f);
        GameObject logic = new GameObject("Menu Logic");
        PhaseOneMenu menu = logic.AddComponent<PhaseOneMenu>();
        logic.AddComponent<RuntimeConfiguration>();
        Canvas canvas = CreateCanvas();
        CreateText(canvas.transform, "Civilian UAV Flight Simulator", 38, new Vector2(0f, 120f));
        CreateText(canvas.transform, "Phase 1  |  Keyboard test", 22, new Vector2(0f, 52f));
        Button button = CreateButton(canvas.transform, "Start flight test", new Vector2(0f, -65f));
        UnityAction action = menu.StartTest;
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), MenuPath);
    }

    private static void GenerateTestScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Camera camera = CreateCamera(new Vector3(0f, 6f, -14f));
        camera.transform.LookAt(new Vector3(0f, 2f, 0f));
        GameObject lightObject = new GameObject("Sun");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObject.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Test ground";
        ground.transform.localScale = new Vector3(5f, 1f, 5f);
        GameObject aircraft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        aircraft.name = "Phase 1 physics test craft";
        aircraft.transform.position = new Vector3(0f, 2f, 0f);
        aircraft.transform.localScale = new Vector3(1.2f, 0.25f, 1.5f);
        Rigidbody body = aircraft.AddComponent<Rigidbody>();
        body.mass = 1f;
        body.drag = 0.5f;
        body.angularDrag = 2f;
        GameObject input = new GameObject("Keyboard input");
        ControllerInputManager manager = input.AddComponent<ControllerInputManager>();
        aircraft.AddComponent<PhaseOneTestAircraft>().inputManager = manager;
        Canvas canvas = CreateCanvas();
        CreateText(canvas.transform, "WASD move  |  Q/E yaw  |  Up/Down throttle  |  R reset", 20, new Vector2(0f, 310f));
        GameObject logic = new GameObject("Menu Logic");
        PhaseOneMenu menu = logic.AddComponent<PhaseOneMenu>();
        logic.AddComponent<RuntimeConfiguration>();
        Button button = CreateButton(canvas.transform, "Main menu", new Vector2(-490f, 290f));
        UnityAction action = menu.MainMenu;
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), TestPath);
    }

    private static Camera CreateCamera(Vector3 position)
    {
        GameObject obj = new GameObject("Main Camera");
        obj.tag = "MainCamera";
        obj.transform.position = position;
        Camera camera = obj.AddComponent<Camera>();
        obj.AddComponent<AudioListener>();
        return camera;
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

    private static Text CreateText(Transform parent, string content, int size, Vector2 position)
    {
        GameObject obj = new GameObject(content);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(1100f, 55f);
        rect.anchoredPosition = position;
        Text text = obj.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.text = content;
        return text;
    }

    private static Button CreateButton(Transform parent, string label, Vector2 position)
    {
        GameObject obj = new GameObject(label);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(240f, 56f);
        rect.anchoredPosition = position;
        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.08f, 0.45f, 0.65f);
        Button button = obj.AddComponent<Button>();
        Text text = CreateText(obj.transform, label, 20, Vector2.zero);
        text.rectTransform.sizeDelta = rect.sizeDelta;
        return button;
    }
}
