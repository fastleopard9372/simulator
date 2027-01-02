using System.Collections.Generic;
using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    public struct WoodTree
    {
        public WorldTree kind;
        public Vector3 foot;
        public float turn, size;
    }

    // Trees on the open land. Their places come from the map, so they are always the same.
    // The woods around the camera are pictures of trees; the nearest trees are real.
    public sealed class WorldWoods
    {
        private const int Wide = 2, Cells = WorldData.Fields / Wide;        // pieces of 160 x 160 m
        private const int CellsPerFrame = 14;

        private sealed class Grove { public Mesh mesh; public GameObject holder; }

        private readonly WorldMap map;
        private readonly Transform parent;
        private readonly Material pictures, real;
        private readonly MeshParts parts = new MeshParts();
        private readonly Dictionary<int, Grove> groves = new Dictionary<int, Grove>();
        private readonly List<int> old = new List<int>();
        private readonly List<WoodTree> trees = new List<WoodTree>();
        private readonly List<MeshRenderer> models = new List<MeshRenderer>();
        private readonly MaterialPropertyBlock look = new MaterialPropertyBlock();
        private readonly WorldRoads roads;
        private readonly int[] random = new int[1];
        private int next;
        private Vector3 lastPlace = new Vector3(0f, -9999f, 0f);
        private float range = 600f, near = 22f;

        public WorldWoods(WorldMap world, WorldRoads ways, Transform root)
        {
            map = world; roads = ways; parent = root;
            pictures = new Material(world.data.foliage); real = new Material(world.data.foliage);
            SetRange(range, near);
        }

        // range: pictures of trees; close: real trees.
        public void SetRange(float far, float close)
        {
            range = far; near = close;
            pictures.SetFloat("_Near", near); real.SetFloat("_Near", near);
            lastPlace.y = -9999f;
        }

        public void Release() { WorldStreamer.Remove(pictures); WorldStreamer.Remove(real); }

        private float Next()
        {
            random[0] = random[0] * 1103515245 + 12345;
            return ((random[0] >> 8) & 0xffff) / 65536f;
        }

        // All trees of one field of 80 x 80 m.
        public void TreesOn(int i, int j, List<WoodTree> list)
        {
            if (i < 0 || j < 0 || i >= WorldData.Fields || j >= WorldData.Fields || map.Covered(i, j)) return;
            float wanted = map.Zone(i, j).trees * map.trees;
            if (wanted <= 0f) return;
            random[0] = i * 73856093 ^ j * 19349663;
            Next(); Next();
            int count = (int)(wanted + Next());
            float west = WorldData.West + i * WorldData.Field, south = WorldData.South + j * WorldData.Field;
            bool cityBeside = map.Covered(i - 1, j) || map.Covered(i + 1, j) || map.Covered(i, j - 1) || map.Covered(i, j + 1);
            for (int k = 0; k < count; k++) {
                float u = Next(), v = Next(), which = Next(), size = Next(), turn = Next();
                float x = west + u * WorldData.Field, z = south + v * WorldData.Field;
                if (cityBeside && NearStreet(i, j, u, v) || roads.Near(x, z, 9f) || Cleared(x, z)) continue;
                float y = map.Height(x, z);
                if (y < WorldData.WaterLevel + 0.6f || map.Normal(x, z).y < 0.72f) continue;
                WorldTree kind = Kind(y, which);
                if (kind == null) continue;
                WoodTree tree = new WoodTree();
                tree.kind = kind; tree.foot = new Vector3(x, y - 0.12f, z); tree.turn = turn * 360f; tree.size = 0.75f + 0.55f * size;
                list.Add(tree);
            }
        }

        private bool NearStreet(int i, int j, float u, float v)
        {
            return u < 0.18f && map.Covered(i - 1, j) || u > 0.82f && map.Covered(i + 1, j) || v < 0.18f && map.Covered(i, j - 1) || v > 0.82f && map.Covered(i, j + 1);
        }

        private bool Cleared(float x, float z)
        {
            foreach (WorldSite site in map.data.sites) {
                Rect r = site.clear;
                if (x > site.place.x + r.xMin && x < site.place.x + r.xMax && z > site.place.y + r.yMin && z < site.place.y + r.yMax) return true;
            }
            return false;
        }

        // Trees with leaves in the valleys, spruces on the mountains, and a mixture between them.
        private WorldTree Kind(float height, float which)
        {
            int count = 0; WorldTree[] all = map.data.trees;
            for (int i = 0; i < all.Length; i++) if (height < all[i].highest && height > all[i].lowest) count++;
            int wanted = (int)(which * count);
            for (int i = 0; i < all.Length; i++) if (height < all[i].highest && height > all[i].lowest && wanted-- == 0) return all[i];
            return null;
        }

        // ---- pictures of trees ----

        public void Follow(Vector3 camera, bool all)
        {
            ShowRealTrees(camera);
            float lift = Mathf.Max(0f, camera.y - map.Height(camera.x, camera.z) - 60f), reach = Mathf.Sqrt(Mathf.Max(0f, range * range - lift * lift));
            const float size = Wide * WorldData.Field;
            int first = Mathf.Clamp(Mathf.FloorToInt((camera.x - reach - WorldData.West) / size), 0, Cells - 1), last = Mathf.Clamp(Mathf.FloorToInt((camera.x + reach - WorldData.West) / size), 0, Cells - 1);
            int low = Mathf.Clamp(Mathf.FloorToInt((camera.z - reach - WorldData.South) / size), 0, Cells - 1), high = Mathf.Clamp(Mathf.FloorToInt((camera.z + reach - WorldData.South) / size), 0, Cells - 1);
            int wide = last - first + 1, total = wide * (high - low + 1);
            for (int k = 0; k < (all ? total : CellsPerFrame); k++) {
                next = (next + 1) % total;
                int x = first + next % wide, z = low + next / wide, key = z * Cells + x;
                if (groves.ContainsKey(key) || WorldLand.Distance(Area(x, z), camera) > reach) continue;
                Build(x, z, key);
                if (!all) break;                            // one piece in each frame
            }
            // Old pieces go away.
            old.Clear();
            foreach (KeyValuePair<int, Grove> item in groves)
                if (WorldLand.Distance(Area(item.Key % Cells, item.Key / Cells), camera) > reach + 120f) old.Add(item.Key);
            foreach (int key in old) {
                Grove grove = groves[key];
                if (grove.mesh != null) { WorldStreamer.Remove(grove.mesh); WorldStreamer.Remove(grove.holder); }
                groves.Remove(key);
            }
        }

        private static Rect Area(int x, int z)
        {
            const float size = Wide * WorldData.Field;
            return new Rect(WorldData.West + x * size, WorldData.South + z * size, size, size);
        }

        private void Build(int x, int z, int key)
        {
            Grove grove = new Grove();
            groves[key] = grove;
            trees.Clear();
            for (int j = 0; j < Wide; j++) for (int i = 0; i < Wide; i++) TreesOn(x * Wide + i, z * Wide + j, trees);
            if (trees.Count == 0) return;
            Rect area = Area(x, z);
            Vector3 middle = new Vector3(area.center.x, 0f, area.center.y);
            parts.Clear();
            foreach (WoodTree tree in trees) TreeShapes.AddCard(parts, tree.kind, tree.foot - middle, tree.turn, tree.size, TreeShapes.Tint(tree.foot));
            grove.mesh = new Mesh();
            grove.mesh.name = "Wood " + x + " " + z;
            parts.Fill(grove.mesh, true);
            grove.mesh.UploadMeshData(true);
            MeshRenderer shown = WorldLand.Part(grove.mesh.name, parent, pictures);
            shown.GetComponent<MeshFilter>().sharedMesh = grove.mesh;
            shown.transform.localPosition = middle;
            grove.holder = shown.gameObject;
        }

        // ---- real trees ----

        private void ShowRealTrees(Vector3 camera)
        {
            if ((camera - lastPlace).sqrMagnitude < 9f) return;
            lastPlace = camera;
            Around(camera, near + 4f, trees);
            for (int i = 0; i < Mathf.Max(trees.Count, models.Count); i++) {
                if (i == models.Count) models.Add(WorldLand.Part("Tree", parent, real));
                models[i].enabled = i < trees.Count;
                if (i >= trees.Count) continue;
                WoodTree tree = trees[i]; Transform place = models[i].transform;
                models[i].GetComponent<MeshFilter>().sharedMesh = tree.kind.model;
                place.localPosition = tree.foot; place.localRotation = Quaternion.Euler(0f, tree.turn, 0f); place.localScale = Vector3.one * tree.size;
                look.SetColor("_Tint", TreeShapes.Tint(tree.foot));
                models[i].SetPropertyBlock(look);
            }
        }

        // Trees whose foot is closer than this to a place.
        public void Around(Vector3 place, float reach, List<WoodTree> list)
        {
            list.Clear();
            int i0 = WorldMap.FieldOf(place.x - reach), i1 = WorldMap.FieldOf(place.x + reach), j0 = WorldMap.FieldOf(place.z - reach), j1 = WorldMap.FieldOf(place.z + reach);
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) TreesOn(i, j, list);
            for (int k = list.Count - 1; k >= 0; k--) {
                Vector3 way = list[k].foot - place; way.y = Mathf.Max(0f, Mathf.Abs(way.y) - 25f);
                if (way.sqrMagnitude > reach * reach) { list[k] = list[list.Count - 1]; list.RemoveAt(list.Count - 1); }
            }
        }
    }
}
