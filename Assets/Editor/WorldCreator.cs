using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.WorldSystem;
using Object = UnityEngine.Object;

// Makes the files of the world that are missing: list of models, land, block prefabs and World.asset.
// The numbers come from Tools/WorldModels. Files that exist are never replaced.
public static class WorldCreator
{
    private const string Root = WorldFiles.Root, Source = "Tools/WorldModels/";
    private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

#pragma warning disable 0649
    [Serializable] private sealed class Plan { public PlanBlock[] blocks; public PlanModel[] models; }
    [Serializable] private sealed class PlanBlock { public string name; public PlanItem[] items; }
    [Serializable] private sealed class PlanItem { public string kind; public float x, y, z, turn; public float[] tint, scale; }
    [Serializable] private sealed class PlanModel { public string name; public PlanBox[] boxes; }
    [Serializable] private sealed class PlanBox { public float x0, y0, z0, x1, y1, z1; }
#pragma warning restore 0649

    [MenuItem("UAV Simulator/World/Create Missing Files")]
    public static void CreateMissing()
    {
        foreach (string folder in new string[] { "Materials", "Models", "Pictures", "Blocks", "Baked", "Map" }) Directory.CreateDirectory(Root + folder);
        WorldFiles.CreateMaterials();
        foreach (string file in Directory.GetFiles(Root + "Models", "*.fbx")) WorldFiles.SetUpModel(file.Replace('\\', '/'));
        ReadModels();
        Plan plan = JsonUtility.FromJson<Plan>(File.ReadAllText(Source + "CityPlan.json"));
        CreateModelList(plan);
        CreateLand();
        CreateWeather();
        CreateBlocks(plan);
        WorldData world = CreateWorld();
        bool baked = true;
        foreach (PlanBlock block in plan.blocks) baked &= File.Exists(Root + "Baked/" + block.name + ".asset");
        if (!baked || !File.Exists(WorldFiles.FarPicture)) { WorldBaker.BakeAll(); WorldFiles.CreateMaterials(); }
        FillWorld(world);
        AssetDatabase.SaveAssets();
        Debug.Log("The world is complete.");
    }

    // A model of Assets/World/Models by its name.
    internal static Mesh Model(string name)
    {
        if (meshes.Count == 0) ReadModels();
        Mesh mesh;
        if (!meshes.TryGetValue(name, out mesh)) Debug.LogError("Missing model " + name);
        return mesh;
    }

    private static void ReadModels()
    {
        meshes.Clear();
        foreach (string file in Directory.GetFiles(Root + "Models", "*.fbx"))
            foreach (Object item in AssetDatabase.LoadAllAssetsAtPath(file.Replace('\\', '/')))
                if (item is Mesh) meshes[item.name] = (Mesh)item;
    }

    // ---- collision boxes and lamps ----

    private static void CreateModelList(Plan plan)
    {
        string path = Root + "Models/Models.asset";
        if (File.Exists(path)) return;
        WorldModels list = ScriptableObject.CreateInstance<WorldModels>();
        List<WorldModel> models = new List<WorldModel>();
        foreach (PlanModel item in plan.models) {
            WorldModel model = new WorldModel();
            model.name = item.name;
            List<Bounds> boxes = new List<Bounds>();
            foreach (PlanBox b in item.boxes) boxes.Add(new Bounds(new Vector3(-(b.x0 + b.x1) / 2f, (b.z0 + b.z1) / 2f, -(b.y0 + b.y1) / 2f), new Vector3(b.x1 - b.x0, b.z1 - b.z0, b.y1 - b.y0)));
            if (item.name == "Signal") { boxes.Add(new Bounds(new Vector3(0f, 2.8f, 0f), new Vector3(0.3f, 5.6f, 0.3f))); boxes.Add(new Bounds(new Vector3(0f, 5.5f, 2.3f), new Vector3(0.3f, 1.4f, 4.6f))); }
            else if (boxes.Count == 0 && item.name != "EdgeLight" && item.name != "Rotor") boxes.Add(meshes[item.name].bounds);
            model.boxes = boxes.ToArray();
            model.lamps = Lamps(item.name);
            models.Add(model);
        }
        list.models = models.ToArray();
        AssetDatabase.CreateAsset(list, path);
    }

