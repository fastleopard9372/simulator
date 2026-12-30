using System.Collections.Generic;
using UnityEngine;

// Mesh layouts for the City and Airport surfaces. Sizes are in metres.
public static class SceneryMeshes
{
    public sealed class Facade
    {
        public string material;
        public int columns, rows;            // window grid in one texture tile
        public float columnWidth, floorHeight;
        public Vector2 shift;                // moves the tile edge from a window centre to a pier
        public Facade(string material, int columns, int rows, float columnWidth, float floorHeight, Vector2 shift)
        {
            this.material = material; this.columns = columns; this.rows = rows;
            this.columnWidth = columnWidth; this.floorHeight = floorHeight; this.shift = shift;
        }
    }

    public static readonly Facade Brick = new Facade("FacadeBrick", 6, 6, 3f, 3.1f, new Vector2(0.5f / 6f, 0.5f / 6f));
    public static readonly Facade Stone = new Facade("FacadeStone", 6, 6, 3.1f, 3.2f, new Vector2(0.5f / 6f, 0.5f / 6f));
    public static readonly Facade Tower = new Facade("FacadeTower", 6, 12, 4.3f, 3.3f, new Vector2(0.5f / 6f, 0f));
    public static readonly Facade Office = new Facade("FacadeOffice", 14, 8, 1.5f, 3.5f, Vector2.zero);
    public static readonly Facade Glass = new Facade("FacadeGlass", 16, 10, 1.5f, 3.6f, Vector2.zero);

    private const float RoadHalf = 6f;
    private const float Crossing = 3f;
    private const float RoadEnd = 160f;
    private static readonly float[] Junctions = { -80f, 0f, 80f };
    private static readonly Vector2 Paving = new Vector2(2.6f, 2.6f);
    private static readonly Vector2 Metre = Vector2.one;

