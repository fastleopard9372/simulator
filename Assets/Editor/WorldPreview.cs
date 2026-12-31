using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UAVSimulator.WorldSystem;

// Helps to look at the world and to change the land without pressing Play.
public static class WorldPreview
{
    private static WorldStreamer shown;
    private static Vector3 last;

    // The world is made by the program, so an open scene looks empty. This shows it around the camera of the Scene window. Nothing of it is saved.
    [MenuItem("UAV Simulator/World/Show Or Hide World In Scene")]
    public static void Toggle()
    {
        if (shown != null) { Hide(); return; }
        if (EditorApplication.isPlaying) { Debug.Log("The world is already running."); return; }
        shown = Object.FindObjectOfType<WorldStreamer>();
        if (shown == null) { Debug.LogWarning("Open ModernCity, CivilianAirport or SimulatorHub first."); return; }
        Remove();                                           // left over when the scripts were compiled again
        last = new Vector3(0f, -99999f, 0f);
        EditorApplication.update += Follow;
        EditorApplication.playmodeStateChanged += Hide;
        Follow();
    }

    private static void Hide()
    {
        EditorApplication.update -= Follow;
        EditorApplication.playmodeStateChanged -= Hide;
        if (shown != null) Remove();
        shown = null;
        WorldPreviewLight.Apply();
    }

    // Only objects that were made by the preview; they are the ones that are not saved.
    private static void Remove()
    {
        for (int i = shown.transform.childCount - 1; i >= 0; i--) {
            GameObject part = shown.transform.GetChild(i).gameObject;
            if ((part.hideFlags & HideFlags.DontSave) == HideFlags.DontSave) Object.DestroyImmediate(part);
        }
    }

    private static void Follow()
    {
        if (shown == null) { Hide(); return; }
        SceneView view = SceneView.lastActiveSceneView;
        Vector3 place = view == null || view.camera == null ? Vector3.zero : view.camera.transform.position;
        if ((place - last).sqrMagnitude < 30f * 30f) return;
        last = place;
        shown.Prepare(place);
        foreach (Transform part in shown.Made.GetComponentsInChildren<Transform>(true)) part.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
        SceneView.RepaintAll();
    }

    // Opens the land as a Unity terrain, to change it with the brushes. Every change goes at once into Assets/World/Map/Land.asset.
    [MenuItem("UAV Simulator/World/Edit Land")]
    public static void EditLand()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(WorldFiles.Root + "Map/Land.asset");
        if (data == null) { Debug.LogError("Missing " + WorldFiles.Root + "Map/Land.asset"); return; }
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        GameObject land = Terrain.CreateTerrainGameObject(data);
        land.name = "Land (saved in Land.asset, not in this scene)";
        land.transform.position = new Vector3(WorldData.West, WorldMap.LandBottom, WorldData.South);
        if (data.splatPrototypes.Length == 0) {             // the colour picture of the land, only to see it here
            SplatPrototype picture = new SplatPrototype();
            picture.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(WorldFiles.Root + "Pictures/LandFar_color.jpg");
            picture.tileSize = new Vector2(WorldData.Size, WorldData.Size);
            data.alphamapResolution = 16;
            data.splatPrototypes = new SplatPrototype[] { picture };
        }
        Terrain terrain = land.GetComponent<Terrain>();
        terrain.materialType = Terrain.MaterialType.BuiltInLegacyDiffuse;
        terrain.basemapDistance = WorldData.Size;
        Selection.activeGameObject = land;
    }
}