    private static WorldLamp Lamp(float x, float y, float z, Color colour, float size, float ground)
    {
        WorldLamp lamp = new WorldLamp();
        lamp.place = new Vector3(x, y, z); lamp.colour = colour; lamp.size = size; lamp.ground = ground;
        return lamp;
    }

    private static WorldLamp[] Lamps(string model)
    {
        Color warm = new Color(1f, 0.80f, 0.52f), white = new Color(1f, 0.95f, 0.84f), red = new Color(1f, 0.16f, 0.10f);
        if (model == "Lamp") return new WorldLamp[] { Lamp(0f, 7.8f, 2.15f, warm, 2.6f, 19f) };
        if (model == "ParkLamp") return new WorldLamp[] { Lamp(0f, 3.8f, 0f, warm, 2f, 11f) };
        if (model == "EdgeLight") return new WorldLamp[] { Lamp(0f, 0.28f, 0f, white, 1.5f, 2.5f) };
        if (model == "Papi") return new WorldLamp[] { Lamp(0f, 0.28f, 0.35f, white, 1.6f, 0f), Lamp(-1.6f, 0.28f, 0.35f, white, 1.6f, 0f), Lamp(-3.2f, 0.28f, 0.35f, red, 1.6f, 0f), Lamp(-4.8f, 0.28f, 0.35f, red, 1.6f, 0f) };
        if (model == "ControlTower") return new WorldLamp[] { Lamp(-1f, 37f, -1f, red, 3f, 0f) };
        if (model == "Crane") return new WorldLamp[] { Lamp(0f, 55.6f, 0f, red, 3f, 0f), Lamp(-42f, 48f, 0f, red, 2.4f, 0f) };
        if (model == "TvTower") return new WorldLamp[] { Lamp(0f, 173.2f, 0f, red, 7f, 0f) };
        if (model.StartsWith("Tower")) { Bounds b = meshes[model].bounds; return new WorldLamp[] { Lamp(b.center.x, b.max.y + 0.3f, b.center.z, red, 3.4f, 0f) }; }
        return new WorldLamp[0];
    }

    // ---- land ----

    private static void CreateLand()
    {
        string path = Root + "Map/Land.asset";
        if (File.Exists(path)) return;
        const int points = 1025;
        byte[] raw = File.ReadAllBytes(Source + "Heights.raw");
        float[,] heights = new float[points, points];
        for (int z = 0; z < points; z++)
            for (int x = 0; x < points; x++) { int i = (z * points + x) * 2; heights[z, x] = (raw[i] + raw[i + 1] * 256) / 65535f; }
        TerrainData land = new TerrainData();
        land.heightmapResolution = points;
        land.size = new Vector3(WorldData.Size, 2048f, WorldData.Size);
        land.SetHeights(0, 0, heights);
        AssetDatabase.CreateAsset(land, path);
    }

    // ---- weather ----

    private static Color Grey(float r, float g, float b) { return new Color(r, g, b, 1f); }

    private static WeatherLook Look(string name, Color top, Color horizon, Color horizonSun, Color sun, float sunHeight, Color light, Color lightBelow, float haze, float skyHaze, float cloudShadows, float wind)
    {
        WeatherLook look = new WeatherLook();
        look.name = name; look.sky = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Pictures/Sky" + name + ".jpg");
        look.top = top; look.horizon = horizon; look.horizonSun = horizonSun; look.sun = sun; look.sunHeight = sunHeight; look.light = light; look.lightBelow = lightBelow;
        look.ground = new Color(0.30f, 0.32f, 0.25f); look.haze = haze; look.skyHaze = skyHaze; look.cloudShadows = cloudShadows; look.wind = wind;
        return look;
    }

