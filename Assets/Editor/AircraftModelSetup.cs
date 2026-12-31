using System.IO;
using UnityEditor;
using UnityEngine;
using UAVSimulator.AnimationSystem;
using UAVSimulator.FlightPhysics;

// Puts the Blender aircraft models into the flyable prefabs: materials, propellers, control surfaces and lights.
// Prefabs that already contain a "Model" child and materials that already exist are left alone,
// so changes made by hand are kept. "Rebuild Selected Aircraft Model" takes over a changed Blender model.
public static class AircraftModelSetup
{
    private const string Models = "Assets/Models/Aircraft/";
    private const string Materials = "Assets/Materials/Aircraft/";
    private const string Textures = "Assets/Textures/Aircraft/";
    private const string Prefabs = "Assets/Resources/Aircraft/";
    // The first model belongs to the first prefab, and so on. For a new aircraft add one name to each list.
    private static readonly string[] ModelNames = { "Drone", "Survey", "VTOL" };
    private static readonly string[] PrefabNames = { "D01_CameraDrone", "A01_SurveyAircraft", "A04_VtolAircraft" };

    [MenuItem("UAV Simulator/Set Up Aircraft Models")]
    public static void Apply()
    {
        PrepareMaterials();
        for (int i = 0; i < ModelNames.Length; i++) {
            string path = Prefabs + PrefabNames[i] + ".prefab";
            GameObject prefab = LoadPrefab(path);
            if (prefab == null) continue;
            if (prefab.transform.Find("Model") != null) Debug.Log("Kept existing aircraft model in " + path);
            else BuildPrefab(ModelNames[i], prefab, path);
        }
        AssetDatabase.SaveAssets();
    }

    // Needed after parts were moved, added, removed or renamed in Blender. Reshaped parts update without it.
    [MenuItem("UAV Simulator/Rebuild Selected Aircraft Model")]
    public static void RebuildSelected()
    {
        const string title = "Rebuild aircraft model";
        string path = AssetDatabase.GetAssetPath(Selection.activeObject);
        int index = path.StartsWith(Prefabs) ? System.Array.IndexOf(PrefabNames, Path.GetFileNameWithoutExtension(path)) : -1;
        if (index < 0) {
            EditorUtility.DisplayDialog(title, "First select one of these prefabs in " + Prefabs + ":\n" + string.Join("\n", PrefabNames), "OK");
            return;
        }
        if (EditorUtility.DisplayDialog(title, "Replace the Model part of " + PrefabNames[index] + " with " + ModelNames[index] +
            ".fbx?\n\nChanges made by hand inside Model are lost. Everything else in the prefab is kept.", "Rebuild", "Cancel")) Rebuild(index);
    }

    public static void Rebuild(int index)
    {
        PrepareMaterials();
        string path = Prefabs + PrefabNames[index] + ".prefab";
        GameObject prefab = LoadPrefab(path);
        if (prefab != null) BuildPrefab(ModelNames[index], prefab, path);
        AssetDatabase.SaveAssets();
    }

