using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SimulatorProjectValidation
{
    private static readonly string[] RequiredScenes = {
        "Assets/Scenes/SimulatorHub.unity", "Assets/Scenes/ModernCity.unity",
        "Assets/Scenes/CivilianAirport.unity", "Assets/Scenes/Countryside.unity",
        "Assets/Scenes/TrainingCenter.unity"
    };
    private static readonly string[] Aircraft = {
        "D01_CameraDrone", "D02_FpvRacer", "D03_InspectionDrone", "D04_TrainingDrone",
        "A01_SurveyAircraft", "A02_ResearchAircraft", "A03_FlyingWing", "A04_VtolAircraft"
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
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) {
                Debug.LogError("Missing runtime aircraft: " + path); good = false;
            }
        }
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