    private static void CreateWeather()
    {
        string path = Root + "Weather.asset";
        if (File.Exists(path)) return;
        WeatherLooks looks = ScriptableObject.CreateInstance<WeatherLooks>();
        WeatherLook clear = Look("Clear", Grey(0.34f, 0.52f, 0.70f), Grey(0.70f, 0.76f, 0.79f), Grey(0.88f, 0.89f, 0.88f), Grey(1.00f, 0.94f, 0.83f), 36f, Grey(0.42f, 0.47f, 0.54f), Grey(0.26f, 0.26f, 0.23f), 0.9f, 0.07f, 0.30f, 2f);
        WeatherLook cloudy = Look("Cloudy", Grey(0.62f, 0.66f, 0.72f), Grey(0.71f, 0.73f, 0.76f), Grey(0.83f, 0.84f, 0.85f), Grey(0.66f, 0.63f, 0.58f), 42f, Grey(0.52f, 0.55f, 0.59f), Grey(0.32f, 0.32f, 0.30f), 1.4f, 0.09f, 0.75f, 4f);
        WeatherLook windy = Look("Windy", Grey(0.44f, 0.51f, 0.60f), Grey(0.52f, 0.59f, 0.67f), Grey(0.70f, 0.72f, 0.74f), Grey(0.95f, 0.91f, 0.84f), 50f, Grey(0.42f, 0.46f, 0.53f), Grey(0.26f, 0.26f, 0.24f), 0.8f, 0.08f, 0.45f, 9f);
        WeatherLook rain = Look("Rain", Grey(0.50f, 0.53f, 0.54f), Grey(0.60f, 0.62f, 0.62f), Grey(0.66f, 0.68f, 0.67f), Grey(0.12f, 0.12f, 0.12f), 50f, Grey(0.64f, 0.67f, 0.69f), Grey(0.40f, 0.41f, 0.41f), 7f, 0.30f, 0f, 5f);
        WeatherLook wet = Look("Wet", Grey(0.58f, 0.63f, 0.67f), Grey(0.68f, 0.71f, 0.72f), Grey(0.88f, 0.88f, 0.86f), Grey(0.86f, 0.80f, 0.68f), 30f, Grey(0.45f, 0.49f, 0.53f), Grey(0.27f, 0.28f, 0.27f), 1.8f, 0.10f, 0.60f, 3f);
        WeatherLook snow = Look("Snow", Grey(0.67f, 0.69f, 0.70f), Grey(0.70f, 0.72f, 0.74f), Grey(0.75f, 0.77f, 0.78f), Grey(0.16f, 0.16f, 0.16f), 45f, Grey(0.58f, 0.61f, 0.65f), Grey(0.44f, 0.46f, 0.49f), 10f, 0.40f, 0f, 3f);
        rain.rain = 1f; rain.wet = 1f; wet.wet = 1f; snow.snowfall = 1f; snow.snow = 1f; snow.ground = new Color(0.62f, 0.65f, 0.69f);
        looks.day = new WeatherLook[] { clear, cloudy, windy, rain, wet, snow };
        looks.sunset = Look("Sunset", Grey(0.45f, 0.53f, 0.61f), Grey(0.62f, 0.62f, 0.61f), Grey(0.97f, 0.79f, 0.58f), Grey(1.00f, 0.62f, 0.34f), 11f, Grey(0.38f, 0.40f, 0.46f), Grey(0.22f, 0.20f, 0.19f), 1.3f, 0.10f, 0.3f, 2f);
        looks.night = Look("Night", Grey(0.05f, 0.10f, 0.16f), Grey(0.10f, 0.125f, 0.16f), Grey(0.11f, 0.13f, 0.16f), Grey(0.14f, 0.19f, 0.28f), 45f, Grey(0.085f, 0.11f, 0.155f), Grey(0.045f, 0.05f, 0.06f), 0.9f, 0.08f, 0f, 2f);
        looks.night.ground = new Color(0.03f, 0.035f, 0.04f);
        AssetDatabase.CreateAsset(looks, path);
    }

    // ---- blocks ----

