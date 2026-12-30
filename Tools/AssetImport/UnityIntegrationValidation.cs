using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UAVSimulator.EnvironmentSystem;

// Batch check for an isolated copy of the project: copy this file to Assets/Editor and run
// Unity -batchmode -quit -executeMethod UnityIntegrationValidation.Validate
public static class UnityIntegrationValidation
{
    public static void Validate()
    {
        if (!SimulatorProjectValidation.Validate()) throw new Exception("Project validation failed");
        Check("ModernCity", 2);
        Check("CivilianAirport", 4);
        Debug.Log("VALIDATION_MODEL_INTEGRATION passed");
    }

    // Every flight scene needs one launch pad, and its landmarks must switch with the graphics setting.
    private static void Check(string scene, int landmarks)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
        if (UnityEngine.Object.FindObjectsOfType<LaunchPad>().Length != 1) throw new Exception("Expected one launch pad in " + scene);
        LandmarkDetail[] found = UnityEngine.Object.FindObjectsOfType<LandmarkDetail>();
        if (found.Length != landmarks) throw new Exception("Expected " + landmarks + " landmarks in " + scene + ", found " + found.Length);
        foreach (LandmarkDetail landmark in found) {
            landmark.Show(false);
            if (landmark.detailedModel.activeSelf || !landmark.simpleShapes[0].enabled) throw new Exception("Low graphics shows the wrong model in " + scene);
            landmark.Show(true);
            if (!landmark.detailedModel.activeSelf || landmark.simpleShapes[0].enabled) throw new Exception("Medium graphics shows the wrong model in " + scene);
        }
        Debug.Log("VALIDATION_MODEL_INTEGRATION " + scene + " launch pad and " + found.Length + " landmarks");
    }
}
