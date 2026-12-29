using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.UI;

public static class SimulatorUiGenerator
{
    private const string HubPath = "Assets/Scenes/SimulatorHub.unity";
    private static readonly string[] Prefabs = { "D01_CameraDrone", "D02_FpvRacer", "D03_InspectionDrone", "D04_TrainingDrone", "A01_SurveyAircraft", "A02_ResearchAircraft", "A03_FlyingWing", "A04_VtolAircraft" };

    [MenuItem("UAV Simulator/Generate UI")]
    public static void Generate()
    {
        Folder("Assets", "Scenes"); Folder("Assets", "Resources"); Folder("Assets/Resources", "Aircraft");
        for (int i = 0; i < Prefabs.Length; i++) {
            string source = "Assets/Prefabs/" + Prefabs[i] + ".prefab";
            string target = "Assets/Resources/Aircraft/" + Prefabs[i] + ".prefab";
            if (File.Exists(source) && !File.Exists(target)) AssetDatabase.CopyAsset(source, target);
            if (!File.Exists(source)) Debug.LogWarning("Generate aircraft assets before launching: " + source);
        }
        if (!File.Exists(HubPath)) CreateHub();
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        scenes.Add(new EditorBuildSettingsScene(HubPath, true));
        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            if (existing.path != HubPath) scenes.Add(existing);
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
    }

    [MenuItem("UAV Simulator/Validate UI")]
    public static void Validate()
    {
        bool good = File.Exists(HubPath);
        for (int i = 0; i < Prefabs.Length; i++)
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Aircraft/" + Prefabs[i] + ".prefab") == null) {
                Debug.LogError("Missing runtime aircraft " + Prefabs[i]); good = false;
            }
        if (good) Debug.Log("Simulator hub and eight runtime aircraft are present. Verify UI and flight in Play Mode.");
        else Debug.LogError("Phase 6 assets incomplete. Generate aircraft models, environments, then UI.");
    }

    private static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
    private static void CreateHub()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.015f, 0.055f, 0.1f);
        cameraObject.AddComponent<AudioListener>();
        GameObject logic = new GameObject("Simulator hub controller");
        SimulatorHub hub = logic.AddComponent<SimulatorHub>();
        Canvas canvas = SimulatorUiFactory.Canvas("Simulator hub UI");
        canvas.gameObject.AddComponent<SimulatorSplash>();
        SimulatorUiFactory.Label(canvas.transform, "CIVILIAN UAV SIMULATOR", new Vector2(0f, 305f), new Vector2(900f, 72f), 35);
        SimulatorUiFactory.Label(canvas.transform, "Virtual flight training", new Vector2(0f, 255f), new Vector2(700f, 40f), 21);
        hub.selection = SimulatorUiFactory.Label(canvas.transform, "Selection", new Vector2(0f, 105f), new Vector2(900f, 190f), 24);
        Add(canvas.transform, "Aircraft", new Vector2(-450f, -80f), hub.NextAircraft);
        Add(canvas.transform, "Environment", new Vector2(-225f, -80f), hub.NextEnvironment);
        Add(canvas.transform, "Exercise", new Vector2(0f, -80f), hub.NextExercise);
        Add(canvas.transform, "Graphics", new Vector2(225f, -80f), hub.NextGraphics);
        Add(canvas.transform, "Shake", new Vector2(450f, -80f), hub.ToggleShake);
        Add(canvas.transform, "Volume -", new Vector2(-450f, -145f), hub.LessVolume);
        Add(canvas.transform, "Volume +", new Vector2(-225f, -145f), hub.MoreVolume);
        Add(canvas.transform, "FOV -", new Vector2(0f, -145f), hub.LessFov);
        Add(canvas.transform, "FOV +", new Vector2(225f, -145f), hub.MoreFov);
        Add(canvas.transform, "Follow +", new Vector2(450f, -145f), hub.MoreFollow);
        Add(canvas.transform, "Follow -", new Vector2(-225f, -210f), hub.LessFollow);
        Add(canvas.transform, "Controller Lab", new Vector2(-450f, -260f), hub.ControllerLab);
        Add(canvas.transform, "Touch Test", new Vector2(-225f, -260f), hub.TouchTest);
        Add(canvas.transform, "START FLIGHT", new Vector2(115f, -260f), hub.Launch);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), HubPath);
    }
    private static void Add(Transform parent, string caption, Vector2 position, UnityAction action)
    {
        Button button = SimulatorUiFactory.Button(parent, caption, position, new Vector2(200f, 52f), null);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }
}