    private static void CreateBlocks(Plan plan)
    {
        int field = 0;
        foreach (PlanBlock block in plan.blocks) {
            string path = Root + "Blocks/" + block.name + ".prefab";
            GameObject top = new GameObject(block.name);
            WorldBlockPlan settings = top.AddComponent<WorldBlockPlan>();
            if (block.name == "DronePort") { settings.area = new Rect(-120f, -40f, 240f, 240f); Place(settings, 36, 2, 2); }
            else if (block.name == "Airport") { settings.area = new Rect(-120f, -120f, 440f, 1040f); Place(settings, 22, 2, 4); }
            else {
                Place(settings, field, 1, 1);
                field = field == 21 ? 24 : field == 29 ? 32 : field + 1;         // fields 22, 23, 30 and 31 belong to the airport
            }
            settings.street = block.name == "River" ? Sides(true, false, true, false) : block.name == "RiverBridge" ? Sides(true, true, true, false) :
                block.name == "Farm" || block.name == "DronePort" || block.name == "Airport" || block.name.StartsWith("Edge") ? Sides(false, false, false, false) : Sides(true, true, true, true);
            if (!File.Exists(path)) {
                AddPart(top.transform, block.name + "Ground", Vector3.zero, 180f, Vector3.one, Color.white);
                foreach (PlanItem item in block.items)
                    AddPart(top.transform, item.kind, new Vector3(item.x, item.z, item.y), 180f - item.turn, new Vector3(item.scale[0], item.scale[2], item.scale[1]), new Color(item.tint[0], item.tint[1], item.tint[2]));
                PrefabUtility.CreatePrefab(path, top);
            }
            Object.DestroyImmediate(top);
        }
    }

    private static bool[] Sides(bool south, bool east, bool north, bool west) { return new bool[] { south, east, north, west }; }

    private static void Place(WorldBlockPlan settings, int field, int wide, int high) { settings.pictureField = field; settings.fieldsWide = wide; settings.fieldsHigh = high; }

    private static void AddPart(Transform parent, string model, Vector3 place, float turn, Vector3 scale, Color tint)
    {
        Mesh mesh;
        if (!meshes.TryGetValue(model, out mesh)) { Debug.LogError("Missing model " + model); return; }
        GameObject part = new GameObject(model);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = place;
        part.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
        part.transform.localScale = scale;
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.AddComponent<MeshRenderer>().sharedMaterials = MaterialsOf(model, mesh);
        if (tint != Color.white) part.AddComponent<WorldPart>().tint = tint;
    }

