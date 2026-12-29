using System.IO;
using UnityEditor;
using UnityEngine;

public static class ProceduralAircraftTextures
{
    public const int Size = 512;

    public static Material[] Generate(string id, Color main, Color accent, Color dark)
    {
        Color[] palette = { main, accent, dark, new Color(0.35f, 0.8f, 1f) };
        Texture2D albedo = Texture(id, "Albedo", palette);
        Texture2D normal = Texture(id, "Normal", palette);
        Texture2D specular = Texture(id, "Specular", palette);
        Texture2D emission = Texture(id, "Emission", palette);
        Material[] result = new Material[5];
        for (int i = 0; i < 4; i++) {
            string path = "Assets/Materials/" + id + "_" + i + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null) {
                Shader shader = Shader.Find("Standard (Specular setup)");
                if (shader == null) shader = Shader.Find("Standard");
                material = new Material(shader);
                material.name = id + " atlas region " + i;
                material.SetTexture("_MainTex", albedo);
                material.SetTexture("_BumpMap", normal);
                material.SetTexture("_SpecGlossMap", specular);
                material.SetTexture("_EmissionMap", emission);
                Vector2 offset = new Vector2((i % 2) * 0.5f, (i / 2) * 0.5f);
                material.SetTextureScale("_MainTex", Vector2.one * 0.5f);
                material.SetTextureOffset("_MainTex", offset);
                material.SetTextureScale("_BumpMap", Vector2.one * 0.5f);
                material.SetTextureOffset("_BumpMap", offset);
                material.SetTextureScale("_SpecGlossMap", Vector2.one * 0.5f);
                material.SetTextureOffset("_SpecGlossMap", offset);
                material.SetTextureScale("_EmissionMap", Vector2.one * 0.5f);
                material.SetTextureOffset("_EmissionMap", offset);
                material.SetColor("_EmissionColor", i == 3 ? Color.white : Color.black);
                material.EnableKeyword("_NORMALMAP");
                material.EnableKeyword("_SPECGLOSSMAP");
                if (i == 3) material.EnableKeyword("_EMISSION");
                AssetDatabase.CreateAsset(material, path);
            }
            result[i] = material;
        }
        string blurPath = "Assets/Materials/" + id + "_Blur.mat";
        Material blur = AssetDatabase.LoadAssetAtPath<Material>(blurPath);
        if (blur == null) {
            blur = new Material(Shader.Find("Unlit/Transparent"));
            blur.color = new Color(0.7f, 0.8f, 0.9f, 0.2f);
            AssetDatabase.CreateAsset(blur, blurPath);
        }
        result[4] = blur;
        return result;
    }

    private static Texture2D Texture(string id, string kind, Color[] palette)
    {
        string path = "Assets/Textures/" + id + "_" + kind + ".png";
        if (!File.Exists(path)) {
            Texture2D generated = new Texture2D(Size, Size, TextureFormat.ARGB32, false);
            Color[] pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) {
                    int region = (x >= Size / 2 ? 1 : 0) + (y >= Size / 2 ? 2 : 0);
                    bool seam = (x % 64 < 2 || y % 64 < 2);
                    float panel = seam ? 0.74f : 1f;
                    Color color;
                    if (kind == "Albedo") color = palette[region] * panel;
                    else if (kind == "Normal") {
                        float bumpX = seam ? 0.54f : 0.5f;
                        float bumpY = seam ? 0.54f : 0.5f;
                        color = new Color(bumpX, bumpY, 1f, 1f);
                    } else if (kind == "Specular") {
                        float spec = region == 2 ? 0.12f : region == 3 ? 0.75f : 0.35f;
                        color = new Color(spec, spec, spec, 0.45f);
                    } else color = region == 3 ? palette[3] : Color.black;
                    if (kind != "Specular") color.a = 1f;
                    pixels[y * Size + x] = color;
                }
            generated.SetPixels(pixels);
            generated.Apply(false, false);
            File.WriteAllBytes(path, generated.EncodeToPNG());
            Object.DestroyImmediate(generated);
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null) {
                importer.textureType = kind == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = Size;
                importer.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
