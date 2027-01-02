using System;
using System.Collections.Generic;
using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // One block that stands at its place in the world.
    public sealed class WorldItem
    {
        public WorldBlock block;
        public Vector3 place;           // middle of the block; x and z in metres from the drone port
        public int turn;                // quarter turns to the right
        public Rect area;               // covered ground after turning, in world metres
        public Bounds Bounds { get { return new Bounds(new Vector3(area.center.x, place.y + 60f, area.center.y), new Vector3(area.width, 240f, area.height)); } }
        public Quaternion Rotation { get { return Quaternion.Euler(0f, turn * 90f, 0f); } }
    }

    // Reads the map picture and the heights of the land, and decides which block stands on which field.
    // The same map always gives the same city.
    public sealed class WorldMap
    {
        private const int Fields = WorldData.Fields;
        private const float StreetLift = 0.094f;                // streets lie a little higher than the land around them
        public readonly WorldData data;
        public readonly List<WorldItem> items = new List<WorldItem>();
        // How much of the world is shown, from 0 to 1. TREES and BUILDINGS in the settings file.
        public readonly float trees, buildings;
        private readonly byte[] zones = new byte[Fields * Fields];
        private readonly WorldItem[] blocks = new WorldItem[Fields * Fields];
        private readonly float[,] heights;
        private readonly int points;
        private readonly float step, high;

        public WorldMap(WorldData world, float treeShare = 1f, float buildingShare = 1f)
        {
            data = world; trees = treeShare; buildings = buildingShare;
            points = world.land.heightmapResolution;
            step = WorldData.Size / (points - 1);
            heights = world.land.GetHeights(0, 0, points, points);          // from 0 to 1
            high = world.land.size.y;
            ReadZones();
            PlaceSites();
            PlaceBlocks();
            CloseStreets();
        }

        // The lowest height that a terrain can have. The Unity terrain of the land must stand at this height.
        public const float LandBottom = -20f;
        public float Step { get { return step; } }
        public int Points { get { return points; } }
        public float PointHeight(int x, int z) { return heights[z < 0 ? 0 : z >= points ? points - 1 : z, x < 0 ? 0 : x >= points ? points - 1 : x] * high + LandBottom; }

        // Height of the land, exactly as the collider of the terrain has it.
        public float Height(float x, float z)
        {
            float u = Mathf.Clamp((x - WorldData.West) / step, 0f, points - 1.001f), v = Mathf.Clamp((z - WorldData.South) / step, 0f, points - 1.001f);
            int i = (int)u, j = (int)v; u -= i; v -= j;
            float a = heights[j, i], b = heights[j, i + 1], c = heights[j + 1, i], d = heights[j + 1, i + 1];
            return (u > v ? a + (b - a) * u + (d - b) * v : a + (c - a) * v + (d - c) * u) * high + LandBottom;
        }

        public Vector3 Normal(float x, float z)
        {
            return new Vector3(Height(x - 5f, z) - Height(x + 5f, z), 10f, Height(x, z - 5f) - Height(x, z + 5f)).normalized;
        }

        // ---- fields ----

        public static int FieldOf(float metres) { return Mathf.Clamp(Mathf.FloorToInt((metres - WorldData.West) / WorldData.Field), 0, Fields - 1); }
        public static float Middle(int field) { return WorldData.West + (field + 0.5f) * WorldData.Field; }
        private static bool Inside(int i, int j) { return i >= 0 && j >= 0 && i < Fields && j < Fields; }
        public WorldZone Zone(int i, int j) { return data.zones[zones[j * Fields + i]]; }
        public WorldItem Block(int i, int j) { return Inside(i, j) ? blocks[j * Fields + i] : null; }
        // The block has its own ground here, so there is no land below it.
        public bool Covered(int i, int j) { WorldItem item = Block(i, j); return item != null && HasStreet(item.block); }

        // A number from 0 to 1 that is always the same for this field.
        public static float Chance(int i, int j, int kind)
        {
            uint h = (uint)(i * 73856093 ^ j * 19349663 ^ kind * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15; h *= 0x27d4eb2du; h ^= h >> 14;
            return (h & 0xffffff) / 16777216f;
        }

        private void ReadZones()
        {
            Color32[] pixels = data.map.GetPixels32();
            if (data.map.width != Fields || data.map.height != Fields) { Debug.LogError("The map picture must have " + Fields + " x " + Fields + " pixels."); return; }
            for (int k = 0; k < pixels.Length; k++) {
                if (k > 0 && pixels[k].r == pixels[k - 1].r && pixels[k].g == pixels[k - 1].g && pixels[k].b == pixels[k - 1].b) { zones[k] = zones[k - 1]; continue; }
                int best = 0, difference = int.MaxValue;
                for (int z = 0; z < data.zones.Length; z++) {
                    Color32 c = data.zones[z].mapColour, p = pixels[k];
                    int d = (c.r - p.r) * (c.r - p.r) + (c.g - p.g) * (c.g - p.g) + (c.b - p.b) * (c.b - p.b);
                    if (d < difference) { difference = d; best = z; }
                }
                zones[k] = (byte)best;
            }
        }

        private WorldItem Add(WorldBlock block, float x, float z, int turn)
        {
            WorldItem item = new WorldItem();
            item.block = block; item.turn = turn & 3;
            item.place = new Vector3(x, HasStreet(block) || block == data.edge || block == data.edgeCorner ? StreetHeight(x, z) : Height(x, z), z);
            Rect a = block.area;
            for (int k = 0; k < item.turn; k++) a = new Rect(a.yMin, -a.xMax, a.height, a.width);      // a quarter turn to the right
            item.area = new Rect(a.x + x, a.y + z, a.width, a.height);
            items.Add(item);
            return item;
        }

        // Streets meet at the corners of the fields. The middle can be lower: the bed of the river.
        private float StreetHeight(float x, float z)
        {
            const float half = WorldData.Field * 0.5f;
            return StreetLift + Mathf.Max(Mathf.Max(Height(x - half, z - half), Height(x + half, z - half)), Mathf.Max(Height(x - half, z + half), Height(x + half, z + half)));
        }

        private void PlaceSites()
        {
            foreach (WorldSite site in data.sites) if (site.block != null) Add(site.block, site.place.x, site.place.y, 0);
        }

        private void PlaceBlocks()
        {
            for (int j = 0; j < Fields; j++)
                for (int i = 0; i < Fields; i++) {
                    WorldZone zone = Zone(i, j);
                    if (zone.blocks.Length == 0) continue;
                    WorldBlock block; int turn = (int)(Chance(i, j, 1) * 4f);
                    if (zone.river) {
                        // A bridge has two halves that stand side by side.
                        int part = i % Mathf.Max(2, data.bridgeEvery);
                        block = part < 2 && data.bridge != null ? data.bridge : zone.blocks[0];
                        turn = part == 0 ? 0 : part == 1 ? 2 : turn & 2;
                    } else {
                        int k = (int)(Chance(i, j, 2) * zone.blocks.Length);
                        block = zone.blocks[k];
                        // Two equal blocks are never side by side, when there is a choice.
                        for (int again = 1; again < zone.blocks.Length && (Same(i - 1, j, block) || Same(i, j - 1, block)); again++) block = zone.blocks[(k + again) % zone.blocks.Length];
                    }
                    if (block != null && !zone.river && Chance(i, j, 3) >= buildings) block = Park(block, i, j);
                    if (block != null) blocks[j * Fields + i] = Add(block, Middle(i), Middle(j), turn);
                }
        }

        // With fewer buildings a part of the city blocks becomes parks. A farm goes away and leaves its field.
        private WorldBlock Park(WorldBlock block, int i, int j)
        {
            if (!HasStreet(block)) return null;
            foreach (WorldZone zone in data.zones)
                if (zone.name == "Park" && zone.blocks.Length > 0)
                    return Array.IndexOf(zone.blocks, block) >= 0 ? block : zone.blocks[(int)(Chance(i, j, 4) * zone.blocks.Length)];
            return block;
        }

        private bool Same(int i, int j, WorldBlock block) { WorldItem item = Block(i, j); return item != null && item.block == block; }

        // ---- streets at the edge of the city ----

        private static bool HasStreet(WorldBlock block) { return block.street[0] || block.street[1] || block.street[2] || block.street[3]; }

        // side: 0 south, 1 east, 2 north, 3 west
        public bool Street(int i, int j, int side)
        {
            WorldItem item = Block(i, j);
            return item != null && item.block.street[(side + item.turn) & 3];
        }

        private void CloseStreets()
        {
            if (data.edge == null || data.edgeCorner == null) return;
            bool[] beside = new bool[Fields * Fields];              // only fields beside a block can get a street
            for (int j = 0; j < Fields; j++)
                for (int i = 0; i < Fields; i++)
                    if (blocks[j * Fields + i] != null)
                        for (int z = Mathf.Max(0, j - 1); z <= Mathf.Min(Fields - 1, j + 1); z++) for (int x = Mathf.Max(0, i - 1); x <= Mathf.Min(Fields - 1, i + 1); x++) beside[z * Fields + x] = true;
            for (int j = 0; j < Fields; j++)
                for (int i = 0; i < Fields; i++) {
                    if (!beside[j * Fields + i] || Covered(i, j) || Zone(i, j).water) continue;
                    bool south = Street(i, j - 1, 2), east = Street(i + 1, j, 3), north = Street(i, j + 1, 0), west = Street(i - 1, j, 1);
                    float x = Middle(i), z = Middle(j);
                    if (south) Add(data.edge, x, z, 0);
                    if (east) Add(data.edge, x, z, 3);
                    if (north) Add(data.edge, x, z, 2);
                    if (west) Add(data.edge, x, z, 1);
                    if (south || west || Street(i - 1, j - 1, 1) || Street(i - 1, j - 1, 2)) Add(data.edgeCorner, x, z, 0);
                    if (south || east || Street(i + 1, j - 1, 3) || Street(i + 1, j - 1, 2)) Add(data.edgeCorner, x, z, 3);
                    if (north || east || Street(i + 1, j + 1, 3) || Street(i + 1, j + 1, 0)) Add(data.edgeCorner, x, z, 2);
                    if (north || west || Street(i - 1, j + 1, 1) || Street(i - 1, j + 1, 0)) Add(data.edgeCorner, x, z, 1);
                }
        }
    }
}
