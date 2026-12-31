using System.IO;
using UnityEditor;
using UnityEngine;

// Import settings and materials of the world in Assets/World. Only missing files are made; existing files are never replaced,
// so pictures, materials and settings can be changed by hand.
public static class WorldFiles
{
    public const string Root = "Assets/World/";
    public const string FarPicture = Root + "Baked/CityFar.png";
    private const string Done = "World settings done";

    // Name, shader, picture for _MainTex, then pairs of property and picture.
    private static readonly string[][] Materials = {
        new string[] { "CityWalls", "City Walls", "Pictures/CityWalls_color.jpg", "_DataTex", "Pictures/CityWalls_data.jpg" },
        new string[] { "CityGround", "City Ground", "Pictures/CityGround_color.jpg" },
        new string[] { "CityAirfield", "City Ground", "Pictures/Airfield_color.jpg" },
        new string[] { "CityWater", "Water", null },
        new string[] { "CityRoad", "City Ground", "Pictures/CityGround_color.jpg" },
        new string[] { "LampGlow", "Lamp Glow", null },
        new string[] { "CityFar", "City Far", "Baked/CityFar.png" },
        new string[] { "CityFarRoof", "City Far", "Baked/CityFar.png" },
        new string[] { "FarTrees", "Far Trees", null },
        new string[] { "Foliage", "Foliage", "Pictures/Foliage.png" },
        new string[] { "LandNear", "Land", "Pictures/LandNear_color.jpg", "_ReliefTex", "Pictures/LandFar_normal.jpg" },
        new string[] { "LandFar", "Land", "Pictures/LandFar_color.jpg", "_ReliefTex", "Pictures/LandFar_normal.jpg" },
        new string[] { "GroundShadow", "Ground Shadow", null },
        new string[] { "WorldMap2D", "Map", null },
        new string[] { "Sky", null, null },
        new string[] { "LeafShadow", "Leaf Shadow", "Pictures/Foliage.png" }
    };

    public static Material Material(string name) { return AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/" + name + ".mat"); }

    public static void CreateMaterials()
    {
        foreach (string path in Directory.GetFiles(Root + "Pictures")) if (!path.EndsWith(".meta")) SetUpPicture(path.Replace('\\', '/'));
        SetUpPicture(Root + "Map/WorldMap.png");
        if (File.Exists(FarPicture)) SetUpPicture(FarPicture);
        foreach (string[] row in Materials) {
            Material material = Material(row[0]);
            if (material == null) {
                string name = row[1] == null ? "UAV Simulator/Sky" : "UAV Simulator/World/" + row[1];
                Shader shader = Shader.Find(name);
                if (shader == null) { Debug.LogError("Missing shader " + name); continue; }
                material = new Material(shader);
                if (row[0] == "LandNear") material.SetVector("_Area", new Vector4(-5080f, -5080f, 10240f, 0f));
                AssetDatabase.CreateAsset(material, Root + "Materials/" + row[0] + ".mat");
            }
            if (row[2] != null && material.mainTexture == null) material.mainTexture = Picture(row[2]);
            for (int i = 3; i + 1 < row.Length; i += 2)
                if (material.GetTexture(row[i]) == null) material.SetTexture(row[i], Picture(row[i + 1]));
            EditorUtility.SetDirty(material);
        }
        AssetDatabase.SaveAssets();
    }

    private static Texture2D Picture(string path) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Root + path); }

    // Runs once for each picture; later changes in the Inspector stay.
    public static void SetUpPicture(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null || importer.userData == Done) return;
        string name = Path.GetFileNameWithoutExtension(path);
        importer.textureType = TextureImporterType.Default;
        importer.maxTextureSize = 4096;
        importer.mipmapEnabled = true;
        importer.wrapMode = name == "LandDetail" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = name.Contains("Ground") || name.Contains("Airfield") ? 6 : name.Contains("Walls") ? 3 : name.StartsWith("Land") ? 2 : 1;
        importer.alphaSource = name == "Foliage" || name == "LandDetail" || name == "FarWalls" || name == "CityFar" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        importer.alphaIsTransparency = name == "Foliage";
        if (name.StartsWith("Sky")) {
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
        }
        if (name == "WorldMap") {                       // read by the program, one pixel for each block of 80 x 80 m
            importer.isReadable = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
        importer.userData = Done;
        importer.SaveAndReimport();
    }

    public static void SetUpModel(string path)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null || importer.userData == Done) return;
        importer.importMaterials = true;
        importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
        importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.importBlendShapes = false;
        importer.importTangents = ModelImporterTangents.None;
        importer.isReadable = true;                     // the baker reads the meshes; the app only contains the baked ones
        importer.userData = Done;
        importer.SaveAndReimport();
    }
}
