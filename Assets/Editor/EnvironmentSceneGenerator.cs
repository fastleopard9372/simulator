using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.WorldSystem;

// Creates the first version of the two flight scenes. Both show the same world (Assets/World), each at its own place.
// An existing scene is never changed: edit it by hand, or delete it to get this version again.
public static class EnvironmentSceneGenerator
{
    private static readonly string[] Names = { "ModernCity", "CivilianAirport" };
    // Place of the scene in the world, in metres east and north of the drone port.
    private static readonly Vector2[] Origins = { Vector2.zero, new Vector2(3200f, -2800f) };
    private static readonly Vector3[] Pads = { new Vector3(-24f, 0f, 24f), new Vector3(-40f, 0f, 0f) };

    [MenuItem("UAV Simulator/Generate Environments")]
    public static void Generate()
    {
        WorldCreator.CreateMissing();
        for (int i = 0; i < Names.Length; i++) {
            string path = "Assets/Scenes/" + Names[i] + ".unity";
            if (File.Exists(path)) Debug.Log("Preserved existing scene: " + path); else Create(i);
            AddToBuild(path);
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem("UAV Simulator/Validate Environments")]
    public static void Validate() { if (Check()) Debug.Log("The world and both flight scenes are complete."); }

    // Used by Validate Project too.
    public static bool Check()
    {
        bool good = true;
        WorldData world = AssetDatabase.LoadAssetAtPath<WorldData>(WorldFiles.Root + "World.asset");
        WeatherLooks looks = AssetDatabase.LoadAssetAtPath<WeatherLooks>(WorldFiles.Root + "Weather.asset");
        if (world == null || looks == null) { Debug.LogError("Missing " + WorldFiles.Root + (world == null ? "World.asset" : "Weather.asset") + ". Use UAV Simulator > World > Create Missing Files."); return false; }
        if (looks.day.Length < 6) { Debug.LogError("Weather.asset needs six looks for the daytime."); good = false; }
        SerializedObject file = new SerializedObject(world);
        foreach (string slot in new string[] { "map", "land", "roads", "detail", "edge", "edgeCorner", "bridge", "landmarks", "walls", "ground", "airfield", "water", "far",
            "foliage", "landNear", "landFar", "road", "shadow", "leafShadow", "glow", "map2D" })
            if (file.FindProperty(slot).objectReferenceValue == null) { Debug.LogError("World.asset: " + slot + " is empty."); good = false; }
        foreach (WorldZone zone in world.zones)
            foreach (WorldBlock block in zone.blocks) if (block == null || block.near == null || block.far == null) { Debug.LogError("World.asset: zone " + zone.name + " has a block that is missing or not baked."); good = false; }
        foreach (WorldSite site in world.sites) if (site.block == null || site.block.near == null) { Debug.LogError("World.asset: a site has no block."); good = false; }
        return good;
    }

    public static void Create(int index)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EnvironmentWeather weather = Surroundings(Origins[index]);
        Pad("Launch pad", Pads[index], false);
        Pad("Runway start", Vector3.zero, true);
        Camera view = View();
        view.transform.position = new Vector3(30f, 22f, -40f);
        view.transform.rotation = Quaternion.Euler(14f, -8f, 0f);
        view.gameObject.AddComponent<EnvironmentPreviewCamera>();
        PreviewPanel(weather, Names[index]);
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/" + Names[index] + ".unity");
        Debug.Log("Created Assets/Scenes/" + Names[index] + ".unity");
    }

    // World, weather and sun. Also used for the picture behind the main menu.
    internal static EnvironmentWeather Surroundings(Vector2 origin)
    {
        Light sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        EnvironmentWeather weather = new GameObject("Weather and graphics").AddComponent<EnvironmentWeather>();
        weather.sun = sun;
        weather.looks = AssetDatabase.LoadAssetAtPath<WeatherLooks>(WorldFiles.Root + "Weather.asset");
        WorldStreamer world = new GameObject("World").AddComponent<WorldStreamer>();
        world.data = AssetDatabase.LoadAssetAtPath<WorldData>(WorldFiles.Root + "World.asset");
        world.origin = origin;
        world.weather = weather;
        RenderSettings.skybox = WorldFiles.Material("Sky");
        return weather;
    }

    internal static Camera View()
    {
        GameObject holder = new GameObject("Main Camera");
        holder.tag = "MainCamera";
        Camera view = holder.AddComponent<Camera>();
        view.nearClipPlane = 0.3f;
        view.farClipPlane = 16000f;                 // the mountains at the edge of the world
        view.clearFlags = CameraClearFlags.Skybox;
        view.allowHDR = false;
        holder.AddComponent<AudioListener>();
        return view;
    }

    private static void Pad(string name, Vector3 place, bool runway)
    {
        LaunchPad pad = new GameObject(name).AddComponent<LaunchPad>();
        pad.transform.position = place;
        pad.runway = runway;
    }

    private static void AddToBuild(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene scene in scenes) if (scene.path == path) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ---- small panel for looking at the scene without the menu. The flight hides it. ----

    private static void PreviewPanel(EnvironmentWeather weather, string name)
    {
        Transform screen = UiParts.Canvas("Preview panel", 0).transform;
        EnvironmentSceneSelector selector = new GameObject("Environment selector").AddComponent<EnvironmentSceneSelector>();
        selector.weather = weather;
        UiParts.WithShadow(UiParts.Label(screen, "Help", name + "    W A S D = move, Q E = down and up, arrow keys = look, Shift = fast", UiParts.Top, 0f, 14f, 1200f, 30f, 20, TextAnchor.MiddleCenter, Color.white));
        selector.status = UiParts.WithShadow(UiParts.Label(screen, "Status", "", UiParts.Top, 0f, 44f, 1200f, 30f, 20, TextAnchor.MiddleCenter, Color.white));
        string[] captions = { "CITY", "AIRPORT", "WEATHER", "TIME", "WIND -", "WIND +", "GRAPHICS" };
        UnityAction[] actions = { selector.SelectCity, selector.SelectAirport, selector.NextWeather, selector.NextTime, selector.LessWind, selector.MoreWind, selector.NextGraphics };
        for (int i = 0; i < captions.Length; i++) UiParts.Click(UiParts.TextButton(screen, captions[i], UiParts.BottomLeft, 40f + i * 172f, 24f, 162f, 50f, 20, false), actions[i]);
        GameObject events = new GameObject("EventSystem");
        events.AddComponent<EventSystem>();
        events.AddComponent<StandaloneInputModule>();
    }
}
