using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class PruneCatalog
{
    public static void Run()
    {
        string[] paths = { "Assets/Scenes/ModernCity.unity", "Assets/Scenes/CivilianAirport.unity" };
        foreach (string path in paths) {
            EditorSceneManager.OpenScene(path);
            int removed = 0;
            foreach (Button button in Object.FindObjectsOfType<Button>())
                if (button.gameObject.name == "Country" || button.gameObject.name == "Training") {
                    Object.DestroyImmediate(button.gameObject);
                    removed++;
                }
            if (removed != 2) Debug.LogWarning("Expected two retired scene buttons in " + path + "; found " + removed);
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("PRUNED_SCENE_BUTTONS " + path + " " + removed);
        }
        List<EditorBuildSettingsScene> kept = new List<EditorBuildSettingsScene>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.path == "Assets/Scenes/SimulatorHub.unity" ||
                scene.path == "Assets/Scenes/ModernCity.unity" ||
                scene.path == "Assets/Scenes/CivilianAirport.unity" ||
                scene.path == "Assets/Scenes/ControllerLab.unity" ||
                scene.path == "Assets/Scenes/TouchTest.unity") kept.Add(scene);
        EditorBuildSettings.scenes = kept.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("PRUNED_CATALOG_BUILD_SETTINGS");
    }
}
