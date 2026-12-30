using System.IO;
using UnityEditor;
using UnityEngine;

public static class LicensedModelPreviewGenerator
{
    private static readonly string[] Names = {
        "CameraDrone", "SurveyDrone", "VtolDrone", "AircraftHangar", "CityBuilding", "ControlTower"
    };

    [MenuItem("UAV Simulator/Generate Licensed Model Previews")]
    public static void Generate()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder("Assets/Resources/VisualUpgrades"))
            AssetDatabase.CreateFolder("Assets/Resources", "VisualUpgrades");
        foreach (string name in Names) {
            string folder = "Assets/ThirdParty/" + name + "/";
            string prefabPath = folder + name + "_Visual.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null || File.Exists(prefabPath)) {
                CopyForRuntime(name, prefabPath);
                continue;
            }
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(folder + name + ".fbx");
            if (source == null) { Debug.LogWarning("Missing licensed model: " + name); continue; }
            string textureFolder = name == "CityBuilding" || name == "ControlTower" ?
                folder + name + ".fbm/" : folder + "Textures/";
            Texture2D diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(textureFolder + "diffuse.png");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(textureFolder + "normal.png");
            if (diffuse == null) { Debug.LogWarning("Missing licensed model texture: " + name); continue; }
            string materialPath = folder + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null) {
                if (File.Exists(materialPath)) { Debug.LogWarning("Existing non-material: " + materialPath); continue; }
                material = new Material(Shader.Find("Standard"));
                material.name = name + " surface";
                material.mainTexture = diffuse;
                if (normal != null) {
                    string normalPath = AssetDatabase.GetAssetPath(normal);
                    TextureImporter importer = AssetImporter.GetAtPath(normalPath) as TextureImporter;
                    if (importer != null && importer.textureType != TextureImporterType.NormalMap) {
                        importer.textureType = TextureImporterType.NormalMap;
                        AssetDatabase.ImportAsset(normalPath);
                        normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
                    }
                    material.SetTexture("_BumpMap", normal);
                    material.EnableKeyword("_NORMALMAP");
                }
                Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "Textures/metallic_smoothness.png");
                if (mask != null) {
                    material.SetTexture("_MetallicGlossMap", mask);
                    material.EnableKeyword("_METALLICGLOSSMAP");
                }
                AssetDatabase.CreateAsset(material, materialPath);
            }
            GameObject root = new GameObject(name + " visual preview");
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.transform.SetParent(root.transform, false);
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;
            PrefabUtility.CreatePrefab(prefabPath, root);
            Object.DestroyImmediate(root);
            CopyForRuntime(name, prefabPath);
            Debug.Log("Created licensed model preview: " + prefabPath);
        }
        AssetDatabase.SaveAssets();
    }

    private static void CopyForRuntime(string name, string prefabPath)
    {
        string runtimePath = "Assets/Resources/VisualUpgrades/" + name + ".prefab";
        if (!File.Exists(runtimePath)) AssetDatabase.CopyAsset(prefabPath, runtimePath);
    }
}
