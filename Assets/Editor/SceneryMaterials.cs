using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UAVSimulator.EnvironmentSystem;

// Replaces the flat placeholder colours on City and Airport scenery with real surface materials
// and adds a launch pad to each scene. Only renderers that still use a generated placeholder
// material are changed, so materials and meshes assigned by hand are kept.
public static class SceneryMaterials
{
    private const string TextureFolder = "Assets/ThirdParty/Surfaces/";
    private const string MaterialFolder = "Assets/Materials/Environment/Surfaces/";
    private const string PrefabFolder = "Assets/Prefabs/Environment/";
    private static readonly string[] ScenePaths = { "Assets/Scenes/ModernCity.unity", "Assets/Scenes/CivilianAirport.unity" };
    private static readonly string[] Placeholders = { "City_", "Airport_", "Country_", "Training_" };
    private static readonly string[] LicensedModels = { "CameraDrone", "SurveyDrone", "VtolDrone", "AircraftHangar", "CityBuilding", "ControlTower" };

    [MenuItem("UAV Simulator/Apply Scenery Materials")]
    public static void Apply()
    {
        if (!UnityEditorInternal.InternalEditorUtility.inBatchMode &&
            !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!File.Exists(TextureFolder + "Grass_macro.jpg")) {
            Debug.LogError("Surface textures are missing from " + TextureFolder); return;
        }
        string openScene = SceneManager.GetActiveScene().path;
        Prepare();
        UpdateLicensedMaterials();
        UpdatePrefabs();
        foreach (string path in ScenePaths) {
            if (!File.Exists(path)) { Debug.LogWarning("Scene not found: " + path); continue; }
            Scene scene = EditorSceneManager.OpenScene(path);
            int changed = path.Contains("ModernCity") ? City() : Airport();
            UpdateSky();
            RefreshLights();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Scenery materials: " + changed + " surfaces updated in " + path);
        }
        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(openScene) && File.Exists(openScene)) EditorSceneManager.OpenScene(openScene);
    }

    // Folders and texture import settings. Also needed by the menu scene, which uses the same surfaces.
    internal static void Prepare()
    {
        Folder("Assets/Materials/Environment", "Surfaces");
        Folder("Assets/Models/Environment", "Surfaces");
        ConfigureTextures();
    }

    // ---- textures and materials ----

    private static void ConfigureTextures()
    {
        foreach (string file in Directory.GetFiles(TextureFolder)) {
            string path = file.Replace('\\', '/');
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            bool normal = path.Contains("_normal"), cutout = path.EndsWith("Foliage.png");
            bool clamp = cutout || path.Contains("LaunchPad");
            bool ground = path.Contains("Road") || path.Contains("Runway") || path.Contains("Asphalt") || path.Contains("Grass") ||
                path.Contains("Sidewalk") || path.Contains("Apron") || path.Contains("LaunchPad");
            Configure(importer, normal, cutout, clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, ground ? 6 : 2, 1024);
        }
        foreach (string model in LicensedModels) {
            TextureImporter mask = AssetImporter.GetAtPath(MaskPath(model)) as TextureImporter;
            if (mask != null) Configure(mask, false, false, TextureWrapMode.Repeat, 1, 1024);
        }
    }

    // Every file is set up once. This note in its import settings stops later runs from undoing changes made by hand.
    internal const string SettingsDone = "Import settings done";

    private static void Configure(TextureImporter importer, bool normal, bool cutout, TextureWrapMode wrap, int aniso, int size)
    {
        if (importer.userData == SettingsDone) return;
        importer.userData = SettingsDone;
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.alphaIsTransparency = cutout;
        importer.wrapMode = wrap;
        importer.anisoLevel = aniso;
        importer.maxTextureSize = size;
        importer.mipmapEnabled = true;
        importer.SaveAndReimport();
    }

    private static string MaskPath(string model) { return "Assets/ThirdParty/" + model + "/Textures/metallic_smoothness.png"; }

    // Fills only an empty slot, so a map assigned by hand is kept.
    private static void UpdateLicensedMaterials()
    {
        foreach (string model in LicensedModels) {
            Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/ThirdParty/" + model + "/" + model + ".mat");
            Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(MaskPath(model));
            if (material == null || mask == null || material.GetTexture("_MetallicGlossMap") != null) continue;
            material.SetTexture("_MetallicGlossMap", mask);
            material.SetFloat("_GlossMapScale", 1f);
            material.EnableKeyword("_METALLICGLOSSMAP");
            EditorUtility.SetDirty(material);
        }
    }

    private static Texture2D Texture(string file) { return AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + file); }

    internal static Material Surface(string name)
    {
        string path = MaterialFolder + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        if (name.StartsWith("Facade")) {
            material = Create("UAV Simulator/Facade", name + "_color.jpg");
            material.SetTexture("_BumpMap", Texture(name + "_normal.jpg"));
            material.SetTexture("_GlowMap", Texture(name + "_glow.png"));
        } else if (name == "CityGrass" || name == "AirportGrass") {
            float size = name == "CityGrass" ? 400f : 600f;           // these planes map the texture once over their size
            material = Detail("Grass_macro.jpg", "Grass_detail.jpg", Color.white, Vector2.one * size / 130f, Vector2.one * size / 4f);
        } else if (name == "ParkLawn") {
            material = Detail("Grass_macro.jpg", "Grass_detail.jpg", new Color(1.12f, 1.22f, 1f), Vector2.one / 60f, Vector2.one / 3f);
        } else if (name == "RunwayAsphalt") {
            material = Detail("Runway_macro.jpg", "Asphalt_detail.jpg", Color.white, new Vector2(1f / 32f, 1f / 64f), Vector2.one / 2.5f);
            material.mainTextureOffset = new Vector2(0.5f, 0f);
        } else if (name == "TaxiwayAsphalt") {
            material = Detail("Runway_macro.jpg", "Asphalt_detail.jpg", new Color(1.12f, 1.12f, 1.12f), new Vector2(1f / 90f, 1f / 64f), Vector2.one / 2.5f);
        } else if (name == "PaintWhite") {
            material = Detail(null, "Asphalt_detail.jpg", new Color(0.86f, 0.87f, 0.85f), Vector2.one, Vector2.one / 2.5f);
        } else if (name == "PaintYellow") {
            material = Detail(null, "Asphalt_detail.jpg", new Color(0.90f, 0.68f, 0.12f), Vector2.one, Vector2.one / 2.5f);
        } else if (name == "PostMetal") {
            material = Detail(null, "Asphalt_detail.jpg", new Color(0.34f, 0.37f, 0.39f), Vector2.one, Vector2.one);
        } else if (name == "RoofTiles") {
            material = Create("Mobile/Bumped Diffuse", "RoofTiles_color.jpg");
            material.SetTexture("_BumpMap", Texture("RoofTiles_normal.jpg"));
        } else if (name == "Foliage") {
            material = Create("Legacy Shaders/Transparent/Cutout/Diffuse", "Foliage.png");
            material.SetFloat("_Cutoff", 0.42f);
        } else if (name == "Sky") {
            material = Create("UAV Simulator/Sky", "Clouds.png");
        } else if (name == "Bark") {
            material = Create("Mobile/Diffuse", "Bark_color.jpg");
            material.mainTextureScale = new Vector2(1f, 2.4f);
        } else material = Create("Mobile/Diffuse", name + "_color.jpg");
        material.name = name;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Material Create(string shaderName, string texture)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null) throw new IOException("Shader not found: " + shaderName);
        Material material = new Material(shader);
        if (texture != null) {
            Texture2D image = Texture(texture);
            if (image == null) throw new IOException("Texture not found: " + texture);
            material.mainTexture = image;
        }
        return material;
    }

    // Large colour variation times a fine neutral grain hides texture repeats for two cheap samples.
    private static Material Detail(string macro, string detail, Color tint, Vector2 macroScale, Vector2 detailScale)
    {
        Material material = Create("Legacy Shaders/Diffuse Detail", macro);
        material.color = tint;
        material.mainTextureScale = macroScale;
        material.SetTexture("_Detail", Texture(detail));
        material.SetTextureScale("_Detail", detailScale);
        return material;
    }

    // ---- shared helpers ----

    private static bool IsPlaceholder(Material material)
    {
        if (material == null) return true;
        string path = AssetDatabase.GetAssetPath(material);
        if (path == "Assets/Materials/Environment/Clouds.mat") return true;
        if (Path.GetDirectoryName(path).Replace('\\', '/') != "Assets/Materials/Environment") return false;
        foreach (string prefix in Placeholders) if (material.name.StartsWith(prefix) || Path.GetFileName(path).StartsWith(prefix)) return true;
        return false;
    }

    private static bool Assign(Component item, Mesh mesh, params string[] surfaces)
    {
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer == null || !IsPlaceholder(renderer.sharedMaterial)) return false;
        Material[] materials = new Material[surfaces.Length];
        for (int i = 0; i < surfaces.Length; i++) materials[i] = Surface(surfaces[i]);
        renderer.sharedMaterials = materials;
        MeshFilter filter = item.GetComponent<MeshFilter>();
        if (mesh != null && filter != null) filter.sharedMesh = mesh;
        EditorUtility.SetDirty(renderer);
        if (filter != null) EditorUtility.SetDirty(filter);
        PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        if (filter != null) PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
        return true;
    }

    private static void Folder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    // ---- prefabs ----

    private static GameObject Prefab(string name) { return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + name + ".prefab"); }

    private static void UpdatePrefabs()
    {
        GameObject tree = Prefab("Tree");
        if (tree != null)
            foreach (MeshRenderer part in tree.GetComponentsInChildren<MeshRenderer>(true)) {
                if (part.name == "Trunk") Assign(part, null, "Bark");
                else if (part.name == "Canopy")
                    Assign(part, SceneryMeshes.Canopy(part.transform.localScale, part.transform.parent.name == "LOD0" ? 30 : 14), "Foliage");
            }
        GameObject house = Prefab("House");
        if (house != null)
            foreach (MeshRenderer part in house.GetComponentsInChildren<MeshRenderer>(true)) {
                Vector3 size = Vector3.Scale(part.transform.localScale, new Vector3(2f, 1f, 2f));   // scale used in the city
                if (part.name == "House walls") Assign(part, SceneryMeshes.Building(size, SceneryMeshes.Brick, 0, false), "FacadeBrick");
                else if (part.name == "Roof") Assign(part, SceneryMeshes.HipRoof(size), "RoofTiles");
            }
        GameObject light = Prefab("Streetlight");
        if (light != null)
            foreach (MeshRenderer part in light.GetComponentsInChildren<MeshRenderer>(true))
                if (part.name == "Pole" || part.name == "Arm") Assign(part, null, "PostMetal");
        GameObject hangar = Prefab("Hangar");
        if (hangar != null)
            foreach (MeshRenderer part in hangar.GetComponentsInChildren<MeshRenderer>(true))
                Assign(part, SceneryMeshes.Box(part.transform.localScale, new Vector2(3f, 1.5f)), "Corrugated");
        GameObject pad = Prefab("LandingPad");
        if (pad != null) {
            foreach (MeshRenderer part in pad.GetComponentsInChildren<MeshRenderer>(true))
                if (part.name == "Pad collider") Assign(part, SceneryMeshes.RoundPad(part.transform.localScale), "LaunchPad", "Concrete");
            Remove(pad, "Pad marking");                               // the marking is part of the texture now
        }
        GameObject building = Prefab("Building");
        if (building != null) {
            foreach (MeshRenderer part in building.GetComponentsInChildren<MeshRenderer>(true))
                if (part.name == "Facade")
                    Assign(part, SceneryMeshes.Building(part.transform.localScale, SceneryMeshes.Office, 0, true), "FacadeOffice", "Gravel", "Concrete");
            Remove(building, "Front window band"); Remove(building, "Rear window band"); Remove(building, "Distant window light");
            LODGroup group = building.GetComponent<LODGroup>();
            if (group != null) {
                LOD[] levels = group.GetLODs();
                for (int i = 0; i < levels.Length; i++) {
                    List<Renderer> kept = new List<Renderer>();
                    foreach (Renderer renderer in levels[i].renderers) if (renderer != null) kept.Add(renderer);
                    levels[i].renderers = kept.ToArray();
                }
                group.SetLODs(levels);
                EditorUtility.SetDirty(group);
            }
        }
        AssetDatabase.SaveAssets();
    }

    private static void Remove(GameObject prefab, string child)
    {
        foreach (Transform item in prefab.GetComponentsInChildren<Transform>(true))
            if (item != null && item.name == child) Object.DestroyImmediate(item.gameObject, true);
    }

    // ---- scenes ----

    private static int City()
    {
        int changed = 0;
        List<Rect> lots = new List<Rect>();
        Transform world = null;
        foreach (Transform item in Object.FindObjectsOfType<Transform>()) {
            Vector3 size = item.lossyScale, at = item.position;
            switch (item.name) {
                case "Modern City environment": case "ModernCity environment": world = item; break;
                case "City ground collider": changed += Count(Assign(item, null, "CityGrass")); world = world ?? item.parent; break;
                case "North-south road": changed += Count(Assign(item, SceneryMeshes.Road(size, true), "Road", "RoadJunction")); break;
                case "East-west road": changed += Count(Assign(item, SceneryMeshes.Road(size, false), "Road", "RoadJunction")); break;
                case "Road sidewalk":
                    bool alongZ = size.z > size.x;
                    float offset = alongZ ? at.x : at.z;
                    int roadSide = offset - Mathf.Round(offset / 80f) * 80f > 0f ? -1 : 1;
                    changed += Count(Assign(item, SceneryMeshes.Sidewalk(size, alongZ, roadSide), "Sidewalk")); break;
                case "Park": changed += Count(Assign(item, SceneryMeshes.Park(size), "ParkLawn", "Sidewalk")); break;
                case "Bridge deck": changed += Count(Assign(item, SceneryMeshes.Bridge(size), "Road", "Concrete")); break;
                case "Bridge support": changed += Count(Assign(item, SceneryMeshes.Box(size, new Vector2(3f, 1.5f)), "Concrete")); break;
                case "Building": changed += Building(item, lots); break;
                case "House": changed += House(item, lots); break;
            }
        }
        if (GameObject.Find("City paved lots") == null && lots.Count > 0) {
            GameObject paving = new GameObject("City paved lots");
            paving.transform.SetParent(world, false);
            paving.transform.position = new Vector3(0f, 0.03f, 0f);
            paving.AddComponent<MeshFilter>().sharedMesh = SceneryMeshes.Lots(lots);
            paving.AddComponent<MeshRenderer>().sharedMaterial = Surface("Sidewalk");
            paving.isStatic = true;
        }
        foreach (Transform item in Object.FindObjectsOfType<Transform>())
            if (item.name == "Building" && (At(item, -130f, -130f) || At(item, 130f, 130f))) changed += AddLandmark(item, "CityBuilding");
        AddLaunchPad(world, new Vector3(80f, 0.08f, -120f), new Vector3(11f, 0.16f, 11f), "City_3");
        return changed;
    }

    private static int Building(Transform building, List<Rect> lots)
    {
        int changed = 0;
        int seed = Mathf.Abs(Mathf.RoundToInt(building.position.x * 3f + building.position.z * 7f)) / 5;
        foreach (MeshRenderer part in building.GetComponentsInChildren<MeshRenderer>(true)) {
            if (part.name != "Facade") continue;
            Vector3 size = part.transform.lossyScale;
            SceneryMeshes.Facade[] choice = size.y > 35f ?
                new SceneryMeshes.Facade[] { SceneryMeshes.Tower, SceneryMeshes.Glass, SceneryMeshes.Office } :
                new SceneryMeshes.Facade[] { SceneryMeshes.Brick, SceneryMeshes.Stone, SceneryMeshes.Office };
            SceneryMeshes.Facade facade = choice[(seed / 3) % choice.Length];
            // The shared prefab was already updated, so compare with what this instance should show.
            MeshFilter filter = part.GetComponent<MeshFilter>();
            Mesh mesh = SceneryMeshes.Building(size, facade, seed % 3, true);
            bool fromPrefab = part.sharedMaterial == Surface("FacadeOffice") && filter.sharedMesh.name.StartsWith("Building FacadeOffice 6.0x");
            if (!fromPrefab && !IsPlaceholder(part.sharedMaterial)) continue;
            part.sharedMaterials = new Material[] { Surface(facade.material), Surface("Gravel"), Surface("Concrete") };
            filter.sharedMesh = mesh;
            PrefabUtility.RecordPrefabInstancePropertyModifications(part);
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            changed++;
            if (part.transform.parent.name == "LOD0") lots.Add(Lot(building.position, size));
        }
        return changed;
    }

    private static int House(Transform house, List<Rect> lots)
    {
        foreach (MeshRenderer part in house.GetComponentsInChildren<MeshRenderer>(true)) {
            if (part.name != "House walls") continue;
            Vector3 size = part.transform.lossyScale;
            lots.Add(Lot(house.position, size));
            int seed = Mathf.Abs(Mathf.RoundToInt(house.position.x + house.position.z * 3f)) / 5;
            if (seed % 2 == 0 || part.sharedMaterial != Surface("FacadeBrick")) return 0;
            part.sharedMaterial = Surface("FacadeStone");
            MeshFilter filter = part.GetComponent<MeshFilter>();
            filter.sharedMesh = SceneryMeshes.Building(size, SceneryMeshes.Stone, seed % 3, false);
            PrefabUtility.RecordPrefabInstancePropertyModifications(part);
            PrefabUtility.RecordPrefabInstancePropertyModifications(filter);
            return 1;
        }
        return 0;
    }

    private static Rect Lot(Vector3 centre, Vector3 size)
    {
        const float margin = 3.4f;
        return Rect.MinMaxRect(centre.x - size.x * 0.5f - margin, centre.z - size.z * 0.5f - margin,
            centre.x + size.x * 0.5f + margin, centre.z + size.z * 0.5f + margin);
    }

    private static int Airport()
    {
        int changed = 0;
        Transform world = null;
        foreach (Transform item in Object.FindObjectsOfType<Transform>()) {
            Vector3 size = item.lossyScale;
            switch (item.name) {
                case "Airport terrain collider": changed += Count(Assign(item, null, "AirportGrass")); world = item.parent; break;
                case "Runway": changed += Count(Assign(item, SceneryMeshes.Runway(size), "RunwayAsphalt", "PaintWhite")); break;
                case "Parallel taxiway":
                    changed += Count(Assign(item, SceneryMeshes.Taxiway("Parallel taxiway", size, -size.x * 0.5f, size.x * 0.5f,
                        -size.z * 0.5f, size.z * 0.5f, true), "TaxiwayAsphalt", "PaintYellow")); break;
                case "Taxiway connector":                              // stops at the runway and taxiway edges
                    changed += Count(Assign(item, SceneryMeshes.Taxiway("Taxiway connector", size, -19f, 19f,
                        -size.z * 0.5f, size.z * 0.5f, false), "TaxiwayAsphalt", "PaintYellow")); break;
                case "Runway center marking":
                    if (Assign(item, null, "PaintWhite")) changed++;
                    if (Mathf.Abs(item.position.z) > 135f) item.GetComponent<Renderer>().enabled = false;   // runway numbers are here
                    break;
                case "Aircraft parking apron": changed += Count(Assign(item, SceneryMeshes.Apron(size), "Apron")); break;
                case "Control tower with collider": changed += Count(Assign(item, SceneryMeshes.Box(size, new Vector2(4f, 2f)), "Concrete")); break;
                case "Tower cab": changed += Count(Assign(item, SceneryMeshes.Building(size, SceneryMeshes.Glass, 0, true), "FacadeGlass", "Gravel", "Concrete")); break;
            }
        }
        foreach (Transform item in Object.FindObjectsOfType<Transform>())
            if (item.name == "Hangar") changed += AddLandmark(item, "AircraftHangar");
            else if (item.name == "Control tower with collider") changed += AddLandmark(item, "ControlTower");
        AddLaunchPad(world, new Vector3(0f, 0.07f, -177f), new Vector3(14f, 0.14f, 14f), "Airport_3");
        return changed;
    }

    private static bool At(Transform item, float x, float z)
    {
        return Mathf.Abs(item.position.x - x) < 0.1f && Mathf.Abs(item.position.z - z) < 0.1f;
    }

    // Puts the downloaded model over the simple shapes at the same height. The collider stays as it is.
    private static int AddLandmark(Transform item, string model)
    {
        if (item.GetComponent<LandmarkDetail>() != null) return 0;
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/" + model + "/" + model + "_Visual.prefab");
        if (source == null) { Debug.LogWarning("Landmark model not found: " + model); return 0; }
        Renderer[] simple = item.GetComponentsInChildren<Renderer>(true);
        Bounds target = BoundsOf(simple);
        GameObject detail = (GameObject)PrefabUtility.InstantiatePrefab(source);
        detail.name = "Detailed model";
        detail.transform.rotation = item.rotation;
        detail.transform.localScale *= target.size.y / BoundsOf(detail.GetComponentsInChildren<Renderer>()).size.y;
        Bounds fitted = BoundsOf(detail.GetComponentsInChildren<Renderer>());
        detail.transform.position += target.center - fitted.center;
        detail.transform.SetParent(item, true);
        foreach (Transform part in detail.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = true;
        LandmarkDetail landmark = item.gameObject.AddComponent<LandmarkDetail>();
        landmark.detailedModel = detail;
        landmark.simpleShapes = simple;
        landmark.Show(true);
        foreach (Renderer shape in simple) PrefabUtility.RecordPrefabInstancePropertyModifications(shape);
        LODGroup group = item.GetComponent<LODGroup>();
        if (group != null) PrefabUtility.RecordPrefabInstancePropertyModifications(group);
        return 1;
    }

    private static Bounds BoundsOf(Renderer[] renderers)
    {
        Bounds result = renderers[0].bounds;
        foreach (Renderer renderer in renderers) result.Encapsulate(renderer.bounds);
        return result;
    }

    private static int Count(bool changed) { return changed ? 1 : 0; }

    internal static void AddLaunchPad(Transform world, Vector3 position, Vector3 size, string lampMaterial)
    {
        if (Object.FindObjectOfType<LaunchPad>() != null) return;
        GameObject pad = new GameObject("Launch pad");
        pad.transform.SetParent(world, false);
        pad.transform.position = position;
        pad.transform.localScale = size;
        pad.AddComponent<MeshFilter>().sharedMesh = SceneryMeshes.LaunchPad(size);
        pad.AddComponent<MeshRenderer>().sharedMaterials = new Material[] { Surface("LaunchPad"), Surface("Concrete") };
        pad.AddComponent<BoxCollider>().size = Vector3.one;
        pad.AddComponent<LaunchPad>();
        pad.isStatic = true;
        Material lamp = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Environment/" + lampMaterial + ".mat");
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2) {
                GameObject light = GameObject.CreatePrimitive(PrimitiveType.Cube);
                light.name = "Launch pad light";
                Object.DestroyImmediate(light.GetComponent<Collider>());
                light.transform.position = position + new Vector3(x * (size.x * 0.5f - 0.2f), size.y * 0.5f + 0.05f, z * (size.z * 0.5f - 0.2f));
                light.transform.localScale = new Vector3(0.22f, 0.1f, 0.22f);
                light.transform.SetParent(pad.transform, true);         // moves with the pad
                light.GetComponent<Renderer>().sharedMaterial = lamp;
                light.isStatic = true;
            }
    }

    // The sky material draws the clouds, so the flat cloud shapes are switched off (not deleted).
    private static void UpdateSky()
    {
        string current = RenderSettings.skybox == null ? "" : AssetDatabase.GetAssetPath(RenderSettings.skybox);
        if (current != "" && current != "Assets/Materials/Environment/ProceduralSky.mat") return;
        RenderSettings.skybox = Surface("Sky");
        foreach (CloudDrift cloud in Object.FindObjectsOfType<CloudDrift>())
            if (IsPlaceholder(cloud.GetComponent<Renderer>().sharedMaterial)) cloud.gameObject.SetActive(false);
    }

    // Window glow comes from the facade shader now; this list keeps only real lamps.
    private static void RefreshLights()
    {
        EnvironmentWeather weather = Object.FindObjectOfType<EnvironmentWeather>();
        if (weather == null) return;
        List<Renderer> lamps = new List<Renderer>();
        if (weather.emissiveRenderers != null)
            foreach (Renderer renderer in weather.emissiveRenderers) if (renderer != null && !lamps.Contains(renderer)) lamps.Add(renderer);
        foreach (Renderer renderer in Object.FindObjectsOfType<Renderer>())
            if (renderer.name == "Launch pad light" && !lamps.Contains(renderer)) lamps.Add(renderer);
        weather.emissiveRenderers = lamps.ToArray();
        EditorUtility.SetDirty(weather);
    }
}