    // The FBX files name the material of each part of a model.
    private static Material[] MaterialsOf(string model, Mesh mesh)
    {
        GameObject file = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(mesh));
        foreach (MeshFilter filter in file.GetComponentsInChildren<MeshFilter>(true)) if (filter.sharedMesh == mesh) {
            Material[] materials = filter.GetComponent<Renderer>().sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = WorldFiles.Material(materials[i].name);
            return materials;
        }
        return new Material[0];
    }

    // ---- World.asset ----

    private static WorldData CreateWorld()
    {
        string path = Root + "World.asset";
        WorldData world = AssetDatabase.LoadAssetAtPath<WorldData>(path);
        if (world != null) return world;
        world = ScriptableObject.CreateInstance<WorldData>();
        world.trees = Trees();
        AssetDatabase.CreateAsset(world, path);
        return world;
    }

    private static WorldTree[] Trees()
    {
        string text = File.ReadAllText(Source + "foliage.json");
        List<WorldTree> trees = new List<WorldTree>();
        foreach (string name in new string[] { "TreeStreet", "TreeStreet2", "TreePark", "TreePark2", "TreeSlim", "TreeSmall", "TreeSpruce", "TreeSpruce2", "Bush", "BushLow" }) {
            WorldTree tree = new WorldTree();
            float[] side = Numbers(text, name + "_side", 4), top = Numbers(text, name + "_top", 4), size = Numbers(text, name, 3);
            tree.name = name;
            tree.side = Rect.MinMaxRect(side[0], side[1], side[2], side[3]);
            tree.top = Rect.MinMaxRect(top[0], top[1], top[2], top[3]);
            tree.width = size[0]; tree.height = size[1];
            tree.highest = name == "TreePark" || name == "TreePark2" ? 420f : name == "TreeStreet" || name == "TreeStreet2" ? 260f : name.StartsWith("TreeSpruce") ? 1150f : 0f;
            tree.lowest = name.StartsWith("TreeSpruce") ? 40f : -20f;
            trees.Add(tree);
        }
        return trees.ToArray();
    }

    // The list "name": [1, 2, 3] in the file.
    private static float[] Numbers(string text, string name, int count)
    {
        int start = text.IndexOf('[', text.IndexOf("\"" + name + "\"")) + 1;
        string[] parts = text.Substring(start, text.IndexOf(']', start) - start).Split(',');
        float[] numbers = new float[count];
        for (int i = 0; i < count; i++) numbers[i] = float.Parse(parts[i].Trim(), System.Globalization.CultureInfo.InvariantCulture);
        return numbers;
    }

    private static WorldBlock Baked(string name) { return AssetDatabase.LoadAssetAtPath<WorldBlock>(Root + "Baked/" + name + ".asset"); }

    private static WorldZone Zone(string name, int r, int g, int b, float trees, string blocks)
    {
        WorldZone zone = new WorldZone();
        zone.name = name; zone.mapColour = new Color32((byte)r, (byte)g, (byte)b, 255); zone.trees = trees;
        List<WorldBlock> list = new List<WorldBlock>();
        foreach (string block in blocks.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) list.Add(Baked(block));
        zone.blocks = list.ToArray();
        return zone;
    }

    private static WorldSite Site(string name, float x, float z, Rect clear)
    {
        WorldSite site = new WorldSite();
        site.block = Baked(name); site.place = new Vector2(x, z); site.clear = clear;
        return site;
    }

    private static void FillWorld(WorldData world)
    {
        if (world.map == null) world.map = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Map/WorldMap.png");
        if (world.land == null) world.land = AssetDatabase.LoadAssetAtPath<TerrainData>(Root + "Map/Land.asset");
        if (world.detail == null) world.detail = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Pictures/LandDetail.png");
        if (world.roads == null) world.roads = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Map/Roads.txt");
        if (world.zones.Length == 0) world.zones = new WorldZone[] {
            Zone("Downtown", 230, 60, 60, 0f, "Tower1 Tower2 Tower3 Tower4 Tower1 Tower2 Tower3 Tower4 OfficeCourt HotelBlock Shopping Site"),
            Zone("City", 240, 150, 60, 0f, "OldTown1 OldTown2 OldTown1 OldTown2 ChurchSquare LoftBlock HotelBlock SchoolBlock Market OfficeCourt Flats3"),
            Zone("Flats", 240, 220, 80, 0f, "Flats1 Flats2 Flats3 Flats1 Flats2 Flats3 SchoolBlock Market"),
            Zone("Houses", 250, 170, 200, 0f, "Houses1 Houses2 Houses3"),
            Zone("Works", 150, 110, 170, 0f, "Works1 Works2 Works3 Works4"),
            Zone("Park", 90, 230, 90, 0f, "Park1 Park2 Park1"),
            Zone("River", 60, 120, 230, 0f, "River"),
            Zone("Farm", 180, 90, 40, 0f, "Farm"),
            Zone("Water", 30, 60, 160, 0f, ""), Zone("Place", 255, 255, 255, 0f, ""),
            Zone("Forest", 20, 100, 40, 105f, ""), Zone("Field", 200, 190, 120, 0.7f, ""),
            Zone("Meadow", 150, 190, 110, 3f, ""), Zone("Rock", 128, 128, 128, 2f, "")
        };
        foreach (WorldZone zone in world.zones) { zone.river |= zone.name == "River"; zone.water |= zone.name == "Water"; }
        if (world.sites.Length == 0) world.sites = new WorldSite[] { Site("DronePort", 0f, 0f, new Rect(-120f, -40f, 240f, 240f)), Site("Airport", 3200f, -2800f, new Rect(-150f, -760f, 490f, 2320f)) };
        if (world.bridge == null) world.bridge = Baked("RiverBridge");
        if (world.edge == null) world.edge = Baked("Edge");
        if (world.edgeCorner == null) world.edgeCorner = Baked("EdgeCorner");
        Use(ref world.walls, "CityWalls"); Use(ref world.ground, "CityGround"); Use(ref world.airfield, "CityAirfield"); Use(ref world.water, "CityWater");
        Use(ref world.far, "CityFar"); Use(ref world.foliage, "Foliage"); Use(ref world.farTrees, "FarTrees"); Use(ref world.landNear, "LandNear"); Use(ref world.landFar, "LandFar");
        Use(ref world.road, "CityRoad"); Use(ref world.shadow, "GroundShadow"); Use(ref world.leafShadow, "LeafShadow"); Use(ref world.glow, "LampGlow"); Use(ref world.map2D, "WorldMap2D");
        if (world.landmarks == null) world.landmarks = WorldLandmarks.CreateIfMissing(world);
        EditorUtility.SetDirty(world);
    }

    private static void Use(ref Material slot, string name) { if (slot == null) slot = WorldFiles.Material(name); }
}
