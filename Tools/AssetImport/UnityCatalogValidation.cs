using System;
using UnityEngine;

public static class UnityCatalogValidation
{
    public static void Run()
    {
        if (!SimulatorProjectValidation.Validate()) throw new Exception("Project preflight failed");
        EnvironmentSceneGenerator.Validate();
        SimulatorUiGenerator.Validate();
        UnityIntegrationValidation.Validate();
        Debug.Log("VALIDATION_DOWNLOADED_CATALOG passed");
    }
}
