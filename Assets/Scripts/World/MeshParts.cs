using System.Collections.Generic;
using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // Collects points and triangles for one mesh. The lists are used again and again, so building a mesh makes no waste.
    public sealed class MeshParts
    {
        public readonly List<Vector3> points = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Color32> colours = new List<Color32>();
        public readonly List<Vector2> picture = new List<Vector2>();
        public readonly List<Vector4> tree = new List<Vector4>();       // height above the foot, way to the trunk (x, z), 1 = picture of a tree
        private readonly List<List<int>> triangles = new List<List<int>>();

        public int Count { get { return points.Count; } }

        public List<int> Triangles(int part)
        {
            while (triangles.Count <= part) triangles.Add(new List<int>());
            return triangles[part];
        }

        public void Clear()
        {
            points.Clear(); normals.Clear(); colours.Clear(); picture.Clear(); tree.Clear();
            foreach (List<int> list in triangles) list.Clear();
        }

        public void Quad(int part, int a, int b, int c, int d)
        {
            List<int> list = Triangles(part);
            list.Add(a); list.Add(b); list.Add(c); list.Add(a); list.Add(c); list.Add(d);
        }

        // Four corners seen from the front: lower left, upper left, upper right, lower right.
        public void Quad(int part, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color32 colour, Rect uv)
        {
            int first = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            for (int i = 0; i < 4; i++) { normals.Add(normal); colours.Add(colour); }
            picture.Add(new Vector2(uv.xMin, uv.yMin)); picture.Add(new Vector2(uv.xMin, uv.yMax));
            picture.Add(new Vector2(uv.xMax, uv.yMax)); picture.Add(new Vector2(uv.xMax, uv.yMin));
            Quad(part, first, first + 1, first + 2, first + 3);
        }

        // Empty lists are left out. Parts without triangles at the end are left out, too.
        public void Fill(Mesh mesh, bool bounds)
        {
            mesh.Clear();
            mesh.SetVertices(points);
            if (normals.Count == points.Count) mesh.SetNormals(normals);
            if (colours.Count == points.Count) mesh.SetColors(colours);
            if (picture.Count == points.Count) mesh.SetUVs(0, picture);
            if (tree.Count == points.Count) mesh.SetUVs(1, tree);
            int parts = triangles.Count;
            while (parts > 1 && triangles[parts - 1].Count == 0) parts--;
            mesh.subMeshCount = parts;
            for (int i = 0; i < parts; i++) mesh.SetTriangles(triangles[i], i, bounds);
        }
    }
}
