using UnityEditor;
using UnityEngine;
using System.IO;

public static class EnvironmentMeshBuilder
{
    private const string Folder = "Assets/Models/Environment/Generated/";

    public static Mesh Terrain()
    {
        string path = Folder + "CountrysideTerrain.asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        if (File.Exists(path)) throw new IOException("Existing non-mesh asset at " + path);
        const int cells = 64;
        const float size = 320f;
        Vector3[] vertices = new Vector3[(cells + 1) * (cells + 1)];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[cells * cells * 6];
        for (int z = 0; z <= cells; z++)
            for (int x = 0; x <= cells; x++) {
                float px = x * size / cells - size * 0.5f;
                float pz = z * size / cells - size * 0.5f;
                int index = z * (cells + 1) + x;
                vertices[index] = new Vector3(px, Height(px, pz), pz);
                uv[index] = new Vector2(x / (float)cells, z / (float)cells);
            }
        int cursor = 0;
        for (int z = 0; z < cells; z++)
            for (int x = 0; x < cells; x++) {
                int a = z * (cells + 1) + x;
                int b = a + 1;
                int c = a + cells + 1;
                int d = c + 1;
                triangles[cursor++] = a; triangles[cursor++] = c; triangles[cursor++] = b;
                triangles[cursor++] = b; triangles[cursor++] = c; triangles[cursor++] = d;
            }
        Mesh mesh = new Mesh();
        mesh.name = "Countryside UV terrain";
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    public static float Height(float x, float z)
    {
        float noise = Mathf.PerlinNoise((x + 330f) * 0.018f, (z + 240f) * 0.018f) * 3f;
        float mountainA = 27f * Mathf.Exp(-((x + 120f) * (x + 120f) + (z - 90f) * (z - 90f)) / 2800f);
        float mountainB = 20f * Mathf.Exp(-((x - 115f) * (x - 115f) + (z + 105f) * (z + 105f)) / 3300f);
        float baseHeight = 1f + noise + mountainA + mountainB;
        float riverDistance = Mathf.Abs(x - 20f * Mathf.Sin(z * 0.02f));
        if (riverDistance < 10f) baseHeight = Mathf.Lerp(0.05f, baseHeight,
            Mathf.Clamp01((riverDistance - 5f) / 5f));
        float lakeDistance = Vector2.Distance(new Vector2(x, z), new Vector2(80f, -65f));
        if (lakeDistance < 24f) baseHeight = Mathf.Lerp(0.05f, baseHeight,
            Mathf.Clamp01((lakeDistance - 17f) / 7f));
        return baseHeight;
    }

    public static Mesh Strip(bool river)
    {
        string path = Folder + (river ? "River.asset" : "CountryRoad.asset");
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        if (File.Exists(path)) throw new IOException("Existing non-mesh asset at " + path);
        const int segments = 64;
        Vector3[] vertices = new Vector3[(segments + 1) * 2];
        Vector2[] uv = new Vector2[vertices.Length];
        int[] triangles = new int[segments * 6];
        for (int i = 0; i <= segments; i++) {
            float z = i * 300f / segments - 150f;
            float center = river ? 20f * Mathf.Sin(z * 0.02f) : -55f;
            float width = river ? 12f : 5f;
            for (int side = 0; side < 2; side++) {
                float x = center + (side == 0 ? -width * 0.5f : width * 0.5f);
                float y = river ? 0.12f : Height(x, z) + 0.08f;
                vertices[i * 2 + side] = new Vector3(x, y, z);
                uv[i * 2 + side] = new Vector2(side, i / (float)segments);
            }
        }
        for (int i = 0; i < segments; i++) {
            int a = i * 2;
            int c = a + 2;
            triangles[i * 6] = a; triangles[i * 6 + 1] = c; triangles[i * 6 + 2] = a + 1;
            triangles[i * 6 + 3] = a + 1; triangles[i * 6 + 4] = c;
            triangles[i * 6 + 5] = c + 1;
        }
        Mesh mesh = new Mesh();
        mesh.name = river ? "River water strip" : "Conforming country road";
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }
}
