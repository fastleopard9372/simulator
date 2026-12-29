using System.Collections.Generic;
using UnityEngine;

public static class ProceduralAircraftMeshes
{
    public static Mesh Box(int grid)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> triangles = new List<int>();
        Face(vertices, normals, uv, triangles, Vector3.right, Vector3.back, Vector3.up, grid);
        Face(vertices, normals, uv, triangles, Vector3.left, Vector3.forward, Vector3.up, grid);
        Face(vertices, normals, uv, triangles, Vector3.up, Vector3.right, Vector3.back, grid);
        Face(vertices, normals, uv, triangles, Vector3.down, Vector3.right, Vector3.forward, grid);
        Face(vertices, normals, uv, triangles, Vector3.forward, Vector3.right, Vector3.up, grid);
        Face(vertices, normals, uv, triangles, Vector3.back, Vector3.left, Vector3.up, grid);
        return Finish("Subdivided box", vertices, normals, uv, triangles);
    }

    private static void Face(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uv,
        List<int> triangles, Vector3 normal, Vector3 tangent, Vector3 bitangent, int grid)
    {
        int first = vertices.Count;
        for (int y = 0; y <= grid; y++)
            for (int x = 0; x <= grid; x++) {
                float u = x / (float)grid;
                float v = y / (float)grid;
                Vector3 point = normal * 0.5f + tangent * (u - 0.5f) + bitangent * (v - 0.5f);
                Vector3 core = new Vector3(Mathf.Clamp(point.x, -0.44f, 0.44f),
                    Mathf.Clamp(point.y, -0.44f, 0.44f), Mathf.Clamp(point.z, -0.44f, 0.44f));
                Vector3 rounding = (point - core).normalized;
                vertices.Add(core + rounding * 0.06f);
                normals.Add(rounding);
                uv.Add(new Vector2(u, v));
            }
        for (int y = 0; y < grid; y++)
            for (int x = 0; x < grid; x++) {
                int a = first + y * (grid + 1) + x;
                int b = a + 1;
                int c = a + grid + 1;
                int d = c + 1;
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(b); triangles.Add(d); triangles.Add(c);
            }
    }

    public static Mesh Sphere(int columns, int rows)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> triangles = new List<int>();
        for (int y = 0; y <= rows; y++) {
            float v = y / (float)rows;
            float theta = v * Mathf.PI;
            for (int x = 0; x <= columns; x++) {
                float u = x / (float)columns;
                float phi = u * Mathf.PI * 2f;
                Vector3 normal = new Vector3(Mathf.Sin(theta) * Mathf.Cos(phi),
                    Mathf.Cos(theta), Mathf.Sin(theta) * Mathf.Sin(phi));
                vertices.Add(normal * 0.5f);
                normals.Add(normal);
                uv.Add(new Vector2(u, v));
            }
        }
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++) {
                int a = y * (columns + 1) + x;
                int b = a + 1;
                int c = a + columns + 1;
                int d = c + 1;
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(b); triangles.Add(d); triangles.Add(c);
            }
        return Finish("UV sphere", vertices, normals, uv, triangles);
    }

    public static Mesh Cylinder(int columns, int rows)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> triangles = new List<int>();
        for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++) {
                float u = x / (float)columns;
                float angle = u * Mathf.PI * 2f;
                Vector3 normal = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices.Add(new Vector3(normal.x * 0.5f, y / (float)rows - 0.5f, normal.z * 0.5f));
                normals.Add(normal);
                uv.Add(new Vector2(u, y / (float)rows));
            }
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++) {
                int a = y * (columns + 1) + x;
                int b = a + 1;
                int c = a + columns + 1;
                int d = c + 1;
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(b); triangles.Add(c); triangles.Add(d);
            }
        Cap(vertices, normals, uv, triangles, columns, true);
        Cap(vertices, normals, uv, triangles, columns, false);
        return Finish("Capped cylinder", vertices, normals, uv, triangles);
    }

    public static Mesh Torus(int columns, int rows)
    {
        List<Vector3> vertices = new List<Vector3>();
        List<Vector3> normals = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> triangles = new List<int>();
        for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++) {
                float u = x / (float)columns;
                float v = y / (float)rows;
                float around = u * Mathf.PI * 2f;
                float tube = v * Mathf.PI * 2f;
                Vector3 radial = new Vector3(Mathf.Cos(around), 0f, Mathf.Sin(around));
                Vector3 normal = radial * Mathf.Cos(tube) + Vector3.up * Mathf.Sin(tube);
                vertices.Add(radial * (0.44f + 0.06f * Mathf.Cos(tube)) +
                    Vector3.up * (0.06f * Mathf.Sin(tube)));
                normals.Add(normal);
                uv.Add(new Vector2(u, v));
            }
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < columns; x++) {
                int a = y * (columns + 1) + x;
                int b = a + 1;
                int c = a + columns + 1;
                int d = c + 1;
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
                triangles.Add(b); triangles.Add(c); triangles.Add(d);
            }
        return Finish("Propeller guard torus", vertices, normals, uv, triangles);
    }

    private static void Cap(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uv,
        List<int> triangles, int columns, bool top)
    {
        int center = vertices.Count;
        float height = top ? 0.5f : -0.5f;
        Vector3 normal = top ? Vector3.up : Vector3.down;
        vertices.Add(new Vector3(0f, height, 0f));
        normals.Add(normal);
        uv.Add(new Vector2(0.5f, 0.5f));
        for (int x = 0; x <= columns; x++) {
            float angle = x / (float)columns * Mathf.PI * 2f;
            float cx = Mathf.Cos(angle) * 0.5f;
            float cz = Mathf.Sin(angle) * 0.5f;
            vertices.Add(new Vector3(cx, height, cz));
            normals.Add(normal);
            uv.Add(new Vector2(cx + 0.5f, cz + 0.5f));
        }
        for (int x = 0; x < columns; x++) {
            triangles.Add(center);
            triangles.Add(center + (top ? x + 2 : x + 1));
            triangles.Add(center + (top ? x + 1 : x + 2));
        }
    }

    private static Mesh Finish(string name, List<Vector3> vertices, List<Vector3> normals,
        List<Vector2> uv, List<int> triangles)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        mesh.vertices = vertices.ToArray();
        mesh.normals = normals.ToArray();
        mesh.uv = uv.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateBounds();
        return mesh;
    }
}
