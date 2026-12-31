using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UAVSimulator.WorldSystem
{
    // Draws the land in pieces of 1280 m, and 2560 m in the mountains. Pieces near the camera have a point every 20 m,
    // distant ones every 80 m. All pieces exist from the start, so the mountains are always there.
    public sealed class WorldLand
    {
        private const int Small = 64, Large = 128;              // squares of 20 m in a piece
        private const int Pieces = WorldData.Fields * 4 / Large, NearFirst = 2, NearLast = 5;       // the middle has the finer picture

        private sealed class Piece
        {
            public int x, z, squares, step;     // first point, size, and the distance between points now
            public Rect area;
            public MeshFilter filter;
            public Mesh far, middle, near;
        }

        private readonly WorldMap map;
        private readonly List<Piece> pieces = new List<Piece>();
        private readonly MeshParts parts = new MeshParts();
        private readonly Transform parent;
        public float near = 500f, middle = 2600f;           // metres, set by the graphics level

        public WorldLand(WorldMap world, Transform root)
        {
            map = world; parent = root;
            for (int z = 0; z < Pieces; z++)
                for (int x = 0; x < Pieces; x++) {
                    if (x < NearFirst || x > NearLast || z < NearFirst || z > NearLast) { AddPiece(x * Large, z * Large, Large, map.data.landFar); continue; }
                    for (int k = 0; k < 4; k++) AddPiece(x * Large + (k & 1) * Small, z * Large + (k >> 1) * Small, Small, map.data.landNear);
                }
            BuildWater();
        }

        private void AddPiece(int x, int z, int squares, Material material)
        {
            Piece piece = new Piece();
            piece.x = x; piece.z = z; piece.squares = squares; piece.step = 4;
            piece.area = new Rect(WorldData.West + x * map.Step, WorldData.South + z * map.Step, squares * map.Step, squares * map.Step);
            piece.filter = Part("Land " + x + " " + z, parent, material).GetComponent<MeshFilter>();
            piece.far = Build(piece, 4);
            piece.filter.sharedMesh = piece.far;
            pieces.Add(piece);
        }

        public static MeshRenderer Part(string name, Transform parent, Material material)
        {
            GameObject holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.AddComponent<MeshFilter>();
            MeshRenderer shown = holder.AddComponent<MeshRenderer>();
            shown.sharedMaterial = material;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
            shown.lightProbeUsage = LightProbeUsage.Off;
            shown.reflectionProbeUsage = ReflectionProbeUsage.Off;
            shown.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return shown;
        }

        public static float Distance(Rect area, Vector3 place)
        {
            float x = Mathf.Max(0f, Mathf.Max(area.xMin - place.x, place.x - area.xMax)), z = Mathf.Max(0f, Mathf.Max(area.yMin - place.z, place.z - area.yMax));
            return Mathf.Sqrt(x * x + z * z);
        }

        // Changes at most one piece in each call, except at the start of a flight. Returns false when everything is done.
        public bool Follow(Vector3 camera, bool all)
        {
            foreach (Piece piece in pieces) {
                float way = Distance(piece.area, camera);
                int step = way < near ? 1 : way < middle ? 2 : 4;
                if (step == 2 && piece.step == 1 && way < near * 1.15f || step == 4 && piece.step == 2 && way < middle * 1.05f) step = piece.step;
                if (step == piece.step) continue;
                piece.step = step;
                if (step == 1 && piece.near == null) piece.near = Build(piece, 1);
                if (step == 2 && piece.middle == null) piece.middle = Build(piece, 2);
                piece.filter.sharedMesh = step == 1 ? piece.near : step == 2 ? piece.middle : piece.far;
                // The finest version needs the most memory, so only the pieces around the camera keep it.
                if (step == 4 && piece.near != null) { Object.Destroy(piece.near); piece.near = null; }
                if (!all) return true;
            }
            return false;
        }

        private Mesh Build(Piece piece, int step)
        {
            parts.Clear();
            int count = piece.squares / step, x0 = piece.x, z0 = piece.z, wide = count + 1;
            for (int z = 0; z <= count; z++)
                for (int x = 0; x <= count; x++) {
                    int px = x0 + x * step, pz = z0 + z * step;
                    parts.points.Add(new Vector3(WorldData.West + px * map.Step, map.PointHeight(px, pz), WorldData.South + pz * map.Step));
                    parts.normals.Add(new Vector3(map.PointHeight(px - step, pz) - map.PointHeight(px + step, pz), 2f * step * map.Step, map.PointHeight(px, pz - step) - map.PointHeight(px, pz + step)).normalized);
                }
            List<int> triangles = parts.Triangles(0);
            int fields = 4 / step;                          // squares in one field of 80 m
            for (int z = 0; z < count; z++)
                for (int x = 0; x < count; x++) {
                    if (map.Covered((x0 / 4) + x / fields, (z0 / 4) + z / fields)) continue;
                    int a = z * wide + x, b = a + 1, c = a + wide, d = c + 1;
                    triangles.Add(a); triangles.Add(c); triangles.Add(d);       // the same diagonal as in the collider of a terrain
                    triangles.Add(a); triangles.Add(d); triangles.Add(b);
                }
            float down = step == 1 ? 3f : step == 2 ? 12f : 40f;
            for (int k = 0; k < count; k++) {
                Skirt(k, k + 1, down);
                Skirt(count * wide + k + 1, count * wide + k, down);
                Skirt((k + 1) * wide, k * wide, down);
                Skirt(k * wide + count, (k + 1) * wide + count, down);
            }
            Mesh mesh = new Mesh();
            mesh.name = "Land " + piece.x + " " + piece.z + " every " + step * map.Step + " m";
            parts.Fill(mesh, true);
            mesh.UploadMeshData(true);
            return mesh;
        }

        // A short wall below the edge hides gaps between pieces with different detail.
        private void Skirt(int from, int to, float down)
        {
            Vector3 a = parts.points[from], b = parts.points[to];
            if (map.Covered(WorldMap.FieldOf((a.x + b.x) * 0.5f - 1f), WorldMap.FieldOf((a.z + b.z) * 0.5f - 1f)) || map.Covered(WorldMap.FieldOf((a.x + b.x) * 0.5f + 1f), WorldMap.FieldOf((a.z + b.z) * 0.5f + 1f))) return;
            int first = parts.Count;
            parts.points.Add(a); parts.points.Add(b); parts.points.Add(b + Vector3.down * down); parts.points.Add(a + Vector3.down * down);
            parts.normals.Add(parts.normals[from]); parts.normals.Add(parts.normals[to]); parts.normals.Add(parts.normals[to]); parts.normals.Add(parts.normals[from]);
            parts.Quad(0, first, first + 1, first + 2, first + 3);
        }

        // Lakes and the river outside the city.
        private void BuildWater()
        {
            parts.Clear();
            for (int j = 0; j < WorldData.Fields; j++)
                for (int i = 0; i < WorldData.Fields; i++) {
                    if (!map.Zone(i, j).water) continue;
                    int last = i;
                    while (last + 1 < WorldData.Fields && last - i < 15 && map.Zone(last + 1, j).water) last++;
                    float x0 = WorldData.West + i * WorldData.Field, x1 = WorldData.West + (last + 1) * WorldData.Field, z0 = WorldData.South + j * WorldData.Field, z1 = z0 + WorldData.Field;
                    int first = parts.Count; const float y = WorldData.WaterLevel;
                    parts.points.Add(new Vector3(x0, y, z0)); parts.points.Add(new Vector3(x0, y, z1)); parts.points.Add(new Vector3(x1, y, z1)); parts.points.Add(new Vector3(x1, y, z0));
                    parts.Quad(0, first, first + 1, first + 2, first + 3);
                    i = last;
                }
            if (parts.Count == 0) return;
            Mesh mesh = new Mesh();
            mesh.name = "Water";
            parts.Fill(mesh, true);
            mesh.UploadMeshData(true);
            Part("Water", parent, map.data.water).GetComponent<MeshFilter>().sharedMesh = mesh;
        }
    }
}