    private static void PrepareMaterials()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials/Aircraft")) AssetDatabase.CreateFolder("Assets/Materials", "Aircraft");
        ConfigureTextures();
        CreateMaterials();
    }

    // ---- materials ----

    private static void CreateMaterials()
    {
        foreach (string craft in ModelNames) {
            if (!File.Exists(Textures + craft + "_Paint.png")) continue;      // it uses the paint of another aircraft
            // Dark parts are already dark in the picture, so their colour here is light.
            Painted(craft + " Shell", craft, craft == "Drone" ? new Color(0.72f, 0.73f, 0.725f) : craft == "Survey" ? new Color(0.86f, 0.87f, 0.87f) : new Color(0.80f, 0.81f, 0.82f));
            Painted(craft + " Frame", craft, new Color(0.60f, 0.61f, 0.64f));
            Painted(craft + " Accent", craft, craft == "Survey" ? new Color(0.95f, 0.25f, 0.08f) : new Color(1f, 0.42f, 0.08f));
            Painted(craft + " Details", craft, Color.white);               // metal, carbon, rubber, propellers
        }
        // Carbon, metal and rubber are spare materials for parts that you add in Blender.
        Plain("Aircraft Carbon", new Color(0.50f, 0.51f, 0.53f), 0f, 0.62f, "Aircraft_Carbon.png");
        Plain("Aircraft Metal", new Color(0.60f, 0.62f, 0.65f), 0.9f, 0.72f, null);
        Plain("Aircraft Glass", new Color(0.03f, 0.04f, 0.055f), 0.25f, 0.93f, null);
        Plain("Aircraft Rubber", new Color(0.07f, 0.07f, 0.075f), 0f, 0.2f, null);
        Glow("Light Red", new Color(1f, 0.10f, 0.06f));
        Glow("Light Green", new Color(0.10f, 1f, 0.35f));
        Glow("Light White", Color.white);
        if (Missing("Propeller Blur")) {
            Material blur = new Material(Shader.Find("Legacy Shaders/Transparent/Diffuse"));
            blur.mainTexture = Texture("Propeller_Blur.png");
            blur.color = new Color(1f, 1f, 1f, 0f);
            Save(blur, "Propeller Blur");
        }
    }

    // All painted materials of an aircraft share three pictures: colour, fine relief, and surface
    // (red = metal, green = shadow in corners, alpha = smoothness). The colour in the Inspector tints them.
    private static void Painted(string name, string craft, Color colour)
    {
        if (!Missing(name)) return;
        Material material = Standard(colour, 0f, 0.5f);
        material.mainTexture = Texture(craft + "_Paint.png");
        material.SetTexture("_BumpMap", Texture(craft + "_Paint_normal.png"));
        material.EnableKeyword("_NORMALMAP");
        Texture2D surface = Texture(craft + "_Paint_surface.png");
        material.SetTexture("_MetallicGlossMap", surface);
        material.EnableKeyword("_METALLICGLOSSMAP");
        material.SetFloat("_GlossMapScale", 1f);
        material.SetTexture("_OcclusionMap", surface);
        Save(material, name);
    }

    private static void Plain(string name, Color colour, float metallic, float smoothness, string texture)
    {
        if (!Missing(name)) return;
        Material material = Standard(colour, metallic, smoothness);
        if (texture != null) material.mainTexture = Texture(texture);
        Save(material, name);
    }

    private static void Glow(string name, Color colour)
    {
        if (!Missing(name)) return;
        Material material = Standard(colour * 0.5f, 0f, 0.6f);
        material.SetColor("_EmissionColor", colour);
        material.EnableKeyword("_EMISSION");
        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        Save(material, name);
    }

    private static Material Standard(Color colour, float metallic, float smoothness)
    {
        Material material = new Material(Shader.Find("Standard"));
        material.color = colour;
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Glossiness", smoothness);
        return material;
    }

    private static bool Missing(string name) { return AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat") == null; }
    private static void Save(Material material, string name) { AssetDatabase.CreateAsset(material, Materials + name + ".mat"); }

    private static Texture2D Texture(string file)
    {
        Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + file);
        if (texture == null) throw new IOException("Missing aircraft texture: " + Textures + file);
        return texture;
    }

    // ---- import settings ----

    private static void ConfigureTextures()
    {
        foreach (string file in Directory.GetFiles(Textures, "*.png")) {
            TextureImporter importer = AssetImporter.GetAtPath(file.Replace('\\', '/')) as TextureImporter;
            if (importer == null || importer.userData == SceneryMaterials.SettingsDone) continue;      // keeps settings changed by hand
            importer.userData = SceneryMaterials.SettingsDone;
            importer.textureType = file.Contains("_normal") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.alphaIsTransparency = file.Contains("Blur"); importer.anisoLevel = 4;
            importer.wrapMode = file.Contains("Carbon") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048; importer.mipmapEnabled = true;
            bool surface = file.Contains("_surface");
            if (surface) importer.sRGBTexture = false;
            if (surface || file.Contains("_normal")) {                     // saves memory on the phone
                TextureImporterPlatformSettings phone = new TextureImporterPlatformSettings();
                phone.name = "Android"; phone.overridden = true; phone.maxTextureSize = 1024;
                importer.SetPlatformTextureSettings(phone);
            }
            importer.SaveAndReimport();
        }
    }

    // Material names are only needed while the prefab is built. Leaving them off afterwards
    // stops Unity from creating plain duplicate materials next to the model.
    private static void ConfigureModel(string path, bool materialNames)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) throw new IOException("Missing aircraft model: " + path);
        importer.userData = SceneryMaterials.SettingsDone;
        importer.importMaterials = materialNames;
        importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
        importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.isReadable = materialNames;                       // the size of the propellers is measured
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.SaveAndReimport();
    }

    // ---- prefabs ----

    // The flight prefab, or a copy of the generated one in Assets/Prefabs when it does not exist yet.
    private static GameObject LoadPrefab(string path)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) return prefab;
        string source = "Assets/Prefabs/" + Path.GetFileName(path);
        if (!File.Exists(source)) { Debug.LogError("Missing " + path + ". Run UAV Simulator > Generate Aircraft Assets first."); return null; }
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Aircraft")) AssetDatabase.CreateFolder("Assets/Resources", "Aircraft");
        AssetDatabase.CopyAsset(source, path);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    private static void BuildPrefab(string model, GameObject prefab, string path)
    {
        string modelPath = Models + model + ".fbx";
        ConfigureModel(modelPath, true);
        GameObject craft = (GameObject)Object.Instantiate(prefab);
        craft.name = prefab.name;
        craft.transform.position = Vector3.zero;                   // the measurements below expect it here
        craft.transform.rotation = Quaternion.identity;
        // The generated placeholder shapes, or the previous model, are replaced.
        LODGroup group = craft.GetComponent<LODGroup>();
        if (group != null) Object.DestroyImmediate(group);
        for (int i = craft.transform.childCount - 1; i >= 0; i--)
            if (craft.transform.GetChild(i).name.StartsWith("LOD") || craft.transform.GetChild(i).name == "Model")
                Object.DestroyImmediate(craft.transform.GetChild(i).gameObject);

        GameObject visual = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
        visual.name = "Model";
        visual.transform.SetParent(craft.transform, false);
        Animator animator = visual.GetComponent<Animator>();
        if (animator != null) Object.DestroyImmediate(animator);
        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>()) AssignMaterials(renderer);
        // Stand the model on the bottom of the physics collider.
        BoxCollider body = craft.GetComponent<BoxCollider>();
        float lowest = float.MaxValue;
        foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>()) lowest = Mathf.Min(lowest, renderer.bounds.min.y);
        visual.transform.localPosition += Vector3.up * (body.center.y - body.size.y * 0.5f - lowest);
        AircraftVisualRig rig = craft.GetComponent<AircraftVisualRig>();
        foreach (Transform part in visual.GetComponentsInChildren<Transform>()) AddMotion(part, rig);
        AddCameraPoints(craft.transform, visual);
        if (!(rig.aircraft is MultirotorSimulation) && body.sharedMaterial == null) body.sharedMaterial = Wheels();
        PrefabUtility.ReplacePrefab(craft, prefab, ReplacePrefabOptions.ReplaceNameBased);
        Object.DestroyImmediate(craft);
        ConfigureModel(modelPath, false);
        Debug.Log("Aircraft model set up: " + path);
    }

    // Lets aeroplanes roll. Without it the body collider scrapes the ground and the engine cannot move it.
    private static PhysicMaterial Wheels()
    {
        const string path = Materials + "Aircraft Wheels.physicMaterial";
        PhysicMaterial wheels = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(path);
        if (wheels != null) return wheels;
        wheels = new PhysicMaterial("Aircraft Wheels");
        wheels.dynamicFriction = 0.06f;
        wheels.staticFriction = 0.06f;
        wheels.bounciness = 0f;
        wheels.frictionCombine = PhysicMaterialCombine.Minimum;
        wheels.bounceCombine = PhysicMaterialCombine.Minimum;
        AssetDatabase.CreateAsset(wheels, path);
        return wheels;
    }

    // Where the FPV and Belly cameras sit. Move or turn these two objects in the prefab to change the view.
    private static void AddCameraPoints(Transform craft, GameObject visual)
    {
        Vector3 nose = new Vector3(0f, 0.22f, 0f), belly = new Vector3(0f, -0.2f, 0f);
        float propeller = 0f;
        foreach (Renderer part in visual.GetComponentsInChildren<Renderer>()) {
            if (part.name == "Body") nose.z = Mathf.Max(nose.z, part.bounds.max.z + 0.1f);
            if (part.name == "Propeller Nose") { nose.z = Mathf.Max(nose.z, part.bounds.max.z + 0.3f); propeller = part.bounds.min.z; }      // clear of the spinner
            if (part.name == "Camera") belly = new Vector3(0f, part.bounds.min.y - 0.03f, part.bounds.center.z);
        }
        if (propeller > 0f) belly = new Vector3(0f, -0.26f, propeller - 0.09f);      // between the nose wheel and the propeller, so no wheel is in the picture
        AddPoint(craft, "FPV view", nose, 0f);
        AddPoint(craft, "Belly view", belly, 5f);
    }

    private static void AddPoint(Transform craft, string name, Vector3 position, float down)
    {
        if (craft.Find(name) != null) return;                      // it may have been moved by hand
        Transform point = new GameObject(name).transform;
        point.SetParent(craft, false);
        point.localPosition = position;
        point.localRotation = Quaternion.Euler(down, 0f, 0f);
    }

    // Material slots in the model are matched by name to the files in Assets/Materials/Aircraft.
    private static void AssignMaterials(Renderer renderer)
    {
        Material[] slots = renderer.sharedMaterials;
        for (int i = 0; i < slots.Length; i++) {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(Materials + slots[i].name + ".mat");
            if (material == null) Debug.LogError("No aircraft material named " + slots[i].name);
            else slots[i] = material;
        }
        renderer.sharedMaterials = slots;
    }

    private static void AddMotion(Transform part, AircraftVisualRig rig)
    {
        string name = part.name;
        if (name.Contains("Propeller")) {
            bool upright = name.StartsWith("Lift") || rig.aircraft is MultirotorSimulation;
            Vector3 axis = upright ? Vector3.up : Vector3.forward;
            // The blade twist in the model decides which way each propeller turns.
            bool clockwise = name.EndsWith("Front Left") || name.EndsWith("Rear Right");
            Motion(part, rig, AircraftMotion.Rotor, axis, upright && clockwise ? 1f : -1f, 0f, upright ? 1700f : 2200f);
            AddBlur(part, rig, axis);
        }
        else if (name == "Aileron Left") Motion(part, rig, AircraftMotion.AileronLeft, Vector3.right, -1f, 20f, 0f);
        else if (name == "Aileron Right") Motion(part, rig, AircraftMotion.AileronRight, Vector3.right, -1f, 20f, 0f);
        else if (name == "Elevator") Motion(part, rig, AircraftMotion.Elevator, Vector3.right, 1f, 20f, 0f);
        else if (name.StartsWith("Rudder")) Motion(part, rig, AircraftMotion.Rudder, Vector3.up, -1f, 22f, 0f);
        else if (name == "Camera") Motion(part, rig, AircraftMotion.Gimbal, Vector3.right, 1f, 40f, 0f);
        else if (name.StartsWith("Strobe")) {
            Motion(part, rig, AircraftMotion.Strobe, Vector3.up, 1f, 0f, 0f).blinkPhase = name.EndsWith("Bottom") ? 0.6f : 0f;
            AddGlow(part, 0.9f);
        }
        else if (name.StartsWith("Light")) {
            Motion(part, rig, AircraftMotion.NavigationLight, Vector3.up, 1f, 0f, 0f);
            AddGlow(part, 0.32f);
        }
    }

    // Soft shine around a lamp. Its colour is that of the lamp: material "Light Red" uses "Glow Red".
    private static void AddGlow(Transform lamp, float size)
    {
        string colour = lamp.GetComponent<Renderer>().sharedMaterial.name.Replace("Light ", "");
        GameObject glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
        glow.name = "Glow";
        Object.DestroyImmediate(glow.GetComponent<Collider>());
        glow.transform.SetParent(lamp, false);
        glow.transform.localScale = Vector3.one * size;
        MeshRenderer renderer = glow.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = EffectsBuilder.Glow("Glow " + colour, colour == "Red" ? new Color(1f, 0.16f, 0.10f) : colour == "Green" ? new Color(0.12f, 1f, 0.35f) : Color.white);
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private static AircraftMovingPart Motion(Transform part, AircraftVisualRig rig, AircraftMotion motion, Vector3 axis, float direction, float maxAngle, float speed)
    {
        AircraftMovingPart moving = part.gameObject.AddComponent<AircraftMovingPart>();
        moving.rig = rig; moving.motion = motion; moving.axis = axis;
        moving.direction = direction; moving.maxAngle = maxAngle; moving.speed = speed;
        return moving;
    }

    // A faint disc that fades in when the propeller spins fast.
    private static void AddBlur(Transform propeller, AircraftVisualRig rig, Vector3 axis)
    {
        float radius = 0f;
        foreach (Vector3 point in propeller.GetComponent<MeshFilter>().sharedMesh.vertices)
            radius = Mathf.Max(radius, Vector3.ProjectOnPlane(point, axis).magnitude);
        GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Quad);
        disc.name = propeller.name + " blur";
        Object.DestroyImmediate(disc.GetComponent<Collider>());
        disc.transform.SetParent(propeller.parent, false);
        disc.transform.localPosition = propeller.localPosition;
        disc.transform.localRotation = Quaternion.FromToRotation(Vector3.back, axis);
        disc.transform.localScale = Vector3.one * radius * 2f;
        disc.GetComponent<MeshFilter>().sharedMesh = DiscMesh();
        MeshRenderer renderer = disc.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Materials + "Propeller Blur.mat");
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Motion(disc.transform, rig, AircraftMotion.RotorBlur, axis, 1f, 0f, 0f);
    }

    // Quad that is visible from both sides.
    private static Mesh DiscMesh()
    {
        const string path = Models + "Propeller Blur.asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh != null) return mesh;
        mesh = new Mesh();
        Vector3 a = new Vector3(-0.5f, -0.5f), b = new Vector3(-0.5f, 0.5f), c = new Vector3(0.5f, 0.5f), d = new Vector3(0.5f, -0.5f);
        mesh.vertices = new Vector3[] { a, b, c, d, a, b, c, d };
        mesh.uv = new Vector2[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right, Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        mesh.normals = new Vector3[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
        mesh.triangles = new int[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6 };
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}

// Without this, Unity would put a folder of plain, unused materials next to each new aircraft model.
public sealed class AircraftModelImport : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Models/Aircraft/") || assetImporter.userData != "") return;
        assetImporter.userData = SceneryMaterials.SettingsDone;
        ((ModelImporter)assetImporter).importMaterials = false;
    }
}
