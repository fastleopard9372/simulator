using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // Country roads from Assets/World/Map/Roads.txt, as asphalt strips on the land.
    public sealed class WorldRoads
    {
        private const float HalfWidth = 3.6f, Lift = 0.10f, Piece = 12.6f, Longest = 640f;
        private static readonly Rect Picture = Rect.MinMaxRect(0.0547f, 0.7578f, 0.1953f, 0.9922f);     // two lanes in CityGround_color.jpg
        // The middle of every road, with a point every 12.6 metres. For the map.
        public readonly List<List<Vector2>> lines = new List<List<Vector2>>();
        private readonly WorldMap map;
        private readonly Dictionary<int, List<Vector2>> places = new Dictionary<int, List<Vector2>>();   // points of the roads in every field

        public WorldRoads(WorldMap world, Transform parent)
        {
            map = world;
            if (world.data.roads == null) return;
            List<Vector2> points = new List<Vector2>();
            foreach (string line in (world.data.roads.text + "\n\n").Split('\n')) {
                string text = line.Trim();
                if (text.StartsWith("#")) continue;
                string[] numbers = text.Split(new char[] { ' ', '\t', ',' }, System.StringSplitOptions.RemoveEmptyEntries);
                float x, z;
                if (numbers.Length == 2 && float.TryParse(numbers[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) && float.TryParse(numbers[1], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                    points.Add(new Vector2(x, z));
                else if (points.Count > 1) { Build(points, parent); points.Clear(); }
                else points.Clear();
            }
        }

        // Closer than this to the middle of a road?
        public bool Near(float x, float z, float metres)
        {
            List<Vector2> list;
            if (!places.TryGetValue(WorldMap.FieldOf(z) * WorldData.Fields + WorldMap.FieldOf(x), out list)) return false;
            for (int i = 0; i < list.Count; i++) if ((list[i] - new Vector2(x, z)).sqrMagnitude < metres * metres) return true;
            return false;
        }

        // A soft curve through all points, with a cross-section every 12.6 metres.
        private void Build(List<Vector2> points, Transform parent)
        {
            List<Vector2> way = new List<Vector2>();
            float rest = 0f; Vector2 before = points[0];
            way.Add(before);
            for (int i = 0; i + 1 < points.Count; i++) {
                Vector2 a = points[Mathf.Max(0, i - 1)], b = points[i], c = points[i + 1], d = points[Mathf.Min(points.Count - 1, i + 2)];
                int steps = Mathf.Max(2, (int)((c - b).magnitude / 3f));
                for (int k = 1; k <= steps; k++) {
                    float t = (float)k / steps;
                    Vector2 p = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
                    float move = (p - before).magnitude;
                    if (rest + move >= Piece) { way.Add(Vector2.Lerp(before, p, (Piece - rest) / move)); rest += move - Piece; } else rest += move;
                    before = p;
                }
            }
            lines.Add(way);
            foreach (Vector2 p in way)
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) Remember(p, WorldMap.FieldOf(p.x + i * 15f), WorldMap.FieldOf(p.y + j * 15f));
            int length = (int)(Longest / Piece);
            for (int first = 0; first + 1 < way.Count; first += length) Strip(way, first, Mathf.Min(way.Count - 1, first + length), parent);
        }

        private void Remember(Vector2 place, int i, int j)
        {
            List<Vector2> list; int key = j * WorldData.Fields + i;
            if (!places.TryGetValue(key, out list)) places[key] = list = new List<Vector2>();
            if (!list.Contains(place)) list.Add(place);
        }

        private void Strip(List<Vector2> way, int first, int last, Transform parent)
        {
            MeshParts parts = new MeshParts();
            Vector3 middle = new Vector3(way[first].x, 0f, way[first].y);
            Color32 white = new Color32(255, 255, 255, 255);
            for (int i = first; i < last; i++) {
                if (InCity(way[i]) || InCity(way[i + 1])) continue;
                for (int end = 0; end < 2; end++)
                    for (int side = -1; side <= 1; side++) {
                        Vector2 p = way[i + end], along = way[Mathf.Min(way.Count - 1, i + end + 1)] - way[Mathf.Max(0, i + end - 1)];
                        Vector2 right = new Vector2(along.y, -along.x).normalized * HalfWidth * side, q = p + right;
                        // Never below the land at the edge or in the middle.
                        float height = Mathf.Max(map.Height(q.x, q.y), map.Height(p.x + right.x * 0.5f, p.y + right.y * 0.5f));
                        parts.points.Add(new Vector3(q.x, height + Lift, q.y) - middle);
                        parts.normals.Add(map.Normal(q.x, q.y));
                        parts.colours.Add(white);
                        parts.picture.Add(new Vector2(Mathf.Lerp(Picture.xMin, Picture.xMax, side * 0.5f + 0.5f), end == 0 ? Picture.yMin : Picture.yMax));
                    }
                int k = parts.Count - 6;
                parts.Quad(0, k, k + 3, k + 4, k + 1); parts.Quad(0, k + 1, k + 4, k + 5, k + 2);
            }
            if (parts.Count == 0) return;
            Mesh mesh = new Mesh();
            mesh.name = "Road " + middle.x + " " + middle.z;
            parts.Fill(mesh, true);
            mesh.UploadMeshData(true);
            MeshRenderer shown = WorldLand.Part(mesh.name, parent, map.data.road);
            shown.GetComponent<MeshFilter>().sharedMesh = mesh;
            shown.transform.localPosition = middle;
        }

        private bool InCity(Vector2 p) { return map.Covered(WorldMap.FieldOf(p.x), WorldMap.FieldOf(p.y)); }
    }
}
