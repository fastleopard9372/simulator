using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Creates what is missing: aircraft models in the flight prefabs, dust and smoke, the flight screen,
// the menu scene and the controller setup scene.
// Files that already exist are kept, so everything can be edited by hand afterwards.
public static class SimulatorUiGenerator
{
    [MenuItem("UAV Simulator/Generate UI")]
    public static void Generate()
    {
        if (!UnityEditorInternal.InternalEditorUtility.inBatchMode &&
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AircraftModelSetup.Apply();
        EffectsBuilder.CreateIfMissing();
        FlightHudBuilder.CreateIfMissing();
        CameraSignsBuilder.CreateIfMissing();
        MenuSceneBuilder.CreateIfMissing();
        ControllerSetupBuilder.CreateIfMissing();
        // The menu has to be the first scene of the app.
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        scenes.Add(new EditorBuildSettingsScene(MenuSceneBuilder.ScenePath, true));
        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            if (existing.path != MenuSceneBuilder.ScenePath) scenes.Add(existing);
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
