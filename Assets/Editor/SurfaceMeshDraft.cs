using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Collects faces in metres and writes them as a mesh for an object of the given world scale,
// so textures keep their real size on stretched boxes and existing colliders stay as they are.
public sealed class SurfaceMeshDraft
{
    private const string Container = "Assets/Models/Environment/Surfaces/SceneryMeshes.asset";
    private readonly Vector3 scale;
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector3> normals = new List<Vector3>();
    private readonly List<Vector4> tangents = new List<Vector4>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly List<int>[] triangles;

    public SurfaceMeshDraft(Vector3 worldScale, int submeshes)
    {
        scale = worldScale;
        triangles = new List<int>[submeshes];
        for (int i = 0; i < submeshes; i++) triangles[i] = new List<int>();
    }

    // Corners run clockwise when seen from the visible side.
    public void Quad(int submesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
    {
        Face(submesh, new Vector3[] { a, b, c, d }, new Vector2[] { ua, ub, uc, ud }, Vector3.zero);
    }

    public void Face(int submesh, Vector3[] corners, Vector2[] uv, Vector3 forcedNormal)
    {
        Vector3 e1 = corners[1] - corners[0], e2 = corners[corners.Length - 1] - corners[0];
        Vector3 normal = forcedNormal == Vector3.zero ? Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]).normalized : forcedNormal;
        Vector2 d1 = uv[1] - uv[0], d2 = uv[uv.Length - 1] - uv[0];
        float det = d1.x * d2.y - d2.x * d1.y;
        Vector3 tangent = Vector3.right, bitangent = Vector3.forward;
        if (Mathf.Abs(det) > 1e-9f) {
            tangent = ((e1 * d2.y - e2 * d1.y) / det).normalized;
            bitangent = (e2 * d1.x - e1 * d2.x) / det;
        }
        float hand = Vector3.Dot(Vector3.Cross(normal, tangent), bitangent) < 0f ? -1f : 1f;
        Vector3 localNormal = Vector3.Scale(normal, scale).normalized;
        Vector3 localTangent = Divide(tangent).normalized;
        int first = vertices.Count;
        for (int i = 0; i < corners.Length; i++) {
            vertices.Add(Divide(corners[i])); normals.Add(localNormal); uvs.Add(uv[i]);
            tangents.Add(new Vector4(localTangent.x, localTangent.y, localTangent.z, hand));
        }
        for (int i = 2; i < corners.Length; i++) {
            triangles[submesh].Add(first); triangles[submesh].Add(first + i - 1); triangles[submesh].Add(first + i);
        }
    }

    // Horizontal rectangle facing up. The texture repeats every tile metres.
    public void Top(int submesh, float x0, float x1, float z0, float z1, float y, Vector2 tile)
    {
        Top(submesh, x0, x1, z0, z1, y, new Rect(x0 / tile.x, z0 / tile.y, (x1 - x0) / tile.x, (z1 - z0) / tile.y));
    }

    public void Top(int submesh, float x0, float x1, float z0, float z1, float y, Rect uv)
    {
        Quad(submesh, new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0),
            new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin));
    }

    // Vertical rectangle between two ground points; visible from the right of the direction a to b.
    public void Wall(int submesh, Vector2 a, Vector2 b, float y0, float y1, Rect uv)
    {
        Quad(submesh, new Vector3(a.x, y0, a.y), new Vector3(a.x, y1, a.y), new Vector3(b.x, y1, b.y), new Vector3(b.x, y0, b.y),
            new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin));
    }

    public void Sides(int submesh, float x0, float x1, float z0, float z1, float y0, float y1, Vector2 tile)
    {
        Vector2[] ring = { new Vector2(x0, z0), new Vector2(x0, z1), new Vector2(x1, z1), new Vector2(x1, z0), new Vector2(x0, z0) };
        for (int i = 0; i < 4; i++) {
            // Outside faces: walk the ring so the outside is on the visible side.
            float length = Vector2.Distance(ring[i], ring[i + 1]);
            Wall(submesh, ring[i + 1], ring[i], y0, y1, new Rect(0f, y0 / tile.y, length / tile.x, (y1 - y0) / tile.y));
        }
    }

    public void Bottom(int submesh, float x0, float x1, float z0, float z1, float y, Vector2 tile)
    {
        Quad(submesh, new Vector3(x0, y, z1), new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1),
            new Vector2(x0 / tile.x, z1 / tile.y), new Vector2(x0 / tile.x, z0 / tile.y),
            new Vector2(x1 / tile.x, z0 / tile.y), new Vector2(x1 / tile.x, z1 / tile.y));
    }

    public void Box(int submesh, Vector3 min, Vector3 max, Vector2 tile)
    {
        Top(submesh, min.x, max.x, min.z, max.z, max.y, tile);
        Bottom(submesh, min.x, max.x, min.z, max.z, min.y, tile);
        Sides(submesh, min.x, max.x, min.z, max.z, min.y, max.y, tile);
    }

    public static Mesh Find(string name)
    {
        foreach (Object item in AssetDatabase.LoadAllAssetsAtPath(Container)) {
            Mesh mesh = item as Mesh;
            if (mesh != null && mesh.name == name) return mesh;
        }
        return null;
    }

    public Mesh Save(string name)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetTangents(tangents); mesh.SetUVs(0, uvs);
        mesh.subMeshCount = triangles.Length;
        for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
        mesh.RecalculateBounds();
        if (AssetDatabase.LoadAssetAtPath<Mesh>(Container) == null) AssetDatabase.CreateAsset(mesh, Container);
        else AssetDatabase.AddObjectToAsset(mesh, Container);
        return mesh;
    }

    private Vector3 Divide(Vector3 v) { return new Vector3(v.x / scale.x, v.y / scale.y, v.z / scale.z); }
}
