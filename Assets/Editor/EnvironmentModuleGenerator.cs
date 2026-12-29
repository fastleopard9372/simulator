using System.IO;
using UnityEditor;
using UnityEngine;

public static class EnvironmentModuleGenerator
{
    private const string Root = "Assets/Prefabs/Environment/";

    public static void Generate()
    {
        Material[] city = EnvironmentTextureGenerator.GetMaterials("City");
        Material[] country = EnvironmentTextureGenerator.GetMaterials("Country");
        Material[] training = EnvironmentTextureGenerator.GetMaterials("Training");
        if (!File.Exists(Root + "Tree.prefab")) Tree(country);
        if (!File.Exists(Root + "Streetlight.prefab")) Streetlight(city);
        if (!File.Exists(Root + "Building.prefab")) Building(city);
        if (!File.Exists(Root + "Gate.prefab")) Gate(training);
        if (!File.Exists(Root + "LandingPad.prefab")) LandingPad(training);
        if (!File.Exists(Root + "Hangar.prefab")) Hangar(city);
        if (!File.Exists(Root + "House.prefab")) House(country);
    }

    public static GameObject Load(string name)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(Root + name + ".prefab");
    }

    private static GameObject Primitive(Transform parent, PrimitiveType type, string name,
        Vector3 position, Vector3 scale, Material material, bool collider)
    {
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static void Save(GameObject root, string name)
    {
        foreach (Transform item in root.GetComponentsInChildren<Transform>()) item.gameObject.isStatic = true;
        PrefabUtility.CreatePrefab(Root + name + ".prefab", root);
        Object.DestroyImmediate(root);
    }

    private static void Tree(Material[] materials)
    {
        GameObject root = new GameObject("Tree");
        CapsuleCollider collider = root.AddComponent<CapsuleCollider>();
        collider.center = new Vector3(0f, 1.4f, 0f);
        collider.height = 2.8f;
        collider.radius = 0.25f;
        LOD[] lods = new LOD[3];
        for (int level = 0; level < 3; level++) {
            GameObject visual = new GameObject("LOD" + level);
            visual.transform.SetParent(root.transform, false);
            Primitive(visual.transform, level == 0 ? PrimitiveType.Cylinder : PrimitiveType.Cube,
                "Trunk", new Vector3(0f, 1.2f, 0f),
                new Vector3(0.3f, level == 0 ? 1.2f : 2.4f, 0.3f), materials[1], false);
            Primitive(visual.transform, level == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube,
                "Canopy", new Vector3(0f, 3.1f, 0f), new Vector3(2.3f, 2.4f, 2.3f), materials[0], false);
            lods[level] = new LOD(level == 0 ? 0.5f : level == 1 ? 0.2f : 0.03f,
                visual.GetComponentsInChildren<Renderer>());
        }
        LODGroup group = root.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.RecalculateBounds();
        Save(root, "Tree");
    }

    private static void Streetlight(Material[] materials)
    {
        GameObject root = new GameObject("Streetlight");
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 2.5f, 0f);
        collider.size = new Vector3(0.3f, 5f, 0.3f);
        Primitive(root.transform, PrimitiveType.Cylinder, "Pole", new Vector3(0f, 2.4f, 0f),
            new Vector3(0.15f, 2.4f, 0.15f), materials[2], false);
        Primitive(root.transform, PrimitiveType.Cube, "Arm", new Vector3(0.5f, 4.8f, 0f),
            new Vector3(1f, 0.12f, 0.12f), materials[2], false);
        Primitive(root.transform, PrimitiveType.Cube, "Lamp emissive", new Vector3(0.95f, 4.72f, 0f),
            new Vector3(0.34f, 0.12f, 0.3f), materials[3], false);
        Save(root, "Streetlight");
    }

    private static void Building(Material[] materials)
    {
        GameObject root = new GameObject("Modular building");
        BoxCollider collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0f, 5f, 0f);
        collider.size = new Vector3(6f, 10f, 6f);
        LOD[] lods = new LOD[3];
        for (int level = 0; level < 3; level++) {
            GameObject visual = new GameObject("LOD" + level);
            visual.transform.SetParent(root.transform, false);
            Primitive(visual.transform, PrimitiveType.Cube, "Facade", new Vector3(0f, 5f, 0f),
                new Vector3(6f, 10f, 6f), materials[1], false);
            if (level == 0)
                for (int floor = 1; floor <= 4; floor++) {
                    Primitive(visual.transform, PrimitiveType.Cube, "Front window band", new Vector3(0f, floor * 2f, 3.02f),
                        new Vector3(4.8f, 0.45f, 0.04f), materials[3], false);
                    Primitive(visual.transform, PrimitiveType.Cube, "Rear window band", new Vector3(0f, floor * 2f, -3.02f),
                        new Vector3(4.8f, 0.45f, 0.04f), materials[3], false);
                }
            else Primitive(visual.transform, PrimitiveType.Cube, "Distant window light",
                new Vector3(0f, 5f, 3.02f), new Vector3(4f, 0.5f, 0.04f), materials[3], false);
            lods[level] = new LOD(level == 0 ? 0.55f : level == 1 ? 0.22f : 0.03f,
                visual.GetComponentsInChildren<Renderer>());
        }
        LODGroup group = root.AddComponent<LODGroup>();
        group.SetLODs(lods);
        group.RecalculateBounds();
        Save(root, "Building");
    }

    private static void Gate(Material[] materials)
    {
        GameObject root = new GameObject("Training gate");
        Primitive(root.transform, PrimitiveType.Cube, "Left post", new Vector3(-2f, 1.6f, 0f),
            new Vector3(0.25f, 3.2f, 0.25f), materials[1], true);
        Primitive(root.transform, PrimitiveType.Cube, "Right post", new Vector3(2f, 1.6f, 0f),
            new Vector3(0.25f, 3.2f, 0.25f), materials[1], true);
        Primitive(root.transform, PrimitiveType.Cube, "Cross bar", new Vector3(0f, 3.2f, 0f),
            new Vector3(4.25f, 0.25f, 0.25f), materials[3], true);
        Save(root, "Gate");
    }

    private static void LandingPad(Material[] materials)
    {
        GameObject root = new GameObject("Landing pad");
        Primitive(root.transform, PrimitiveType.Cylinder, "Pad collider", new Vector3(0f, 0.12f, 0f),
            new Vector3(4f, 0.12f, 4f), materials[2], true);
        Primitive(root.transform, PrimitiveType.Cube, "Pad marking", new Vector3(0f, 0.26f, 0f),
            new Vector3(2.5f, 0.02f, 0.18f), materials[3], false);
        Save(root, "LandingPad");
    }

    private static void Hangar(Material[] materials)
    {
        GameObject root = new GameObject("Hangar");
        Primitive(root.transform, PrimitiveType.Cube, "Hangar walls", new Vector3(0f, 4f, 0f),
            new Vector3(16f, 8f, 12f), materials[1], true);
        GameObject roof = Primitive(root.transform, PrimitiveType.Cube, "Roof", new Vector3(0f, 8.8f, 0f),
            new Vector3(17f, 1.2f, 13f), materials[2], true);
        roof.transform.localRotation = Quaternion.Euler(0f, 0f, 5f);
        Save(root, "Hangar");
    }

    private static void House(Material[] materials)
    {
        GameObject root = new GameObject("House");
        Primitive(root.transform, PrimitiveType.Cube, "House walls", new Vector3(0f, 1.8f, 0f),
            new Vector3(4f, 3.6f, 4f), materials[1], true);
        Primitive(root.transform, PrimitiveType.Cube, "Roof", new Vector3(0f, 3.9f, 0f),
            new Vector3(4.5f, 0.7f, 4.5f), materials[2], true);
        Save(root, "House");
    }
}
