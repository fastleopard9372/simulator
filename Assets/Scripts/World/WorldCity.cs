using System.Collections.Generic;
using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // Shows the blocks of the city. The simple shapes of the whole city are always there, joined in squares of 640 x 640 m;
    // low houses and simple trees are left out where they are too small to be seen.
    // Around the camera a block gets its real houses, trees, shadows and lamps; its simple shape is then left out.
    public sealed class WorldCity
    {
        private const float Square = 320f, FarSquare = 640f, AirfieldReach = 4f;
        private const int SquaresPerFrame = 16;

        // What all blocks of one kind have in common.
        private sealed class Kind
        {
            public Material[] sheets;
            public Mesh far, crowns;
            public bool ownCrowns;              // made by this program, because some trees are left out
            public Vector3[] cardPoints, cardNormals;
            public Color32[] cardColours;
            public Vector2[] cardPicture;
            public Vector4[] cardTree;
            public int[] triangles, lowTriangles, cardTriangles;
        }

        private sealed class Shown
        {
            public WorldItem item;
            public Kind kind;
            public FarPart far;
            public int firstPoint;
            public bool near;
            public View view;
        }

        // Blocks that are looked at together, and the pictures of their trees.
        private sealed class Group
        {
            public readonly List<Shown> blocks = new List<Shown>();
            public Rect area;
            public Vector3 middle;
            public float reach = 1f;            // airfields stay sharp for a longer distance
            public Mesh cards;
            public MeshRenderer cardsShown;
        }

        // Simple shapes of many blocks in one mesh, and their simple trees in another.
        private sealed class FarPart
        {
            public readonly List<Shown> blocks = new List<Shown>();
            public Vector3 middle;
            public Rect area;
            public Mesh mesh, crowns;
            public MeshRenderer shown, crownsShown;
            public bool changed, lowHouses, noTrees;
        }

        // The objects of a block near the camera. They are used again for another block when the camera has moved on.
        private sealed class View
        {
            public Transform holder;
            public MeshRenderer body, trees, shadow, glow;
        }

        private readonly WorldData data;
        private readonly float share;           // of the trees, 0 to 1
        private readonly Transform parent;
        private readonly Dictionary<WorldBlock, Kind> kinds = new Dictionary<WorldBlock, Kind>();
        private readonly List<Group> groups = new List<Group>();
        private readonly List<FarPart> farParts = new List<FarPart>();
        private readonly Stack<View> free = new Stack<View>();
        private readonly MeshParts parts = new MeshParts();
        private readonly List<CombineInstance> joined = new List<CombineInstance>();
        private readonly Material[] cardsOnly, cardsAndShadow, buildingShadow, allShadows;
        private int next;

        // Distances in metres, set by the graphics level.
        public float near = 160f, trees = 70f, cards = 600f, shadows = 250f, leafShadows = 180f, lamps = 320f, lowHouses = 2200f, crowns = 2500f;
        public bool night;

        public WorldCity(WorldMap map, Transform root)
        {
            data = map.data; parent = root; share = map.trees;
            cardsOnly = new Material[] { data.foliage };
            cardsAndShadow = new Material[] { data.foliage, data.leafShadow };
            buildingShadow = new Material[] { data.shadow };
            allShadows = new Material[] { data.shadow, data.shadow };
            Dictionary<int, Group> found = new Dictionary<int, Group>();
            Dictionary<int, FarPart> foundFar = new Dictionary<int, FarPart>();
            foreach (WorldItem item in map.items) {
                bool field = item.area.width <= WorldData.Field && item.area.height <= WorldData.Field;
                int x = Mathf.FloorToInt((item.place.x - WorldData.West) / Square), z = Mathf.FloorToInt((item.place.z - WorldData.South) / Square);
                int key = field ? z * 1000 + x : -1 - groups.Count;
                Group group;
                if (!found.TryGetValue(key, out group)) {
                    group = new Group();
                    group.area = item.area;
                    group.middle = field ? new Vector3(WorldData.West + (x + 0.5f) * Square, 0f, WorldData.South + (z + 0.5f) * Square) : item.place;
                    group.reach = field ? 1f : AirfieldReach;
                    found[key] = group; groups.Add(group);
                }
                Shown shown = new Shown();
                shown.item = item; shown.kind = KindOf(item.block);
                group.blocks.Add(shown);
                x = Mathf.FloorToInt((item.place.x - WorldData.West) / FarSquare); z = Mathf.FloorToInt((item.place.z - WorldData.South) / FarSquare);
                if (!foundFar.TryGetValue(z * 1000 + x, out shown.far)) {
                    shown.far = new FarPart();
                    shown.far.middle = new Vector3(WorldData.West + (x + 0.5f) * FarSquare, 0f, WorldData.South + (z + 0.5f) * FarSquare);
                    shown.far.area = item.area;
                    foundFar[z * 1000 + x] = shown.far; farParts.Add(shown.far);
                }
                shown.far.blocks.Add(shown);
                shown.far.area = Both(shown.far.area, item.area);
                group.area = Both(group.area, item.area);
            }
            foreach (FarPart far in farParts) BuildFar(far);
        }

        private static Rect Both(Rect a, Rect b) { return Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax)); }

        private Kind KindOf(WorldBlock block)
        {
            Kind kind;
            if (kinds.TryGetValue(block, out kind)) return kind;
            kind = new Kind();
            kind.sheets = new Material[block.sheets.Length];
            for (int i = 0; i < kind.sheets.Length; i++) kind.sheets[i] = data.Sheet(block.sheets[i]);
            if (block.far != null) {
                kind.far = block.far; kind.triangles = block.far.GetTriangles(0);
                kind.lowTriangles = block.far.subMeshCount > 1 ? block.far.GetTriangles(1) : new int[0];
            }
            if (share <= 0f) { kinds[block] = kind; return kind; }
            kind.crowns = block.crowns;
            if (block.cards != null) {
                kind.cardPoints = block.cards.vertices; kind.cardNormals = block.cards.normals; kind.cardColours = block.cards.colors32;
                kind.cardPicture = block.cards.uv; kind.cardTriangles = block.cards.triangles;
                List<Vector4> tree = new List<Vector4>(); block.cards.GetUVs(1, tree); kind.cardTree = tree.ToArray();
                if (share < 1f) LeaveOut(kind);
            }
            kinds[block] = kind;
            return kind;
        }

        // Takes trees away: their pictures, and the simple crowns that have no tree any more.
        private void LeaveOut(Kind kind)
        {
            List<int> triangles = new List<int>();
            for (int i = 0; i < kind.cardTriangles.Length; i += 3)
                if (TreeShapes.Shown(kind.cardTree[kind.cardTriangles[i]].w, share)) for (int k = 0; k < 3; k++) triangles.Add(kind.cardTriangles[i + k]);
            // Only the points that are still used.
            int[] place = new int[kind.cardPoints.Length]; int count = 0;
            for (int i = 0; i < place.Length; i++) place[i] = TreeShapes.Shown(kind.cardTree[i].w, share) ? count++ : -1;
            kind.cardTriangles = triangles.ConvertAll<int>(delegate(int i) { return place[i]; }).ToArray();
            kind.cardPoints = Left(kind.cardPoints, place, count); kind.cardNormals = Left(kind.cardNormals, place, count); kind.cardColours = Left(kind.cardColours, place, count);
            kind.cardPicture = Left(kind.cardPicture, place, count); kind.cardTree = Left(kind.cardTree, place, count);
            if (kind.crowns == null) return;

            // A crown has eight points: six around the lower edge and two at the top.
            const int size = 8;
            Vector3[] points = kind.crowns.vertices; int[] old = kind.crowns.triangles;
            bool[] stays = new bool[points.Length / size];
            for (int c = 0; c < stays.Length; c++) {
                Vector3 along = (points[c * size] - points[c * size + 3]) * 0.5f, across = (points[c * size + 2] + points[c * size + 1] - points[c * size + 4] - points[c * size + 5]) * 0.5f / 1.732f;
                Vector3 middle = (points[c * size] + points[c * size + 3]) * 0.5f;
                for (int i = 0; i < count && !stays[c]; i++) {
                    Vector4 t = kind.cardTree[i]; Vector3 way = kind.cardPoints[i] - new Vector3(t.y, 0f, t.z) - middle;
                    stays[c] = Mathf.Abs(Vector3.Dot(way, along)) <= along.sqrMagnitude && Mathf.Abs(Vector3.Dot(way, across)) <= across.sqrMagnitude;
                }
            }
            place = new int[points.Length]; count = 0;
            for (int i = 0; i < place.Length; i++) place[i] = stays[i / size] ? count++ : -1;
            Mesh all = kind.crowns;
            kind.crowns = null;
            if (count == 0) return;
            triangles.Clear();
            for (int i = 0; i < old.Length; i++) if (place[old[i]] >= 0) triangles.Add(place[old[i]]);
            kind.crowns = new Mesh();
            kind.crowns.name = all.name;
            kind.crowns.vertices = Left(points, place, count); kind.crowns.normals = Left(all.normals, place, count);
            kind.crowns.colors32 = Left(all.colors32, place, count); kind.crowns.uv = Left(all.uv, place, count);
            kind.crowns.triangles = triangles.ToArray();
            kind.ownCrowns = true;
        }

        private static T[] Left<T>(T[] all, int[] place, int count)
        {
            T[] left = new T[count];
            for (int i = 0; i < all.Length; i++) if (place[i] >= 0) left[place[i]] = all[i];
            return left;
        }

        // Frees what does not belong to the objects in the scene.
        public void Release()
        {
            foreach (Kind kind in kinds.Values) if (kind.ownCrowns) WorldStreamer.Remove(kind.crowns);
            foreach (FarPart far in farParts) { WorldStreamer.Remove(far.mesh); WorldStreamer.Remove(far.crowns); }
            foreach (Group group in groups) WorldStreamer.Remove(group.cards);
        }

        private static Vector3 Turned(Vector3 way, int turn)
        {
            return turn == 0 ? way : turn == 1 ? new Vector3(way.z, way.y, -way.x) : turn == 2 ? new Vector3(-way.x, way.y, -way.z) : new Vector3(-way.z, way.y, way.x);
        }

        // ---- the whole city as simple shapes ----

        private void BuildFar(FarPart far)
        {
            joined.Clear();
            int points = 0;
            foreach (Shown shown in far.blocks) {
                shown.firstPoint = points;
                if (shown.kind.far == null) continue;
                Join(shown, shown.kind.far, far.middle);
                points += shown.kind.far.vertexCount;
            }
            if (points == 0) return;
            far.mesh = Joined("City " + far.middle.x + " " + far.middle.z);
            far.mesh.MarkDynamic();
            RefreshTriangles(far);
            far.shown = WorldLand.Part(far.mesh.name, parent, data.far);
            far.shown.transform.localPosition = far.middle;
            far.shown.GetComponent<MeshFilter>().sharedMesh = far.mesh;
        }

        private void Join(Shown shown, Mesh mesh, Vector3 middle)
        {
            CombineInstance piece = new CombineInstance();
            piece.mesh = mesh;
            piece.transform = Matrix4x4.TRS(shown.item.place - middle, shown.item.Rotation, Vector3.one);
            joined.Add(piece);
        }

        // All points of the meshes one after the other, but only the triangles of their first parts.
        private Mesh Joined(string name)
        {
            Mesh mesh = new Mesh();
            mesh.name = name;
            mesh.CombineMeshes(joined.ToArray(), true, true, false);
            mesh.RecalculateBounds();
            return mesh;
        }

        private void AddTriangles(Shown shown)
        {
            Add(shown.kind.triangles, shown.firstPoint);
            if (shown.far.lowHouses) Add(shown.kind.lowTriangles, shown.firstPoint);
        }

        private void Add(int[] from, int first)
        {
            List<int> list = parts.Triangles(0);
            for (int i = 0; i < from.Length; i++) list.Add(from[i] + first);
        }

        // Low houses come and go with the distance. Simple trees are built when the square comes into their range.
        private void FollowFar(Vector3 camera, bool all)
        {
            bool built = false;
            foreach (FarPart far in farParts) {
                float way = Distance(far.area, camera);
                if (Within(way, lowHouses, far.lowHouses) != far.lowHouses) { far.lowHouses = !far.lowHouses; far.changed = true; }
                if (far.crowns == null) { if (way < crowns && !far.noTrees && (all || !built)) { BuildCrowns(far); built = true; } }
                else if (way > crowns * 1.1f) { WorldStreamer.Remove(far.crowns); WorldStreamer.Remove(far.crownsShown.gameObject); far.crowns = null; far.crownsShown = null; }
                if (far.changed) RefreshFar(far);
            }
        }

        private void BuildCrowns(FarPart far)
        {
            joined.Clear();
            foreach (Shown shown in far.blocks) if (shown.kind.crowns != null) Join(shown, shown.kind.crowns, far.middle);
            far.noTrees = joined.Count == 0;
            if (far.noTrees) return;
            far.crowns = Joined("Far trees " + far.middle.x + " " + far.middle.z);
            far.crowns.UploadMeshData(true);
            far.crownsShown = WorldLand.Part(far.crowns.name, parent, data.farTrees);
            far.crownsShown.transform.localPosition = far.middle;
            far.crownsShown.GetComponent<MeshFilter>().sharedMesh = far.crowns;
        }

        // Leaves out the blocks that are shown with their real houses.
        private void RefreshFar(FarPart far)
        {
            far.changed = false;
            if (far.mesh != null) RefreshTriangles(far);
        }

        private void RefreshTriangles(FarPart far)
        {
            parts.Clear();
            foreach (Shown shown in far.blocks) if (!shown.near && shown.kind.far != null) AddTriangles(shown);
            List<int> list = parts.Triangles(0);
            if (far.shown != null) far.shown.enabled = list.Count > 0;
            if (list.Count > 0) far.mesh.SetTriangles(list, 0, false);
        }

        // ---- blocks around the camera ----

        // Looks at some squares in each frame. With all = true everything around the camera is ready afterwards.
        public void Follow(Vector3 camera, bool all)
        {
            float widest = Mathf.Max(near, Mathf.Max(shadows, night ? lamps : 0f)) * 1.1f;
            for (int k = 0; k < (all ? groups.Count : SquaresPerFrame); k++) {
                next = (next + 1) % groups.Count;
                Group group = groups[next];
                float way = Distance(group.area, camera);
                bool built = ShowCards(group, way);
                foreach (Shown shown in group.blocks) {
                    if (way > widest * group.reach) { if (shown.view != null) Release(shown); }
                    else Show(shown, Distance(shown.item.area, camera) / group.reach, widest);
                }
                if (built && !all) break;                   // building the pictures of trees is enough work for one frame
            }
            FollowFar(camera, all);
        }

        private static float Distance(Rect area, Vector3 camera)
        {
            float flat = WorldLand.Distance(area, camera), up = Mathf.Max(0f, camera.y - 30f);
            return Mathf.Sqrt(flat * flat + up * up);
        }

        // A thing that is shown goes away a little later than it came, so nothing flickers at the limit.
        private static bool Within(float way, float limit, bool now) { return way < (now ? limit * 1.1f : limit); }

        private void Show(Shown shown, float way, float widest)
        {
            if (shown.view == null) {
                if (way > widest / 1.1f) return;
                shown.view = free.Count > 0 ? free.Pop() : NewView();
                WorldBlock block = shown.item.block; View v = shown.view;
                v.holder.localPosition = shown.item.place; v.holder.localRotation = shown.item.Rotation;
                Use(v.body, block.near); v.body.sharedMaterials = shown.kind.sheets;
                Use(v.trees, share > 0f ? block.trees : null); Use(v.shadow, block.shadow); Use(v.glow, block.glow);
                v.holder.gameObject.SetActive(true);
            } else if (way > widest) { Release(shown); return; }
            View view = shown.view;
            bool real = Within(way, near, shown.near);
            shown.far.changed |= real != shown.near;             // the simple shape has to go or come back
            shown.near = real;
            view.body.enabled = real && shown.item.block.near != null;
            Switch(view.trees, Within(way, trees + 4f, view.trees.enabled));
            bool shadow = Within(way, shadows, view.shadow.enabled);
            Switch(view.shadow, shadow);
            if (shadow) { Material[] list = real && way < 60f && shown.item.block.shadow != null && shown.item.block.shadow.subMeshCount > 1 ? allShadows : buildingShadow; if (view.shadow.sharedMaterials.Length != list.Length) view.shadow.sharedMaterials = list; }
            Switch(view.glow, night && Within(way, lamps, view.glow.enabled));
        }

        private static void Use(MeshRenderer shown, Mesh mesh) { shown.GetComponent<MeshFilter>().sharedMesh = mesh; shown.enabled = false; }
        private static void Switch(MeshRenderer shown, bool on) { shown.enabled = on && shown.GetComponent<MeshFilter>().sharedMesh != null; }

        private View NewView()
        {
            View view = new View();
            view.holder = new GameObject("Block").transform;
            view.holder.SetParent(parent, false);
            view.body = WorldLand.Part("Houses and ground", view.holder, null);
            view.trees = WorldLand.Part("Trees", view.holder, data.foliage);
            view.shadow = WorldLand.Part("Shadow", view.holder, data.shadow);
            view.glow = WorldLand.Part("Lamps", view.holder, data.glow);
            return view;
        }

        private void Release(Shown shown)
        {
            shown.view.holder.gameObject.SetActive(false);
            free.Push(shown.view);
            shown.far.changed |= shown.near;
            shown.view = null; shown.near = false;
        }

        // ---- pictures of the trees ----

        private bool ShowCards(Group group, float way)
        {
            if (group.cards == null) {
                if (way > cards || !BuildCards(group)) return false;
                ShowLeafShadow(group, way);
                return true;
            }
            if (way > cards * 1.15f) {
                WorldStreamer.Remove(group.cards); WorldStreamer.Remove(group.cardsShown.gameObject);
                group.cards = null; group.cardsShown = null;
                return false;
            }
            ShowLeafShadow(group, way);
            return false;
        }

        private void ShowLeafShadow(Group group, float way)
        {
            Material[] list = way < leafShadows ? cardsAndShadow : cardsOnly;
            if (group.cardsShown.sharedMaterials.Length != list.Length) group.cardsShown.sharedMaterials = list;
        }

        private bool BuildCards(Group group)
        {
            parts.Clear();
            foreach (Shown shown in group.blocks) {
                Kind kind = shown.kind;
                if (kind.cardPoints == null) continue;
                Vector3 place = shown.item.place - group.middle; int first = parts.Count, turn = shown.item.turn;
                for (int i = 0; i < kind.cardPoints.Length; i++) {
                    parts.points.Add(Turned(kind.cardPoints[i], turn) + place);
                    parts.normals.Add(Turned(kind.cardNormals[i], turn));
                    Vector4 t = kind.cardTree[i]; Vector3 side = Turned(new Vector3(t.y, 0f, t.z), turn);
                    parts.tree.Add(new Vector4(t.x, side.x, side.z, t.w));
                }
                parts.colours.AddRange(kind.cardColours);
                parts.picture.AddRange(kind.cardPicture);
                List<int> list = parts.Triangles(0);
                for (int i = 0; i < kind.cardTriangles.Length; i++) list.Add(kind.cardTriangles[i] + first);
            }
            if (parts.Count == 0) return false;
            group.cards = new Mesh();
            group.cards.name = "Trees " + group.middle.x + " " + group.middle.z;
            parts.Fill(group.cards, true);
            Bounds bounds = group.cards.bounds; bounds.Expand(new Vector3(80f, 0f, 80f)); group.cards.bounds = bounds;       // room for the shadows
            group.cards.UploadMeshData(true);
            group.cardsShown = WorldLand.Part(group.cards.name, parent, data.foliage);
            group.cardsShown.transform.localPosition = group.middle;
            group.cardsShown.GetComponent<MeshFilter>().sharedMesh = group.cards;
            return true;
        }
    }
}