    // Submeshes: walls, flat roof, roof edge.
    public static Mesh Building(Vector3 size, Facade facade, int variation, bool roof)
    {
        string name = "Building " + facade.material + " " + size.x.ToString("F1") + "x" + size.y.ToString("F1") + "x" +
            size.z.ToString("F1") + (roof ? " v" : " walls v") + variation;
        Mesh existing = SurfaceMeshDraft.Find(name);
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, roof ? 3 : 1);
        float x = size.x * 0.5f, y = size.y * 0.5f, z = size.z * 0.5f;
        Vector2[] ring = { new Vector2(-x, -z), new Vector2(x, -z), new Vector2(x, z), new Vector2(-x, z), new Vector2(-x, -z) };
        int floors = Mathf.Max(1, Mathf.RoundToInt(size.y / facade.floorHeight));
        for (int i = 0; i < 4; i++) {
            int bays = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(ring[i], ring[i + 1]) / facade.columnWidth));
            Rect uv = new Rect((variation * 2 + i * 3) % facade.columns / (float)facade.columns + facade.shift.x,
                (variation + i) % facade.rows / (float)facade.rows + facade.shift.y,
                bays / (float)facade.columns, floors / (float)facade.rows);
            draft.Wall(0, ring[i], ring[i + 1], -y, y, uv);
        }
        if (roof) {
            const float rim = 0.55f, thick = 0.35f;
            Vector2 tile = new Vector2(3f, 1.5f);
            draft.Top(1, -x, x, -z, z, y, new Vector2(4f, 4f));
            draft.Sides(2, -x, x, -z, z, y, y + rim, tile);
            Vector2[] inner = { new Vector2(-x + thick, -z + thick), new Vector2(-x + thick, z - thick),
                new Vector2(x - thick, z - thick), new Vector2(x - thick, -z + thick), new Vector2(-x + thick, -z + thick) };
            for (int i = 0; i < 4; i++)
                draft.Wall(2, inner[i], inner[i + 1], y, y + rim, new Rect(0f, 0f, Vector2.Distance(inner[i], inner[i + 1]) / tile.x, rim / tile.y));
            draft.Top(2, -x, x, -z, -z + thick, y + rim, tile); draft.Top(2, -x, x, z - thick, z, y + rim, tile);
            draft.Top(2, -x, -x + thick, -z + thick, z - thick, y + rim, tile); draft.Top(2, x - thick, x, -z + thick, z - thick, y + rim, tile);
        }
        return draft.Save(name);
    }

    public static Mesh HipRoof(Vector3 size)
    {
        string name = "Hip roof " + size.x.ToString("F1") + "x" + size.z.ToString("F1");
        Mesh existing = SurfaceMeshDraft.Find(name);
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 1);
        float x = size.x * 0.5f, y = size.y * 0.5f, z = size.z * 0.5f, eave = -y + 0.16f;
        const float tile = 3.4f;
        Vector3 peak = new Vector3(0f, y, 0f);
        Vector3[] ring = { new Vector3(-x, eave, -z), new Vector3(x, eave, -z), new Vector3(x, eave, z), new Vector3(-x, eave, z), new Vector3(-x, eave, -z) };
        for (int i = 0; i < 4; i++) {
            float width = Vector3.Distance(ring[i], ring[i + 1]);
            float slope = Vector3.Distance((ring[i] + ring[i + 1]) * 0.5f, peak);
            draft.Face(0, new Vector3[] { ring[i], peak, ring[i + 1] },
                new Vector2[] { Vector2.zero, new Vector2(width * 0.5f / tile, slope / tile), new Vector2(width / tile, 0f) }, Vector3.zero);
        }
        draft.Sides(0, -x, x, -z, z, -y, eave, new Vector2(tile, tile));
        draft.Bottom(0, -x, x, -z, z, -y, new Vector2(tile, tile));
        return draft.Save(name);
    }

    // Plain box with the texture at a fixed size.
    public static Mesh Box(Vector3 size, Vector2 tile)
    {
        string name = "Box " + size.x.ToString("F2") + "x" + size.y.ToString("F2") + "x" + size.z.ToString("F2") + " t" + tile.x + "x" + tile.y;
        Mesh existing = SurfaceMeshDraft.Find(name);
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 1);
        draft.Box(0, size * -0.5f, size * 0.5f, tile);
        return draft.Save(name);
    }

    // Submeshes: lanes, junction and zebra crossings. Only one direction paves the junctions, so nothing overlaps.
    public static Mesh Road(Vector3 size, bool alongZ)
    {
        string name = alongZ ? "Road north-south" : "Road east-west";
        Mesh existing = SurfaceMeshDraft.Find(name);
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 2);
        float y = size.y * 0.5f, cursor = -RoadEnd;
        foreach (float line in Junctions) {
            Strip(draft, 0, alongZ, cursor, line - RoadHalf - Crossing, y, cursor / 18f, (line - RoadHalf - Crossing) / 18f);
            Strip(draft, 1, alongZ, line - RoadHalf - Crossing, line - RoadHalf, y, 0.75f, 1f);
            if (alongZ) Strip(draft, 1, true, line - RoadHalf, line + RoadHalf, y, 0.01f, 0.74f);
            Strip(draft, 1, alongZ, line + RoadHalf, line + RoadHalf + Crossing, y, 0.75f, 1f);
            cursor = line + RoadHalf + Crossing;
        }
        Strip(draft, 0, alongZ, cursor, RoadEnd, y, cursor / 18f, RoadEnd / 18f);
        return draft.Save(name);
    }

    private static void Strip(SurfaceMeshDraft draft, int submesh, bool alongZ, float from, float to, float y, float v0, float v1)
    {
        if (alongZ) draft.Top(submesh, -RoadHalf, RoadHalf, from, to, y, new Rect(0f, v0, 1f, v1 - v0));
        else draft.Quad(submesh, new Vector3(from, y, RoadHalf), new Vector3(to, y, RoadHalf), new Vector3(to, y, -RoadHalf), new Vector3(from, y, -RoadHalf),
            new Vector2(0f, v0), new Vector2(0f, v1), new Vector2(1f, v1), new Vector2(1f, v0));
    }

    // Kerbed pavement that stops at each crossing road. roadSide is the direction (-1 or 1) of its own road.
    public static Mesh Sidewalk(Vector3 size, bool alongZ, int roadSide)
    {
        string name = "Sidewalk " + (alongZ ? "north-south " : "east-west ") + (roadSide > 0 ? "+" : "-");
        Mesh existing = SurfaceMeshDraft.Find(name);
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 1);
        float half = (alongZ ? size.x : size.z) * 0.5f;
        float near = -half, far = half;
        if (roadSide > 0) far += 0.25f; else near -= 0.25f;     // reach the road edge
        float gap = alongZ ? RoadHalf : RoadHalf + 2.75f;       // north-south pavements own the corners
        float top = size.y * 0.5f, bottom = -0.12f, cursor = -RoadEnd;
        for (int i = 0; i <= Junctions.Length; i++) {
            float end = i < Junctions.Length ? Junctions[i] - gap : RoadEnd;
            float x0 = alongZ ? near : cursor, x1 = alongZ ? far : end, z0 = alongZ ? cursor : near, z1 = alongZ ? end : far;
            draft.Top(0, x0, x1, z0, z1, top, Paving);
            draft.Sides(0, x0, x1, z0, z1, bottom, top, Paving);
            if (i < Junctions.Length) cursor = Junctions[i] + gap;
        }
        return draft.Save(name);
    }

    // Submeshes: lawn, path around it.
    public static Mesh Park(Vector3 size)
    {
        Mesh existing = SurfaceMeshDraft.Find("Park");
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 2);
        float x = size.x * 0.5f, z = size.z * 0.5f, y = size.y * 0.5f, path = 1.8f;
        draft.Top(0, -x + path, x - path, -z + path, z - path, y, Metre);
        draft.Top(1, -x, x, -z, -z + path, y, Paving); draft.Top(1, -x, x, z - path, z, y, Paving);
        draft.Top(1, -x, -x + path, -z + path, z - path, y, Paving); draft.Top(1, x - path, x, -z + path, z - path, y, Paving);
        draft.Sides(1, -x, x, -z, z, -0.08f, y, Paving);
        return draft.Save("Park");
    }

    // Submeshes: carriageway, concrete edges and underside.
    public static Mesh Bridge(Vector3 size)
    {
        Mesh existing = SurfaceMeshDraft.Find("Bridge deck");
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 2);
        float x = size.x * 0.5f, y = size.y * 0.5f, z = size.z * 0.5f;
        draft.Quad(0, new Vector3(-x, y, z), new Vector3(x, y, z), new Vector3(x, y, -z), new Vector3(-x, y, -z),
            new Vector2(0f, -x / 14f), new Vector2(0f, x / 14f), new Vector2(1f, x / 14f), new Vector2(1f, -x / 14f));
        draft.Sides(1, -x, x, -z, z, -y, y, new Vector2(4f, 2f));
        draft.Bottom(1, -x, x, -z, z, -y, new Vector2(4f, 2f));
        return draft.Save("Bridge deck");
    }

    // Paved lots under the buildings, one mesh for the whole city. Positions are world positions.
    public static Mesh Lots(List<Rect> lots)
    {
        Mesh existing = SurfaceMeshDraft.Find("City paved lots");
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(Vector3.one, 1);
        foreach (Rect lot in lots) draft.Top(0, lot.xMin, lot.xMax, lot.yMin, lot.yMax, 0f, Paving);
        return draft.Save("City paved lots");
    }

    // Runway surface split into asphalt (0) and white paint (1) in one plane, so markings never flicker.
    public static Mesh Runway(Vector3 size)
    {
        Mesh existing = SurfaceMeshDraft.Find("Runway");
        if (existing != null) return existing;
        float x = size.x * 0.5f, z = size.z * 0.5f, y = size.y * 0.5f;
        List<Rect> paint = new List<Rect>();
        paint.Add(Rect.MinMaxRect(-x + 1f, -z + 2f, -x + 1.5f, z - 2f));
        paint.Add(Rect.MinMaxRect(x - 1.5f, -z + 2f, x - 1f, z - 2f));
        for (int end = -1; end <= 1; end += 2) {
            for (int i = 0; i < 6; i++)
                for (int side = -1; side <= 1; side += 2) {
                    float centre = side * (2.2f + i * 2.05f);
                    paint.Add(Span(centre - 0.65f, centre + 0.65f, end * (z - 4f), end * (z - 16f)));
                }
            Digits(paint, end < 0 ? "36" : "18", end, z - 21f);
            for (int side = -1; side <= 1; side += 2)
                paint.Add(Span(side * 5f - 1.3f, side * 5f + 1.3f, end * (z - 62f), end * (z - 80f)));
        }
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 2);
        Painted(draft, -x, x, -z, z, y, paint);
        draft.Sides(0, -x, x, -z, z, -y, y, Metre);
        return draft.Save("Runway");
    }

    // Asphalt (0) with a yellow centre line (1) along the longer side.
    public static Mesh Taxiway(string name, Vector3 size, float x0, float x1, float z0, float z1, bool alongZ)
    {
        Mesh existing = SurfaceMeshDraft.Find(name);
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 2);
        List<Rect> paint = new List<Rect>();
        paint.Add(alongZ ? Rect.MinMaxRect(-0.16f, z0, 0.16f, z1) : Rect.MinMaxRect(x0, -0.16f, x1, 0.16f));
        Painted(draft, x0, x1, z0, z1, size.y * 0.5f, paint);
        draft.Sides(0, x0, x1, z0, z1, -size.y * 0.5f, size.y * 0.5f, Metre);
        return draft.Save(name);
    }

    public static Mesh Apron(Vector3 size)
    {
        Mesh existing = SurfaceMeshDraft.Find("Apron");
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 1);
        Vector2 tile = new Vector2(10f, 10f);
        float x = size.x * 0.5f, z = size.z * 0.5f, y = size.y * 0.5f;
        draft.Top(0, -x, -46f, -z, z, y, tile);                 // leaves out the strip where the taxiway joins
        draft.Top(0, -46f, -34f, 0f, z, y, tile);
        draft.Top(0, -34f, x, -z, z, y, tile);
        draft.Sides(0, -x, x, -z, z, -y, y, tile);
        return draft.Save("Apron");
    }

    // Submeshes: marked surface with the arrow toward +Z, concrete edge.
    public static Mesh LaunchPad(Vector3 size)
    {
        string name = "Launch pad " + size.x + "x" + size.z;
        Mesh existing = SurfaceMeshDraft.Find(name);
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 2);
        draft.Top(0, -size.x * 0.5f, size.x * 0.5f, -size.z * 0.5f, size.z * 0.5f, size.y * 0.5f, new Rect(0f, 0f, 1f, 1f));
        draft.Sides(1, -size.x * 0.5f, size.x * 0.5f, -size.z * 0.5f, size.z * 0.5f, -size.y * 0.5f, size.y * 0.5f, new Vector2(4f, 2f));
        return draft.Save(name);
    }

    // Round pad cut from the same marking texture, for the cylinder in the landing pad prefab.
    public static Mesh RoundPad(Vector3 size)
    {
        Mesh existing = SurfaceMeshDraft.Find("Round landing pad");
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 2);
        const int sides = 28;
        float radius = size.x * 0.5f, y = size.y;                // Unity cylinders are two units tall
        Vector3[] rim = new Vector3[sides]; Vector2[] uv = new Vector2[sides];
        for (int i = 0; i < sides; i++) {
            float a = -Mathf.PI * 2f * i / sides;
            rim[i] = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
            uv[i] = new Vector2(0.5f + Mathf.Cos(a) * 0.385f, 0.5f + Mathf.Sin(a) * 0.385f);
        }
        draft.Face(0, rim, uv, Vector3.up);
        for (int i = 0; i < sides; i++) {
            Vector3 a = rim[i], b = rim[(i + 1) % sides];
            draft.Quad(1, new Vector3(b.x, -y, b.z), b, a, new Vector3(a.x, -y, a.z), new Vector2(0f, 0f), new Vector2(0f, 0.2f), new Vector2(0.2f, 0.2f), new Vector2(0.2f, 0f));
        }
        return draft.Save("Round landing pad");
    }

    // Leaf cards spread over an ellipsoid, lit as one rounded volume and visible from both sides.
    public static Mesh Canopy(Vector3 size, int cards)
    {
        string name = "Canopy " + cards;
        Mesh existing = SurfaceMeshDraft.Find(name);
        if (existing != null) return existing;
        SurfaceMeshDraft draft = new SurfaceMeshDraft(size, 1);
        System.Random random = new System.Random(cards * 31 + 7);
        Vector2[] uv = { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        for (int i = 0; i < cards; i++) {
            float up = 1f - 2f * (i + 0.5f) / cards, around = i * 2.39996f, flat = Mathf.Sqrt(1f - up * up);
            Vector3 direction = new Vector3(Mathf.Cos(around) * flat, up, Mathf.Sin(around) * flat);
            float reach = cards > 16 ? Mathf.Lerp(0.18f, 0.36f, (float)random.NextDouble()) : 0.2f;
            Vector3 centre = Vector3.Scale(direction, size) * reach;
            Vector3 facing = (direction + new Vector3(Next(random), Next(random), Next(random)) * 0.6f).normalized;
            Vector3 right = Vector3.Cross(Mathf.Abs(facing.y) > 0.9f ? Vector3.forward : Vector3.up, facing).normalized;
            right = Quaternion.AngleAxis((float)random.NextDouble() * 360f, facing) * right;
            Vector3 rise = Vector3.Cross(facing, right);
            float half = (cards > 16 ? 0.72f : 0.98f) * (0.85f + 0.3f * (float)random.NextDouble());
            Vector3[] corners = { centre - right * half - rise * half, centre - right * half + rise * half, centre + right * half + rise * half, centre + right * half - rise * half };
            Vector3 normal = (direction + Vector3.up * 0.45f).normalized;
            draft.Face(0, corners, uv, normal);
            draft.Face(0, new Vector3[] { corners[3], corners[2], corners[1], corners[0] }, new Vector2[] { uv[3], uv[2], uv[1], uv[0] }, normal);
        }
        return draft.Save(name);
    }

    private static float Next(System.Random random) { return (float)random.NextDouble() * 2f - 1f; }

    private static Rect Span(float x0, float x1, float z0, float z1)
    {
        return Rect.MinMaxRect(Mathf.Min(x0, x1), Mathf.Min(z0, z1), Mathf.Max(x0, x1), Mathf.Max(z0, z1));
    }

    // Block numerals 3 m wide and 9 m long that read correctly for an aircraft landing at that end.
    private static void Digits(List<Rect> paint, string text, int end, float farEdge)
    {
        for (int i = 0; i < text.Length; i++) {
            string[] rows = text[i] == '1' ? new string[] { "010", "010", "010", "010", "010" } :
                text[i] == '8' ? new string[] { "111", "101", "111", "101", "111" } :
                text[i] == '3' ? new string[] { "111", "001", "111", "001", "111" } :
                new string[] { "111", "100", "111", "101", "111" };
            float left = -4.2f + i * 5.2f;
            for (int row = 0; row < 5; row++)
                for (int column = 0; column < 3; column++) {
                    if (rows[row][column] == '0') continue;
                    float x0 = left + column * 1.05f, x1 = x0 + 1.05f;
                    float top = farEdge - 9f + row * 1.8f, bottom = top + 1.8f;     // distance from the runway centre
                    // Flying toward -end: right of the pilot is -end on X, away from the pilot is toward the centre.
                    paint.Add(Span(-end * x0, -end * x1, end * top, end * bottom));
                }
        }
    }

    // Fills a rectangle row by row so paint and asphalt share one surface.
    private static void Painted(SurfaceMeshDraft draft, float x0, float x1, float z0, float z1, float y, List<Rect> paint)
    {
        List<float> cuts = new List<float>(); cuts.Add(z0); cuts.Add(z1);
        foreach (Rect rect in paint) { Cut(cuts, rect.yMin, z0, z1); Cut(cuts, rect.yMax, z0, z1); }
        cuts.Sort();
        for (int i = 0; i + 1 < cuts.Count; i++) {
            if (cuts[i + 1] - cuts[i] < 0.001f) continue;
            float middle = (cuts[i] + cuts[i + 1]) * 0.5f;
            List<Rect> row = paint.FindAll(delegate(Rect r) { return r.yMin < middle && r.yMax > middle; });
            row.Sort(delegate(Rect a, Rect b) { return a.xMin.CompareTo(b.xMin); });
            float cursor = x0;
            foreach (Rect rect in row) {
                float from = Mathf.Max(rect.xMin, cursor), to = Mathf.Min(rect.xMax, x1);
                if (to <= from) continue;
                if (from > cursor + 0.001f) draft.Top(0, cursor, from, cuts[i], cuts[i + 1], y, Metre);
                draft.Top(1, from, to, cuts[i], cuts[i + 1], y, Metre);
                cursor = to;
            }
            if (x1 > cursor + 0.001f) draft.Top(0, cursor, x1, cuts[i], cuts[i + 1], y, Metre);
        }
    }

    private static void Cut(List<float> cuts, float value, float min, float max)
    {
        if (value > min && value < max) cuts.Add(value);
    }
}
