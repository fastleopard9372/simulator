using UnityEditor;
using UnityEngine;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.WorldSystem;

// Gives the models of the world normal daylight in the editor, so prefabs and scenes can be edited without pressing Play.
[InitializeOnLoad]
public static class WorldPreviewLight
{
    static WorldPreviewLight()
    {
        EditorApplication.delayCall += Apply;
        EditorApplication.playmodeStateChanged += Apply;
    }

    [MenuItem("UAV Simulator/World/Daylight In Editor")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        WeatherLooks looks = AssetDatabase.LoadAssetAtPath<WeatherLooks>(WorldFiles.Root + "Weather.asset");
        WorldData world = AssetDatabase.LoadAssetAtPath<WorldData>(WorldFiles.Root + "World.asset");
        if (looks == null || looks.day.Length == 0) return;
        SkyLighting.ShowInShaders(looks.day[0], Color.white);
        Shader.SetGlobalVector("_UavCloudOffset", Vector4.zero);
        Shader.SetGlobalVector("_UavWindMove", Vector4.zero);
        SkyLighting.SetWeather(0f, 0f, 0f, 0f);
        if (world != null) Shader.SetGlobalTexture("_UavDetail", world.detail);
        Shader.SetGlobalVector("_UavWorldOrigin", Vector4.zero);
        Shader.SetGlobalFloat("_UavTreeNear", 0f);         // real trees everywhere
        Shader.SetGlobalFloat("_UavTreeRange", 0f);
        SceneView.RepaintAll();
    }
}
