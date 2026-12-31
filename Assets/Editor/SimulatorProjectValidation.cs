using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UAVSimulator.Core;
using UAVSimulator.InputSystem;

public static class SimulatorProjectValidation
{
    private static readonly string[] RequiredScenes = {
        "Assets/Scenes/SimulatorHub.unity", "Assets/Scenes/ModernCity.unity",
        "Assets/Scenes/CivilianAirport.unity"
    };
    private static readonly string[] Aircraft = {
        "D01_CameraDrone", "A01_SurveyAircraft", "A04_VtolAircraft"
    };
    private static readonly string[] RequiredAssets = {
        "Assets/Resources/UI/FlightHud.prefab", "Assets/Resources/UI/CameraSigns.prefab", "Assets/Textures/UI/GameUi.png",
        "Assets/Fonts/Rajdhani-SemiBold.ttf", "Assets/StreamingAssets/simulator.env",
        "Assets/Resources/Effects/FlightEffects.prefab", "Assets/Resources/Effects/Rain.mat", "Assets/Resources/Effects/Snow.mat",
        "Assets/Resources/Effects/LensDrops.mat", "Assets/Resources/Effects/AircraftShadow.mat",
        "Assets/Resources/Effects/OnboardPicture.mat", "Assets/Resources/Effects/FpvPicture.mat",
        "Assets/Resources/Sky/SkyClear.jpg", "Assets/Resources/Sky/SkyCloudy.jpg", "Assets/Resources/Sky/SkyWindy.jpg", "Assets/Resources/Sky/SkyRain.jpg",
        "Assets/Resources/Sky/SkyWet.jpg", "Assets/Resources/Sky/SkySnow.jpg", "Assets/Resources/Sky/SkySunset.jpg", "Assets/Resources/Sky/SkyNight.jpg",
        "Assets/Resources/Audio/Rain.wav", "Assets/Resources/Audio/Rotors.wav", "Assets/Resources/Audio/Engine.wav",
        "Assets/Resources/Audio/Wind.wav", "Assets/Resources/Audio/Impact.wav", "Assets/Resources/Audio/Click.wav",
        "Assets/Resources/Audio/Warning.wav", "Assets/Resources/Audio/Ready.wav"
    };

    [MenuItem("UAV Simulator/Validate Project")]
    public static void ValidateMenu() { Validate(); }

    public static bool Validate()
    {
        bool good = true;
        EditorBuildSettingsScene[] buildScenes = EditorBuildSettings.scenes;
        if (buildScenes.Length == 0 || buildScenes[0].path != RequiredScenes[0] || !buildScenes[0].enabled) {
            Debug.LogError("SimulatorHub must be the first enabled build scene."); good = false;
        }
        for (int i = 0; i < RequiredScenes.Length; i++) {
            if (!File.Exists(RequiredScenes[i])) { Debug.LogError("Missing scene: " + RequiredScenes[i]); good = false; }
            bool enabled = false;
            foreach (EditorBuildSettingsScene scene in buildScenes)
                if (scene.path == RequiredScenes[i] && scene.enabled) enabled = true;
            if (!enabled) { Debug.LogError("Scene is not enabled in Build Settings: " + RequiredScenes[i]); good = false; }
        }
        for (int i = 0; i < Aircraft.Length; i++) {
            string path = "Assets/Resources/Aircraft/" + Aircraft[i] + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogError("Missing runtime aircraft: " + path); good = false; continue; }
            foreach (string child in new string[] { "Model", "FPV view", "Belly view" })
                if (prefab.transform.Find(child) == null) { Debug.LogError(path + " has no child named " + child); good = false; }
            foreach (Renderer part in prefab.GetComponentsInChildren<Renderer>(true))
                foreach (Material material in part.sharedMaterials)
                    if (material == null) { Debug.LogError(path + ": " + part.name + " has an empty material slot"); good = false; }
        }
        foreach (string path in RequiredAssets)
            if (!File.Exists(path)) { Debug.LogError("Missing asset: " + path); good = false; }
        good &= EnvironmentSceneGenerator.Check();
        if (!File.Exists("Assets/Plugins/Android/uav-spp.jar")) { Debug.LogError("Missing SPP JAR."); good = false; }
        if (!File.Exists("Assets/Plugins/Android/AndroidManifest.xml")) { Debug.LogError("Missing Android manifest."); good = false; }
        if (PlayerSettings.Android.minSdkVersion != AndroidSdkVersions.AndroidApiLevel24) {
            Debug.LogError("Minimum Android API must be 24."); good = false;
        }
        if (PlayerSettings.Android.targetDevice != AndroidTargetDevice.ARMv7) {
            Debug.LogError("Android target must be ARMv7."); good = false;
        }
        if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.LandscapeLeft) {
            Debug.LogError("Default orientation must be landscape left."); good = false;
        }
        SimulatorConfig.Load();
        if (SimulatorConfig.Choice("CONTROLLER", ControllerType.Rc) != ControllerType.Rc)
            Debug.LogWarning("simulator.env: CONTROLLER is " + SimulatorConfig.Text("CONTROLLER") + ", which is only for testing. Write CONTROLLER=RC for the finished product.");
        if (good) Debug.Log("Source assets and build configuration checks passed. Compile, Play Mode and device tests are separate.");
        return good;
    }

    [MenuItem("UAV Simulator/Build Android APK")]
    public static void BuildAndroid()
    {
        if (!Validate()) { Debug.LogError("Build stopped: project validation failed."); return; }
        List<string> scenes = new List<string>();
        foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
            if (entry.enabled) scenes.Add(entry.path);
        string directory = "Builds/Android";
        Directory.CreateDirectory(directory);
        string output = directory + "/UAVSimulator.apk";
        if (File.Exists(output)) output = directory + "/UAVSimulator_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + ".apk";
        string error = BuildPipeline.BuildPlayer(scenes.ToArray(), output, BuildTarget.Android, BuildOptions.None);
        if (string.IsNullOrEmpty(error) && File.Exists(output)) Debug.Log("Android APK built: " + output);
        else Debug.LogError("Android build failed: " + error);
    }
}
