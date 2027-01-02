using System.Collections.Generic;
using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // What the aircraft can touch: the land, streets and roofs, boxes for houses, cars and trees, and the water.
    // Only things around the aircraft have colliders.
    public sealed class WorldSolids
    {
        private const int WaterLayer = 4;               // "Water" in the list of layers of Unity
        private const float Reach = 45f, Step = 8f, WaterSize = 800f;

        private struct Used { public BoxCollider box; public int mark; }

        private readonly WorldMap map;
        private readonly WorldWoods woods;
        private readonly Transform parent, water;
        private readonly Dictionary<WorldItem, MeshCollider> grounds = new Dictionary<WorldItem, MeshCollider>();
        private readonly List<WorldItem> old = new List<WorldItem>();
        private readonly Stack<MeshCollider> freeGrounds = new Stack<MeshCollider>();
        private readonly Dictionary<long, Used> boxes = new Dictionary<long, Used>();
        private readonly List<long> oldBoxes = new List<long>();
        private readonly Stack<BoxCollider> freeBoxes = new Stack<BoxCollider>();
        private readonly List<WoodTree> trees = new List<WoodTree>();
        private readonly Dictionary<int, List<int>> places = new Dictionary<int, List<int>>();      // blocks in every square of 80 m
        private readonly Dictionary<WorldBlock, WorldSolid[]> boxesOf = new Dictionary<WorldBlock, WorldSolid[]>();      // without the trees that are not shown
        private Vector3 last = new Vector3(0f, -9999f, 0f);
        private int mark;

        public WorldSolids(WorldMap world, WorldWoods forest, Transform root)
        {
            map = world; woods = forest;
            parent = new GameObject("Solid things").transform;
            parent.SetParent(root, false);
            GameObject land = new GameObject("Land");
            land.transform.SetParent(parent, false);
            land.transform.localPosition = new Vector3(WorldData.West, WorldMap.LandBottom, WorldData.South);
            land.AddComponent<TerrainCollider>().terrainData = world.data.land;
            GameObject surface = new GameObject("Water");
            surface.layer = WaterLayer;
            water = surface.transform;
            water.SetParent(parent, false);
            surface.AddComponent<BoxCollider>().size = new Vector3(WaterSize, 1f, WaterSize);
            for (int k = 0; k < world.items.Count; k++) {
                Rect a = world.items[k].area;
                for (int j = WorldMap.FieldOf(a.yMin + 1f); j <= WorldMap.FieldOf(a.yMax - 1f); j++)
                    for (int i = WorldMap.FieldOf(a.xMin + 1f); i <= WorldMap.FieldOf(a.xMax - 1f); i++) {
                        List<int> list; int key = j * WorldData.Fields + i;
                        if (!places.TryGetValue(key, out list)) places[key] = list = new List<int>();
                        list.Add(k);
                    }
            }
        }

        public void Follow(Vector3 aircraft, bool now)
        {
            if (!now && (aircraft - last).sqrMagnitude < Step * Step) return;
            last = aircraft;
            mark++;
            water.localPosition = new Vector3(Mathf.Round(aircraft.x / 100f) * 100f, WorldData.WaterLevel - 0.5f, Mathf.Round(aircraft.z / 100f) * 100f);
            int i0 = WorldMap.FieldOf(aircraft.x - Reach), i1 = WorldMap.FieldOf(aircraft.x + Reach), j0 = WorldMap.FieldOf(aircraft.z - Reach), j1 = WorldMap.FieldOf(aircraft.z + Reach);
            old.Clear();
            foreach (KeyValuePair<WorldItem, MeshCollider> item in grounds) if (WorldLand.Distance(item.Key.area, aircraft) > Reach * 1.5f) old.Add(item.Key);
            foreach (WorldItem item in old) { MeshCollider surface = grounds[item]; surface.gameObject.SetActive(false); freeGrounds.Push(surface); grounds.Remove(item); }
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++) {
                    List<int> list;
                    if (!places.TryGetValue(j * WorldData.Fields + i, out list)) continue;
                    foreach (int k in list) { AddGround(map.items[k], aircraft); AddBoxes(map.items[k], k, aircraft); }
                }
            woods.Around(aircraft, Reach, trees);
            foreach (WoodTree tree in trees)
                AddBox(-1L - ((long)Mathf.RoundToInt((tree.foot.x + 20000f) * 50f) * 2000000L + Mathf.RoundToInt((tree.foot.z + 20000f) * 50f)), TreeShapes.Solid(tree.kind, tree.foot, tree.turn, tree.size), Vector3.zero, 0);
            oldBoxes.Clear();
            foreach (KeyValuePair<long, Used> item in boxes) if (item.Value.mark != mark) oldBoxes.Add(item.Key);
            foreach (long key in oldBoxes) { BoxCollider box = boxes[key].box; box.gameObject.SetActive(false); freeBoxes.Push(box); boxes.Remove(key); }
        }

        private void AddGround(WorldItem item, Vector3 aircraft)
        {
            if (item.block.ground == null || grounds.ContainsKey(item) || WorldLand.Distance(item.area, aircraft) > Reach) return;
            MeshCollider surface = freeGrounds.Count > 0 ? freeGrounds.Pop() : null;
            if (surface == null) {
                GameObject holder = new GameObject("Ground");
                holder.transform.SetParent(parent, false);
                surface = holder.AddComponent<MeshCollider>();
            }
            surface.transform.localPosition = item.place; surface.transform.localRotation = item.Rotation;
            surface.sharedMesh = item.block.ground;
            surface.gameObject.SetActive(true);
            grounds[item] = surface;
        }

        private WorldSolid[] SolidsOf(WorldBlock block)
        {
            if (map.trees >= 1f || block.cards == null) return block.solids;
            WorldSolid[] left;
            if (boxesOf.TryGetValue(block, out left)) return left;
            Vector3[] points = block.cards.vertices; List<Vector4> tree = new List<Vector4>(); block.cards.GetUVs(1, tree);
            List<WorldSolid> list = new List<WorldSolid>(block.solids);
            for (int i = 0; i < points.Length; i++) {
                if (TreeShapes.Shown(tree[i].w, map.trees)) continue;
                float x = points[i].x - tree[i].y, z = points[i].z - tree[i].z, low = points[i].y - tree[i].x;      // foot of the tree
                list.RemoveAll(delegate(WorldSolid s) { return Mathf.Abs(s.centre.x - x) < 0.02f && Mathf.Abs(s.centre.z - z) < 0.02f && s.centre.y > low + 0.2f; });
            }
            return boxesOf[block] = list.ToArray();
        }

        private void AddBoxes(WorldItem item, int number, Vector3 aircraft)
        {
            WorldSolid[] solids = SolidsOf(item.block);
            Quaternion turn = item.Rotation;
            Vector3 there = Quaternion.Inverse(turn) * (aircraft - item.place);
            for (int i = 0; i < solids.Length; i++) {
                Vector3 way = solids[i].centre - there, half = solids[i].size * 0.5f;
                float wide = Mathf.Sqrt(half.x * half.x + half.z * half.z) + Reach;
                if (way.x * way.x + way.z * way.z > wide * wide || Mathf.Abs(way.y) > half.y + Reach) continue;
                AddBox(number * 10000L + i, solids[i], item.place, item.turn);
            }
        }

        private void AddBox(long key, WorldSolid solid, Vector3 place, int turn)
        {
            Used used;
            if (!boxes.TryGetValue(key, out used)) {
                used.box = freeBoxes.Count > 0 ? freeBoxes.Pop() : null;
                if (used.box == null) {
                    GameObject holder = new GameObject("Box");
                    holder.transform.SetParent(parent, false);
                    used.box = holder.AddComponent<BoxCollider>();
                }
                Transform t = used.box.transform;
                t.localPosition = place + Quaternion.Euler(0f, turn * 90f, 0f) * solid.centre;
                t.localRotation = Quaternion.Euler(0f, turn * 90f + solid.turn, 0f);
                used.box.size = solid.size;
                used.box.gameObject.SetActive(true);
            }
            used.mark = mark;
            boxes[key] = used;
        }
    }
}
