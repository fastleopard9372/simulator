using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.EnvironmentSystem;

public static class EnvironmentSceneGenerator
{
    private static readonly string[] Names = { "ModernCity", "CivilianAirport", "Countryside", "TrainingCenter" };
    private static readonly string[] Themes = { "City", "Airport", "Country", "Training" };
    private static readonly string[] Scenes = {
        "Assets/Scenes/ModernCity.unity", "Assets/Scenes/CivilianAirport.unity",
        "Assets/Scenes/Countryside.unity", "Assets/Scenes/TrainingCenter.unity"
    };
    private static readonly List<Renderer> lights = new List<Renderer>();
    private static readonly List<Renderer> clouds = new List<Renderer>();

    [MenuItem("UAV Simulator/Generate Environments")]
    public static void Generate()
    {
        EnsureFolders();
        EnvironmentModuleGenerator.Generate();
        for (int i = 0; i < 4; i++) EnvironmentTextureGenerator.GetMaterials(Themes[i]);
        for (int i = 0; i < 4; i++) {
            if (!File.Exists(Scenes[i])) BuildScene(i);
            else Debug.Log("Preserved existing environment scene: " + Names[i]);
            AddBuildScene(Scenes[i]);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("UAV Simulator/Validate Environments")]
    public static void Validate()
    {
        bool good = true;
        for (int i = 0; i < 4; i++) {
            if (!File.Exists(Scenes[i])) { Debug.LogError("Missing scene " + Scenes[i]); good = false; }
            if (AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Environment/" + Themes[i] + "_Atlas.png") == null) {
                Debug.LogError("Missing texture atlas for " + Names[i]); good = false;
            }
        }
        string[] modules = { "Tree", "Streetlight", "Building", "Gate", "LandingPad", "Hangar", "House" };
        foreach (string module in modules)
            if (EnvironmentModuleGenerator.Load(module) == null) {
                Debug.LogError("Missing module " + module); good = false;
            }
        if (good) Debug.Log("Four environment scenes, atlases and shared modules exist. Open each scene and profile on Android before claiming acceptance.");
    }

    private static void EnsureFolders()
    {
        Folder("Assets", "Scenes"); Folder("Assets", "Models");
        Folder("Assets/Models", "Environment"); Folder("Assets/Models/Environment", "Generated");
        Folder("Assets", "Textures"); Folder("Assets/Textures", "Environment");
        Folder("Assets", "Materials"); Folder("Assets/Materials", "Environment");
        Folder("Assets", "Prefabs"); Folder("Assets/Prefabs", "Environment");
    }
    private static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    private static void BuildScene(int index)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        lights.Clear(); clouds.Clear();
        Material[] materials = EnvironmentTextureGenerator.GetMaterials(Themes[index]);
        RenderSettings.skybox = EnvironmentTextureGenerator.GetSkybox();
        GameObject world = new GameObject(Names[index] + " environment");
        if (index == 0) City(world.transform, materials);
        else if (index == 1) Airport(world.transform, materials);
        else if (index == 2) Country(world.transform, materials);
        else Training(world.transform, materials);
        CreateClouds(world.transform);
        GameObject sunObject = new GameObject("Sun");
        sunObject.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        GameObject atmosphere = new GameObject("Weather and graphics");
        EnvironmentWeather weather = atmosphere.AddComponent<EnvironmentWeather>();
        weather.sun = sun;
        weather.emissiveRenderers = lights.ToArray();
        weather.cloudRenderers = clouds.ToArray();
        CreateCamera(index);
        CreateUi(weather, Names[index]);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), Scenes[index]);
    }

    private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size,
        Material material, bool collider)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) Object.DestroyImmediate(obj.GetComponent<Collider>());
        obj.isStatic = true;
        return obj;
    }

    private static GameObject Plane(Transform parent, string name, float size, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Plane);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
        obj.GetComponent<Renderer>().sharedMaterial = material;
        obj.isStatic = true;
        return obj;
    }

    private static GameObject Place(Transform parent, string module, Vector3 position, Vector3 scale)
    {
        GameObject prefab = EnvironmentModuleGenerator.Load(module);
        GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.name = module;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        foreach (Transform item in obj.GetComponentsInChildren<Transform>()) item.gameObject.isStatic = true;
        if (module == "Streetlight") {
            foreach (Renderer renderer in obj.GetComponentsInChildren<Renderer>())
                if (renderer.gameObject.name == "Lamp emissive") lights.Add(renderer);
        }
        if (module == "Building") {
            foreach (Renderer renderer in obj.GetComponentsInChildren<Renderer>())
                if (renderer.gameObject.name.Contains("window")) lights.Add(renderer);
        }
        return obj;
    }

    private static void CreateClouds(Transform parent)
    {
        Material material = EnvironmentTextureGenerator.GetCloudMaterial();
        for (int i = 0; i < 6; i++) {
            GameObject cloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cloud.name = "Low cost cloud";
            cloud.transform.SetParent(parent, false);
            cloud.transform.localPosition = new Vector3((i * 73) % 260 - 130, 45f + i % 3 * 8f,
                (i * 91) % 240 - 120);
            cloud.transform.localScale = new Vector3(20f + i % 3 * 9f, 2.2f, 8f + i % 2 * 5f);
            Object.DestroyImmediate(cloud.GetComponent<Collider>());
            Renderer renderer = cloud.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            clouds.Add(renderer);
            cloud.AddComponent<CloudDrift>();
        }
    }

    private static void CreateCamera(int index)
    {
        GameObject obj = new GameObject("Main Camera");
        obj.tag = "MainCamera";
        obj.transform.position = index == 0 ? new Vector3(0f, 30f, -100f) :
            index == 1 ? new Vector3(35f, 20f, -120f) :
            index == 2 ? new Vector3(-55f, 30f, -100f) : new Vector3(0f, 18f, -75f);
        obj.transform.LookAt(index == 0 ? new Vector3(0f, 8f, 0f) : Vector3.zero);
        Camera camera = obj.AddComponent<Camera>();
        camera.farClipPlane = 300f;
        camera.clearFlags = RenderSettings.skybox == null ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
        camera.backgroundColor = new Color(0.55f, 0.7f, 0.82f);
        obj.AddComponent<AudioListener>();
        obj.AddComponent<EnvironmentPreviewCamera>();
    }

    private static void CreateUi(EnvironmentWeather weather, string name)
    {
        GameObject canvasObject = new GameObject("Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        canvasObject.AddComponent<GraphicRaycaster>();
        GameObject eventObject = new GameObject("EventSystem");
        eventObject.AddComponent<UnityEngine.EventSystems.EventSystem>();
        eventObject.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        GameObject logic = new GameObject("Environment selector");
        EnvironmentSceneSelector selector = logic.AddComponent<EnvironmentSceneSelector>();
        selector.weather = weather;
        CreateText(canvas.transform, name + " | WASD fly, Q/E altitude, arrows look", new Vector2(0f, 320f), 20, 1100f);
        selector.status = CreateText(canvas.transform, "Weather", new Vector2(0f, 270f), 18, 1000f);
        CreateButton(canvas.transform, "City", new Vector2(-535f, -320f), selector.SelectCity);
        CreateButton(canvas.transform, "Airport", new Vector2(-385f, -320f), selector.SelectAirport);
        CreateButton(canvas.transform, "Country", new Vector2(-235f, -320f), selector.SelectCountryside);
        CreateButton(canvas.transform, "Training", new Vector2(-85f, -320f), selector.SelectTraining);
        CreateButton(canvas.transform, "Time", new Vector2(65f, -320f), selector.NextWeather);
        CreateButton(canvas.transform, "Graphics", new Vector2(215f, -320f), selector.NextGraphics);
        CreateButton(canvas.transform, "Wind -", new Vector2(365f, -320f), selector.LessWind);
        CreateButton(canvas.transform, "Wind +", new Vector2(515f, -320f), selector.MoreWind);
    }

    private static Text CreateText(Transform parent, string content, Vector2 position, int size, float width)
    {
        GameObject obj = new GameObject(content);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(width, 45f);
        rect.anchoredPosition = position;
        Text label = obj.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        label.fontSize = size;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;
        label.text = content;
        label.raycastTarget = false;
        return label;
    }

    private static void CreateButton(Transform parent, string content, Vector2 position, UnityAction action)
    {
        GameObject obj = new GameObject(content);
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(140f, 44f);
        rect.anchoredPosition = position;
        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.08f, 0.37f, 0.55f, 0.88f);
        UnityEngine.UI.Button button = obj.AddComponent<UnityEngine.UI.Button>();
        CreateText(obj.transform, content, Vector2.zero, 17, 135f);
        UnityEventTools.AddPersistentListener(button.onClick, action);
    }

    private static void AddBuildScene(string path)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene scene in scenes) if (scene.path == path) return;
        scenes.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    private static void City(Transform world, Material[] materials)
    {
        Plane(world, "City ground collider", 400f, materials[0]);
        int[] roads = { -80, 0, 80 };
        foreach (int line in roads) {
            Box(world, "North-south road", new Vector3(line, 0.04f, 0f),
                new Vector3(12f, 0.08f, 320f), materials[2], false);
            Box(world, "East-west road", new Vector3(0f, 0.05f, line),
                new Vector3(320f, 0.08f, 12f), materials[2], false);
            for (int side = -1; side <= 1; side += 2) {
                Box(world, "Road sidewalk", new Vector3(line + side * 7.5f, 0.12f, 0f),
                    new Vector3(2.5f, 0.18f, 320f), materials[1], false);
                Box(world, "Road sidewalk", new Vector3(0f, 0.12f, line + side * 7.5f),
                    new Vector3(320f, 0.18f, 2.5f), materials[1], false);
            }
        }
        int[] block = { -130, -105, -55, -30, 30, 55, 105, 130 };
        int built = 0;
        foreach (int x in block)
            foreach (int z in block) {
                if (Mathf.Abs(x) < 60 && Mathf.Abs(z) < 60) continue;
                int category = (Mathf.Abs(x * 3 + z * 7) / 5) % 3;
                float height = category == 0 ? 40f + (built % 4) * 6f :
                    category == 1 ? 11f + (built % 3) * 3f : 19f + (built % 4) * 3f;
                Place(world, category == 1 ? "House" : "Building",
                    new Vector3(x, 0f, z), category == 1 ? new Vector3(2f, 1f, 2f) :
                    new Vector3(category == 2 ? 2.1f : 1.45f, height / 10f, category == 2 ? 1.7f : 1.45f));
                if (category != 1 && built % 13 == 0) {
                    Place(world, "LandingPad", new Vector3(x, height + 0.1f, z),
                        new Vector3(0.8f, 1f, 0.8f));
                    Renderer topLight = Box(world, "Rooftop marker light", new Vector3(x, height + 0.5f, z),
                        new Vector3(0.4f, 0.05f, 0.4f), materials[3], false).GetComponent<Renderer>();
                    lights.Add(topLight);
                }
                built++;
            }
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2) {
                Box(world, "Park", new Vector3(x * 40f, 0.08f, z * 40f),
                    new Vector3(34f, 0.12f, 34f), materials[0], false);
                for (int i = 0; i < 9; i++)
                    Place(world, "Tree", new Vector3(x * 40f + (i % 3 - 1) * 10f,
                        0.15f, z * 40f + (i / 3 - 1) * 10f), Vector3.one * 1.1f);
            }
        for (int i = -3; i <= 3; i++)
            for (int side = -1; side <= 1; side += 2)
                Place(world, "Streetlight", new Vector3(-80f + side * 10f, 0.1f, i * 40f), Vector3.one);
        Box(world, "Bridge deck", new Vector3(0f, 5f, -20f),
            new Vector3(75f, 0.6f, 8f), materials[2], true);
        for (int x = -1; x <= 1; x += 2)
            Box(world, "Bridge support", new Vector3(x * 27f, 2.5f, -20f),
                new Vector3(2f, 5f, 2f), materials[1], true);
    }

    private static void Airport(Transform world, Material[] materials)
    {
        Plane(world, "Airport terrain collider", 600f, materials[0]);
        Box(world, "Runway", new Vector3(0f, 0.06f, 0f),
            new Vector3(32f, 0.12f, 340f), materials[2], true);
        Box(world, "Parallel taxiway", new Vector3(60f, 0.05f, 0f),
            new Vector3(12f, 0.1f, 300f), materials[2], true);
        for (int z = -1; z <= 1; z++)
            Box(world, "Taxiway connector", new Vector3(35f, 0.07f, z * 105f),
                new Vector3(60f, 0.08f, 9f), materials[2], true);
        for (int i = -9; i <= 9; i++)
            Box(world, "Runway center marking", new Vector3(0f, 0.14f, i * 16f),
                new Vector3(0.55f, 0.015f, 6f), materials[1], false);
        for (int side = -1; side <= 1; side += 2)
            for (int i = -16; i <= 16; i++) {
                Renderer lamp = Box(world, "Runway emissive light", new Vector3(side * 17f, 0.19f, i * 10f),
                    new Vector3(0.25f, 0.12f, 0.25f), materials[3], false).GetComponent<Renderer>();
                lights.Add(lamp);
            }
        for (int i = 0; i < 3; i++)
            Place(world, "Hangar", new Vector3(115f, 0f, -100f + i * 95f), Vector3.one);
        GameObject tower = Box(world, "Control tower with collider", new Vector3(-90f, 13f, -30f),
            new Vector3(7f, 26f, 7f), materials[1], true);
        Box(tower.transform, "Tower cab", new Vector3(0f, 0.53f, 0f),
            new Vector3(1.7f, 0.15f, 1.7f), materials[2], true);
        for (int i = 0; i < 4; i++)
            Place(world, "LandingPad", new Vector3(-95f + (i % 2) * 25f, 0.05f,
                70f + (i / 2) * 25f), Vector3.one);
        Box(world, "Aircraft parking apron", new Vector3(100f, 0.05f, 150f),
            new Vector3(120f, 0.08f, 45f), materials[2], true);
    }

    private static void Country(Transform world, Material[] materials)
    {
        GameObject terrain = new GameObject("Mountain and hill terrain collider");
        terrain.transform.SetParent(world, false);
        Mesh terrainMesh = EnvironmentMeshBuilder.Terrain();
        terrain.AddComponent<MeshFilter>().sharedMesh = terrainMesh;
        terrain.AddComponent<MeshRenderer>().sharedMaterial = materials[0];
        terrain.AddComponent<MeshCollider>().sharedMesh = terrainMesh;
        terrain.isStatic = true;
        MeshObject(world, "River", EnvironmentMeshBuilder.Strip(true), EnvironmentTextureGenerator.GetWaterMaterial());
        MeshObject(world, "Country road", EnvironmentMeshBuilder.Strip(false), materials[2]);
        GameObject lake = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lake.name = "Lake";
        lake.transform.SetParent(world, false);
        lake.transform.localPosition = new Vector3(80f, 0.1f, -65f);
        lake.transform.localScale = new Vector3(42f, 0.01f, 32f);
        lake.GetComponent<Renderer>().sharedMaterial = EnvironmentTextureGenerator.GetWaterMaterial();
        Object.DestroyImmediate(lake.GetComponent<Collider>());
        lake.isStatic = true;
        for (int i = 0; i < 90; i++) {
            float x = (i * 97) % 290 - 145f;
            float z = (i * 57) % 290 - 145f;
            if (Mathf.Abs(x - 20f * Mathf.Sin(z * 0.02f)) < 13f ||
                Vector2.Distance(new Vector2(x, z), new Vector2(80f, -65f)) < 28f) continue;
            Place(world, "Tree", new Vector3(x, EnvironmentMeshBuilder.Height(x, z), z),
                Vector3.one * (0.85f + i % 4 * 0.14f));
        }
        for (int i = 0; i < 10; i++) {
            float x = -90f + (i % 2) * 18f;
            float z = -100f + (i / 2) * 42f;
            Place(world, "House", new Vector3(x, EnvironmentMeshBuilder.Height(x, z), z), Vector3.one);
        }
        for (int i = 0; i < 8; i++) {
            float x = -125f + (i % 4) * 25f;
            float z = 45f + (i / 4) * 25f;
            Box(world, "Cultivated field", new Vector3(x, EnvironmentMeshBuilder.Height(x, z) + 0.08f, z),
                new Vector3(18f, 0.04f, 17f), i % 2 == 0 ? materials[0] : materials[1], false);
        }
        float padX = -55f;
        float padZ = -120f;
        Place(world, "LandingPad", new Vector3(padX, EnvironmentMeshBuilder.Height(padX, padZ) + 0.12f,
            padZ), Vector3.one);
    }

    private static void MeshObject(Transform parent, string name, Mesh mesh, Material material)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial = material;
        obj.isStatic = true;
    }

    private static void Training(Transform world, Material[] materials)
    {
        Plane(world, "Training ground collider", 300f, materials[0]);
        Box(world, "Practice runway", new Vector3(-50f, 0.06f, 0f),
            new Vector3(12f, 0.1f, 125f), materials[2], true);
        for (int i = 0; i < 12; i++) {
            float z = -100f + i * 18f;
            float x = Mathf.Sin(i * 0.7f) * 30f + 25f;
            GameObject gate = Place(world, "Gate", new Vector3(x, 0f, z), Vector3.one);
            gate.transform.localRotation = Quaternion.Euler(0f, i % 2 == 0 ? 0f : 22f, 0f);
        }
        for (int i = 0; i < 6; i++) {
            Place(world, "LandingPad", new Vector3(-100f + (i % 3) * 25f, 0.05f,
                -95f + (i / 3) * 45f), Vector3.one);
            GameObject checkpoint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            checkpoint.name = "Training checkpoint";
            checkpoint.transform.SetParent(world, false);
            checkpoint.transform.localPosition = new Vector3(65f + i % 2 * 15f, 4f, -90f + i * 34f);
            checkpoint.transform.localScale = Vector3.one * 0.8f;
            checkpoint.GetComponent<Renderer>().sharedMaterial = materials[3];
            checkpoint.GetComponent<Collider>().isTrigger = true;
            lights.Add(checkpoint.GetComponent<Renderer>());
        }
        for (int i = 0; i < 10; i++)
            Box(world, "Obstacle pillar", new Vector3(90f + (i % 2) * 15f, 2f, -90f + i * 18f),
                new Vector3(1.5f, 4f, 1.5f), materials[1], true);
        for (int i = 0; i < 3; i++)
            Place(world, "Building", new Vector3(-110f, 0f, 30f + i * 30f),
                new Vector3(1.1f, 0.7f, 1.1f));
    }
}
