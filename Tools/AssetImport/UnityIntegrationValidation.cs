using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.UI;

public static class UnityIntegrationValidation
{
    public static void Validate()
    {
        SimulatorSettings.SetGraphics(1);
        Check("ModernCity", "D01_CameraDrone", 0, "CameraDrone", 1, "CityBuilding", 2);
        Check("CivilianAirport", "A01_SurveyAircraft", 4, "SurveyDrone", 1,
            "AircraftHangar", 3);
        Debug.Log("VALIDATION_MODEL_INTEGRATION passed");
    }

    private static void Check(string scene, string craftName, int aircraftIndex,
        string firstName, int firstCount, string secondName, int secondCount)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Resources/Aircraft/" + craftName + ".prefab");
        if (prefab == null) throw new Exception("Missing craft " + craftName);
        GameObject craft = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        LicensedVisualIntegration integration = new GameObject("validation host")
            .AddComponent<LicensedVisualIntegration>();
        integration.Build(scene, craft, aircraftIndex);
        if (Count(firstName + " licensed visual") != firstCount ||
            Count(secondName + " licensed visual") != secondCount)
            throw new Exception("Wrong visual count in " + scene);
        if (scene == "CivilianAirport" && Count("ControlTower licensed visual") != 1)
            throw new Exception("Missing control tower visual");
        GameObject detail = Find(firstName + " licensed visual");
        if (detail == null || !detail.activeInHierarchy)
            throw new Exception("Detail not active at Medium quality in " + scene);
        SimulatorSettings.SetGraphics(0);
        integration.ApplyQuality();
        if (detail.activeInHierarchy) throw new Exception("Detail remained active at Low quality");
        SimulatorSettings.SetGraphics(1);
        integration.ApplyQuality();
        if (!detail.activeInHierarchy) throw new Exception("Detail did not return at Medium quality");
        Debug.Log("VALIDATION_MODEL_INTEGRATION " + scene + " " + firstName + "/" + secondName);
    }

    private static int Count(string name)
    {
        int count = 0;
        foreach (Transform item in Resources.FindObjectsOfTypeAll<Transform>())
            if (item.gameObject.scene.IsValid() && item.name == name) count++;
        return count;
    }

    private static GameObject Find(string name)
    {
        foreach (Transform item in Resources.FindObjectsOfTypeAll<Transform>())
            if (item.gameObject.scene.IsValid() && item.name == name) return item.gameObject;
        return null;
    }
}
