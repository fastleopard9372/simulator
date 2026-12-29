using System.IO;
using UnityEditor;
using UnityEngine;

public static class EnvironmentTextureGenerator
{
    public const int Size = 512;
    public static Material[] GetMaterials(string theme)
    {
        Color[] colors = Palette(theme);
        Texture2D atlas = GetTexture(theme, false, colors);
        Texture2D emission = GetTexture(theme, true, colors);
        Material[] materials = new Material[4];
        for (int i = 0; i < 4; i++) {
            string path = "Assets/Materials/Environment/" + theme + "_" + i + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) {
                if (File.Exists(path)) throw new IOException("Existing non-material asset at " + path);
                Shader shader = Shader.Find(i == 3 ? "Standard" : "Mobile/Diffuse");
                if (shader == null) shader = Shader.Find("Diffuse");
                material = new Material(shader);
                material.name = theme + " region " + i;
                material.mainTexture = atlas;
                Vector2 offset = new Vector2((i % 2) * 0.5f, (i / 2) * 0.5f);
                material.mainTextureScale = Vector2.one * 0.5f;
                material.mainTextureOffset = offset;
                if (i == 3) {
                    material.SetTexture("_EmissionMap", emission);
                    material.SetTextureScale("_EmissionMap", Vector2.one * 0.5f);
                    material.SetTextureOffset("_EmissionMap", offset);
                    material.SetColor("_EmissionColor", Color.white);
                    material.EnableKeyword("_EMISSION");
                }
                AssetDatabase.CreateAsset(material, path);
            }
            materials[i] = material;
        }
        return materials;
    }

    public static Material GetCloudMaterial()
    {
        string path = "Assets/Materials/Environment/Clouds.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        if (File.Exists(path)) throw new IOException("Existing non-material asset at " + path);
        material = new Material(Shader.Find("Unlit/Transparent"));
        material.color = new Color(1f, 1f, 1f, 0.55f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    public static Material GetWaterMaterial()
    {
        string path = "Assets/Materials/Environment/CountryWater.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        if (File.Exists(path)) throw new IOException("Existing non-material asset at " + path);
        Texture2D atlas = GetTexture("Country", false, Palette("Country"));
        Shader shader = Shader.Find("Mobile/Diffuse");
        if (shader == null) shader = Shader.Find("Diffuse");
        material = new Material(shader);
        material.mainTexture = atlas;
        material.mainTextureScale = Vector2.one * 0.5f;
        material.mainTextureOffset = new Vector2(0.5f, 0.5f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    public static Material GetSkybox()
    {
        string path = "Assets/Materials/Environment/ProceduralSky.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        if (File.Exists(path)) throw new IOException("Existing non-material asset at " + path);
        Shader shader = Shader.Find("Skybox/Procedural");
        if (shader == null) return null;
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Color[] Palette(string theme)
    {
        if (theme == "City") return new Color[] {
            new Color(0.31f,0.42f,0.33f),new Color(0.56f,0.62f,0.67f),
            new Color(0.17f,0.2f,0.23f),new Color(0.87f,0.78f,0.55f)
        };
        if (theme == "Airport") return new Color[] {
            new Color(0.34f,0.46f,0.27f),new Color(0.74f,0.78f,0.77f),
            new Color(0.19f,0.2f,0.22f),new Color(1f,0.8f,0.38f)
        };
        if (theme == "Country") return new Color[] {
            new Color(0.32f,0.5f,0.27f),new Color(0.58f,0.41f,0.26f),
            new Color(0.43f,0.36f,0.27f),new Color(0.28f,0.56f,0.72f)
        };
        return new Color[] {
            new Color(0.35f,0.48f,0.29f),new Color(0.26f,0.49f,0.69f),
            new Color(0.21f,0.23f,0.26f),new Color(1f,0.71f,0.17f)
        };
    }

    private static Texture2D GetTexture(string theme, bool glow, Color[] colors)
    {
        string path = "Assets/Textures/Environment/" + theme + (glow ? "_Emission.png" : "_Atlas.png");
        if (!File.Exists(path)) {
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.ARGB32, false);
            Color[] pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) {
                    int region = (x >= Size / 2 ? 1 : 0) + (y >= Size / 2 ? 2 : 0);
                    bool seam = x % 32 == 0 || y % 32 == 0;
                    Color color = glow ? region == 3 ? colors[3] : Color.black :
                        colors[region] * (seam ? 0.75f : 1f);
                    color.a = 1f;
                    pixels[y * Size + x] = color;
                }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null) {
                importer.mipmapEnabled = true;
                importer.maxTextureSize = Size;
                importer.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
