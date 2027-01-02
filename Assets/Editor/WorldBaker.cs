using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UAVSimulator.WorldSystem;

// Makes the files in Assets/World/Baked from the block prefabs in Assets/World/Blocks:
// one mesh for everything near, one for the trees, simple shapes and a picture from above for the distance, shadows, lamp light and collision boxes.
public static class WorldBaker
{
    private const string Blocks = WorldFiles.Root + "Blocks/", Baked = WorldFiles.Root + "Baked/";
    private const int Field = 256, Sheet = 2048, WallRows = 512;       // pixels in the picture CityFar.png
    private const int BakeLayer = 31, Finer = 4;
    private static readonly Vector3 Water = new Vector3(0.20f, 0.27f, 0.26f);      // the same colour as in TopView.shader
    private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
    private static readonly Dictionary<string, Color> leafColours = new Dictionary<string, Color>();
    private static Mesh simpleHedge;
    private static WorldData world;
    private static WorldModels models;

    [MenuItem("UAV Simulator/World/Bake Blocks")]
    public static void BakeAll()
    {
        world = AssetDatabase.LoadAssetAtPath<WorldData>(WorldFiles.Root + "World.asset");
        models = AssetDatabase.LoadAssetAtPath<WorldModels>(WorldFiles.Root + "Models/Models.asset");
        if (world == null || models == null) { Debug.LogError("Run UAV Simulator > World > Create Missing Files first."); return; }
        ReadModels();
        leafColours.Clear();
        BakeWoodTrees();
        Texture2D picture = StartPicture();
        string[] files = Directory.GetFiles(Blocks, "*.prefab");
        try {
            for (int i = 0; i < files.Length; i++) {
                string name = Path.GetFileNameWithoutExtension(files[i]);
                if (!UnityEditorInternal.InternalEditorUtility.inBatchMode) EditorUtility.DisplayProgressBar("Bake blocks", name, (float)i / files.Length);
                Bake(AssetDatabase.LoadAssetAtPath<GameObject>(Blocks + name + ".prefab"), picture);
            }
        } finally { EditorUtility.ClearProgressBar(); }
        File.WriteAllBytes(WorldFiles.FarPicture, picture.EncodeToPNG());
        Object.DestroyImmediate(picture);
        AssetDatabase.ImportAsset(WorldFiles.FarPicture);
        WorldFiles.SetUpPicture(WorldFiles.FarPicture);
        AssetDatabase.SaveAssets();
        Debug.Log("Baked " + files.Length + " blocks.");
    }

    // ---- models ----

    private static void ReadModels()
    {
        meshes.Clear();
        foreach (string file in Directory.GetFiles(WorldFiles.Root + "Models", "*.fbx"))
            foreach (Object item in AssetDatabase.LoadAllAssetsAtPath(file.Replace('\\', '/')))
                if (item is Mesh) meshes[item.name] = (Mesh)item;
    }

    private struct Part
    {
        public Mesh mesh;
        public Material[] materials;
        public Matrix4x4 place;
        public Color tint;
        public string Name { get { return mesh.name; } }
        public bool IsGround { get { return mesh.name.EndsWith("Ground"); } }
        public bool IsTree { get { return materials[0] != null && materials[0].name == "Foliage"; } }
        public Vector3 Foot { get { return place.MultiplyPoint3x4(Vector3.zero); } }
        public Vector3 Scale { get { return new Vector3(place.GetColumn(0).magnitude, place.GetColumn(1).magnitude, place.GetColumn(2).magnitude); } }
        public float Turn { get { return Mathf.Atan2(place.m02, place.m22) * Mathf.Rad2Deg; } }
    }

    private static List<Part> Parts(GameObject prefab)
    {
        List<Part> parts = new List<Part>();
        foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true)) {
            MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
            if (filter.sharedMesh == null || renderer == null) continue;
            Part part = new Part();
            part.mesh = filter.sharedMesh;
            part.materials = renderer.sharedMaterials;
            part.place = prefab.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            WorldPart look = filter.GetComponent<WorldPart>();
            part.tint = look == null ? Color.white : look.tint;
            parts.Add(part);
        }
        return parts;
    }

    // ---- one block ----

    private static void Bake(GameObject prefab, Texture2D picture)
    {
        WorldBlockPlan plan = prefab.GetComponent<WorldBlockPlan>();
        if (plan == null) { Debug.LogWarning(prefab.name + " has no WorldBlockPlan."); return; }
        string path = Baked + prefab.name + ".asset";
        WorldBlock block = AssetDatabase.LoadAssetAtPath<WorldBlock>(path);
        if (block == null) {
            block = ScriptableObject.CreateInstance<WorldBlock>();
            AssetDatabase.CreateAsset(block, path);
        }
        List<Part> parts = Parts(prefab);
        block.area = plan.area;
        block.street = (bool[])plan.street.Clone();
        block.picture = new Rect(plan.pictureField % 8 * Field / (float)Sheet, (WallRows + plan.pictureField / 8 * Field) / (float)Sheet, plan.fieldsWide * Field / (float)Sheet, plan.fieldsHigh * Field / (float)Sheet);
        BakeNear(block, parts);
        BakeTrees(block, parts);
        BakeFar(block, parts, plan);
        BakeShadow(block, parts);
        BakeGlow(block, parts);
        BakeSolids(block, parts);
        PaintFromAbove(prefab, plan, parts, picture);
        EditorUtility.SetDirty(block);
    }

    // Keeps the mesh object when there is one, so nothing that uses it loses it.
    private static Mesh Store(WorldBlock block, Mesh mesh, string name, MeshParts parts, bool readable)
    {
        if (parts.Count == 0) {
            if (mesh != null) Object.DestroyImmediate(mesh, true);
            return null;
        }
        if (parts.Count > 65000) Debug.LogError(block.name + " " + name + " has too many points: " + parts.Count);
        if (mesh == null) { mesh = new Mesh(); AssetDatabase.AddObjectToAsset(mesh, block); }
        mesh.name = block.name + " " + name;
        parts.Fill(mesh, true);
        mesh.RecalculateBounds();
        SerializedObject file = new SerializedObject(mesh);
        file.FindProperty("m_IsReadable").boolValue = readable;
        file.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    private static Color32 Tinted(Color32 colour, Color tint) { return new Color(colour.r / 255f * tint.r, colour.g / 255f * tint.g, colour.b / 255f * tint.b, colour.a / 255f); }

    // Copies the triangles of one material and returns how many points were added.
    private static void Copy(Part part, int submesh, MeshParts to, int target)
    {
        Vector3[] points = part.mesh.vertices, normals = part.mesh.normals; Vector2[] uv = part.mesh.uv; Color32[] colours = part.mesh.colors32;
        Dictionary<int, int> used = new Dictionary<int, int>();
        Matrix4x4 turn = part.place.inverse.transpose;
        List<int> list = to.Triangles(target);
        foreach (int i in part.mesh.GetTriangles(submesh)) {
            int k;
            if (!used.TryGetValue(i, out k)) {
                k = to.Count; used[i] = k;
                to.points.Add(part.place.MultiplyPoint3x4(points[i]));
                to.normals.Add(turn.MultiplyVector(normals[i]).normalized);
                to.picture.Add(uv[i]);
                to.colours.Add(Tinted(colours.Length > 0 ? colours[i] : new Color32(255, 255, 255, 255), part.tint));
            }
            list.Add(k);
        }
    }

    private static int SheetOf(Material material)
    {
        string name = material == null ? "" : material.name;
        return name == "CityGround" ? 1 : name == "CityAirfield" ? 2 : name == "CityWater" ? 3 : 0;
    }

    private static void BakeNear(WorldBlock block, List<Part> parts)
    {
        MeshParts mesh = new MeshParts();
        List<WorldSheet> sheets = new List<WorldSheet>();
        for (int sheet = 0; sheet < 4; sheet++) {
            int target = sheets.Count, before = mesh.Count;
            foreach (Part part in parts) if (!part.IsTree)
                for (int i = 0; i < part.mesh.subMeshCount; i++) if (SheetOf(part.materials[i]) == sheet) Copy(part, i, mesh, target);
            if (mesh.Count > before) sheets.Add((WorldSheet)sheet);
        }
        block.near = Store(block, block.near, "near", mesh, false);
        block.sheets = sheets.ToArray();
    }

    private static void BakeTrees(WorldBlock block, List<Part> parts)
    {
        MeshParts trees = new MeshParts(), cards = new MeshParts();
        foreach (Part item in parts) if (item.IsTree) {
            Part part = item;
            Color tint = TreeShapes.Tint(part.Foot);
            part.tint = new Color(part.tint.r * tint.r, part.tint.g * tint.g, part.tint.b * tint.b);
            float chance = part.Name == "Hedge" ? 0f : TreeShapes.Chance(part.Foot);       // a hedge with holes looks wrong
            AddTree(part, trees, TreeShapes.Mark(false, chance));
            WorldTree kind = world.Tree(part.Name);
            if (kind == null) { if (part.Name == "Hedge") part.mesh = SimpleHedge(part.mesh); AddTree(part, cards, TreeShapes.Mark(true, chance)); }
            else TreeShapes.AddCard(cards, kind, part.Foot, part.Turn, part.Scale.y, part.tint, chance);
        }
        block.trees = Store(block, block.trees, "trees", trees, false);
        block.cards = Store(block, block.cards, "cards", cards, true);
    }

    // A hedge for the distance: two sides and the top, made from the middle third of the model.
    private static Mesh SimpleHedge(Mesh hedge)
    {
        if (simpleHedge != null) return simpleHedge;
        Vector3[] points = hedge.vertices;
        float third = hedge.bounds.extents.x / 3f * 1.02f;
        List<int> triangles = new List<int>(); int[] all = hedge.triangles;
        for (int i = 0; i < all.Length; i += 3)
            if (Mathf.Abs(points[all[i]].x) < third && Mathf.Abs(points[all[i + 1]].x) < third && Mathf.Abs(points[all[i + 2]].x) < third) { triangles.Add(all[i]); triangles.Add(all[i + 1]); triangles.Add(all[i + 2]); }
        for (int i = 0; i < points.Length; i++) points[i].x *= 3f;
        simpleHedge = Object.Instantiate(hedge);
        simpleHedge.name = "Hedge"; simpleHedge.vertices = points; simpleHedge.triangles = triangles.ToArray();
        return simpleHedge;
    }

    // Single trees for the woods, with the way to their foot in every point.
    private static void BakeWoodTrees()
    {
        foreach (WorldTree kind in world.trees) {
            Mesh model;
            if (!meshes.TryGetValue(kind.name, out model)) { Debug.LogError("Missing tree " + kind.name); continue; }
            Part part = new Part();
            part.mesh = model; part.place = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0f, 180f, 0f), Vector3.one); part.tint = Color.white;
            MeshParts parts = new MeshParts();
            AddTree(part, parts, 0f);
            string path = Baked + "Tree " + kind.name + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.name = "Tree " + kind.name;
            parts.Fill(mesh, true);
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            EditorUtility.SetDirty(mesh);
            kind.model = mesh;
        }
        EditorUtility.SetDirty(world);
    }

    private static void AddTree(Part part, MeshParts to, float mark)
    {
        int first = to.Count;
        for (int i = 0; i < part.mesh.subMeshCount; i++) Copy(part, i, to, 0);
        for (int i = first; i < to.Count; i++) {
            Vector3 way = to.points[i] - part.Foot;
            to.tree.Add(new Vector4(way.y, way.x, way.z, mark));
        }
    }

    // ---- simple shapes for the distance ----

    private static void BakeFar(WorldBlock block, List<Part> parts, WorldBlockPlan plan)
    {
        const float low = 13f;                              // lower buildings are only shown up to a middle distance
        MeshParts mesh = new MeshParts(), crowns = new MeshParts();
        mesh.Triangles(1);
        bool groundDone = false;
        foreach (Part item in parts) {
            Part part = item; Mesh simple;
            if (part.IsTree) continue;
            if (!meshes.TryGetValue(part.Name + "_far", out simple)) {
                if (!part.IsGround || HasStreet(plan)) continue;
                AddFromAbove(part, mesh, plan);             // small pieces of ground on open land
                groundDone = true;
                continue;
            }
            if (part.IsGround) groundDone = true;
            part.mesh = simple;
            bool small = !part.IsGround && simple.bounds.size.y * part.Scale.y < low;
            for (int i = 0; i < simple.subMeshCount; i++) {
                int first = mesh.Count;
                Copy(part, i, mesh, small ? 1 : 0);
                if (simple.subMeshCount == 1 ? part.IsGround : i == simple.subMeshCount - 1) FromAbove(mesh, first, plan);
            }
        }
        if (!groundDone) {
            int first = mesh.Count; Rect a = plan.area; const float y = 0.1f;
            mesh.Quad(0, new Vector3(a.xMin, y, a.yMin), new Vector3(a.xMin, y, a.yMax), new Vector3(a.xMax, y, a.yMax), new Vector3(a.xMax, y, a.yMin),
                Vector3.up, new Color32(255, 255, 255, 0), new Rect());
            FromAbove(mesh, first, plan);
        }
        AddCrowns(parts, crowns);
        block.far = Store(block, block.far, "far", mesh, true);
        block.crowns = Store(block, block.crowns, "crowns", crowns, true);
    }

    // Trees behind the pictures of trees: one simple crown for a group of trees that stand together.
    // The picture place holds the height above the ground: FarTrees.shader lets them grow at the right distance.
    private static void AddCrowns(List<Part> parts, MeshParts mesh)
    {
        const float smallest = 2.5f;
        List<Part> trees = new List<Part>();
        foreach (Part part in parts) {
            WorldTree kind = part.IsTree ? world.Tree(part.Name) : null;
            if (kind != null && kind.height * part.Scale.y > smallest) trees.Add(part);
        }
        if (trees.Count > 0) AddCrown(trees, mesh);
    }

    // Lays a long round shape around the trees. When too much of it is empty, the group is divided in two.
    private static void AddCrown(List<Part> trees, MeshParts mesh)
    {
        const float longest = 13f, empty = 2.6f;
        Vector3 middle = Vector3.zero; float high = 0f, filled = 0f; Color colour = Color.black;
        foreach (Part tree in trees) {
            WorldTree kind = world.Tree(tree.Name); Color tint = TreeShapes.Tint(tree.Foot) * LeafColour(kind) * tree.tint;
            middle += tree.Foot; high += kind.height * tree.Scale.y; filled += Mathf.Pow(kind.width * tree.Scale.y * 0.5f, 2f);
            colour += tint;
        }
        middle /= trees.Count; high /= trees.Count; colour *= 1f / trees.Count;
        float xx = 0f, zz = 0f, xz = 0f;
        foreach (Part tree in trees) { Vector3 way = tree.Foot - middle; xx += way.x * way.x; zz += way.z * way.z; xz += way.x * way.z; }
        float angle = 0.5f * Mathf.Atan2(2f * xz, xx - zz);
        Vector3 along = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)), across = new Vector3(-along.z, 0f, along.x);
        float length = 0f, width = 0f;
        foreach (Part tree in trees) {
            float radius = world.Tree(tree.Name).width * tree.Scale.y * 0.5f;
            length = Mathf.Max(length, Mathf.Abs(Vector3.Dot(tree.Foot - middle, along)) + radius); width = Mathf.Max(width, Mathf.Abs(Vector3.Dot(tree.Foot - middle, across)) + radius);
        }
        if (trees.Count > 1 && (length > longest || length * width > empty * filled)) {
            List<Part> one = new List<Part>(), other = new List<Part>();
            foreach (Part tree in trees) (Vector3.Dot(tree.Foot - middle, along) < 0f ? one : other).Add(tree);
            if (one.Count > 0 && other.Count > 0) { AddCrown(one, mesh); AddCrown(other, mesh); return; }
        }
        TreeShapes.AddCrown(mesh, middle, along * length, across * width, high, colour);
    }

    // Average colour of the leaves in the picture of this tree.
    private static Color LeafColour(WorldTree kind)
    {
        Color colour;
        if (leafColours.TryGetValue(kind.name, out colour)) return colour;
        Texture2D picture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        picture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(world.foliage.mainTexture)));
        float r = 0f, g = 0f, b = 0f, all = 0f;
        foreach (Color c in picture.GetPixels((int)(kind.side.x * picture.width), (int)(kind.side.y * picture.height), (int)(kind.side.width * picture.width), (int)(kind.side.height * picture.height)))
            if (c.a > 0.4f) { r += c.r; g += c.g; b += c.b; all += 1f; }
        Object.DestroyImmediate(picture);
        colour = new Color(r / all, g / all, b / all) * 1.12f;          // 1.12 as in Foliage.shader
        leafColours[kind.name] = colour;
        return colour;
    }

    private static bool HasStreet(WorldBlockPlan plan)
    {
        foreach (bool side in plan.street) if (side) return true;
        return false;
    }

    private static void AddFromAbove(Part part, MeshParts mesh, WorldBlockPlan plan)
    {
        for (int i = 0; i < part.mesh.subMeshCount; i++) if (SheetOf(part.materials[i]) != 0) {
            int first = mesh.Count;
            Copy(part, i, mesh, 0);
            FromAbove(mesh, first, plan);
        }
    }

    // These faces show the picture taken from above. Opacity 0 in the colour marks them; the water of the river stays a mirror.
    private static void FromAbove(MeshParts mesh, int first, WorldBlockPlan plan)
    {
        float x0 = plan.pictureField % 8 * Field, y0 = WallRows + plan.pictureField / 8 * Field;
        for (int i = first; i < mesh.Count; i++) {
            Vector3 p = mesh.points[i];
            float x = Mathf.Clamp((p.x - plan.area.xMin) / plan.area.width * plan.fieldsWide * Field, 1f, plan.fieldsWide * Field - 1f);
            float y = Mathf.Clamp((p.z - plan.area.yMin) / plan.area.height * plan.fieldsHigh * Field, 1f, plan.fieldsHigh * Field - 1f);
            mesh.picture[i] = new Vector2((x0 + x) / Sheet, (y0 + y) / Sheet);
            Color32 colour = mesh.colours[i];
            mesh.colours[i] = new Color32(colour.r, colour.g, colour.b, p.y < -1f && mesh.normals[i].y > 0.9f ? (byte)255 : (byte)0);
        }
    }

    // ---- shadows, lamps and collision ----

    private static void BakeShadow(WorldBlock block, List<Part> parts)
    {
        MeshParts mesh = new MeshParts();
        Dictionary<Vector3, int> known = new Dictionary<Vector3, int>();
        for (int pass = 0; pass < 2; pass++)
            foreach (Part item in parts) {
                Part part = item; Mesh simple;
                if (part.IsTree || part.IsGround) continue;
                bool building = meshes.TryGetValue(part.Name + "_far", out simple);
                if (building != (pass == 0) || !building && (part.Foot.y > 3f || part.mesh.bounds.size.y < 0.4f)) continue;
                if (building) part.mesh = simple;
                Vector3[] points = part.mesh.vertices;
                foreach (int i in part.mesh.triangles) {
                    Vector3 p = part.place.MultiplyPoint3x4(points[i]); int k;
                    p = new Vector3(Mathf.Round(p.x * 100f) / 100f, Mathf.Round(p.y * 100f) / 100f, Mathf.Round(p.z * 100f) / 100f);
                    if (!known.TryGetValue(p, out k)) { k = mesh.Count; known[p] = k; mesh.points.Add(p); }
                    mesh.Triangles(pass).Add(k);
                }
            }
        block.shadow = Store(block, block.shadow, "shadow", mesh, false);
        if (block.shadow == null) return;
        Bounds bounds = block.shadow.bounds;                    // long shadows in the evening reach far outside the block
        bounds.Expand(new Vector3(bounds.size.y * 6f, 0f, bounds.size.y * 6f));
        block.shadow.bounds = bounds;
    }

    private static void BakeGlow(WorldBlock block, List<Part> parts)
    {
        MeshParts mesh = new MeshParts();
        foreach (Part part in parts) {
            WorldModel model = models.Find(part.Name);
            if (model == null) continue;
            foreach (WorldLamp lamp in model.lamps) AddGlow(mesh, part.place.MultiplyPoint3x4(lamp.place), lamp, part.Foot.y);
        }
        block.glow = Store(block, block.glow, "glow", mesh, false);
    }

    // The shine always faces the camera: the shader moves the corners. The light on the ground is a flat square.
    private static void AddGlow(MeshParts mesh, Vector3 place, WorldLamp lamp, float ground)
    {
        for (int kind = 0; kind < 2; kind++) {
            float size = kind == 0 ? lamp.size : lamp.ground;
            if (size <= 0f) continue;
            Color colour = lamp.colour; colour.a = kind == 0 ? 1f : 0.55f;
            int first = mesh.Count;
            for (int k = 0; k < 4; k++) {
                Vector2 corner = new Vector2(k < 2 ? -1f : 1f, k == 1 || k == 2 ? 1f : -1f);
                mesh.points.Add(kind == 0 ? place : new Vector3(place.x + corner.x * size * 0.5f, ground + 0.06f, place.z + corner.y * size * 0.5f));
                mesh.colours.Add(colour);
                mesh.picture.Add(corner);
                mesh.tree.Add(new Vector4(kind == 0 ? size * 0.5f : 0f, 0f, 0f, 0f));
            }
            mesh.Quad(0, first, first + 1, first + 2, first + 3);
        }
    }

    private static void BakeSolids(WorldBlock block, List<Part> parts)
    {
        List<WorldSolid> solids = new List<WorldSolid>();
        MeshParts ground = new MeshParts();
        foreach (Part part in parts) {
            if (part.IsGround) { AddSurface(part, ground); continue; }
            WorldTree kind = part.IsTree ? world.Tree(part.Name) : null;
            if (kind != null) { solids.Add(TreeShapes.Solid(kind, part.Foot, part.Turn, part.Scale.y)); continue; }
            WorldModel model = models.Find(part.Name);
            foreach (Bounds box in model == null ? new Bounds[] { part.mesh.bounds } : model.boxes) {
                WorldSolid solid = new WorldSolid();
                solid.centre = part.place.MultiplyPoint3x4(box.center);
                solid.size = Vector3.Scale(box.size, part.Scale);
                solid.turn = part.Turn;
                solids.Add(solid);
            }
        }
        block.solids = solids.ToArray();
        block.ground = Store(block, block.ground, "ground", ground, true);
    }

    private static void AddSurface(Part part, MeshParts to)
    {
        Vector3[] points = part.mesh.vertices;
        for (int s = 0; s < part.mesh.subMeshCount; s++) {
            if (SheetOf(part.materials[s]) == 3) continue;               // water
            int[] list = part.mesh.GetTriangles(s);
            for (int i = 0; i < list.Length; i += 3) {
                Vector3 a = part.place.MultiplyPoint3x4(points[list[i]]), b = part.place.MultiplyPoint3x4(points[list[i + 1]]), c = part.place.MultiplyPoint3x4(points[list[i + 2]]);
                if (Vector3.Cross(b - a, c - a).normalized.y < 0.05f) continue;
                for (int k = 0; k < 3; k++) to.Triangles(0).Add(to.Count + k);
                to.points.Add(a); to.points.Add(b); to.points.Add(c);
            }
        }
    }

    // ---- picture from above ----

    private static Texture2D StartPicture()
    {
        Texture2D picture = new Texture2D(Sheet, Sheet, TextureFormat.RGBA32, false);
        picture.SetPixels32(new Color32[Sheet * Sheet]);
        Texture2D walls = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        walls.LoadImage(File.ReadAllBytes(WorldFiles.Root + "Pictures/FarWalls.png"));
        picture.SetPixels32(0, 0, walls.width, walls.height, walls.GetPixels32());
        Object.DestroyImmediate(walls);
        return picture;
    }

    private static void PaintFromAbove(GameObject prefab, WorldBlockPlan plan, List<Part> parts, Texture2D picture)
    {
        int wide = plan.fieldsWide * Field, high = plan.fieldsHigh * Field;
        GameObject copy = Object.Instantiate(prefab);
        copy.transform.position = new Vector3(0f, 0f, 0f);
        foreach (Transform item in copy.GetComponentsInChildren<Transform>(true)) item.gameObject.layer = BakeLayer;
        GameObject holder = new GameObject("Camera from above");
        Camera camera = holder.AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true; camera.orthographicSize = plan.area.height * 0.5f; camera.aspect = plan.area.width / plan.area.height;
        camera.nearClipPlane = 1f; camera.farClipPlane = 500f; camera.cullingMask = 1 << BakeLayer;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.33f, 0.38f, 0.22f, 0f);
        holder.transform.position = new Vector3(plan.area.center.x, 400f, plan.area.center.y);
        holder.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        RenderTexture target = new RenderTexture(wide * Finer, high * Finer, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = target;
        Shader.SetGlobalColor("_Tint", Color.white);
        camera.RenderWithShader(Shader.Find("Hidden/UAV Simulator/Top View"), "RenderType");
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = target;
        Texture2D fine = new Texture2D(wide * Finer, high * Finer, TextureFormat.RGBA32, false);
        fine.ReadPixels(new Rect(0f, 0f, fine.width, fine.height), 0, 0);
        RenderTexture.active = before;
        camera.targetTexture = null;
        Color32[] all = fine.GetPixels32();
        Object.DestroyImmediate(fine); Object.DestroyImmediate(target); Object.DestroyImmediate(holder); Object.DestroyImmediate(copy);

        Vector3[] colour = new Vector3[wide * high]; float[] height = new float[wide * high];
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++) {
                Vector4 sum = Vector4.zero;
                for (int j = 0; j < Finer; j++)
                    for (int i = 0; i < Finer; i++) { Color32 c = all[(y * Finer + j) * wide * Finer + x * Finer + i]; sum += new Vector4(c.r, c.g, c.b, c.a); }
                sum /= Finer * Finer * 255f;
                colour[y * wide + x] = sum; height[y * wide + x] = sum.w * 100f;
            }
        float metres = plan.area.width / wide;
        float[] around = Soft(height, wide, high, Mathf.RoundToInt(9f / metres)), close = Soft(height, wide, high, Mathf.Max(1, Mathf.RoundToInt(2.5f / metres)));
        float[] light = Lamps(parts, plan, wide, high);
        bool river = false;
        foreach (Part part in parts) if (part.IsGround && part.mesh.bounds.min.y < -1f) river = true;
        Color32[] result = new Color32[wide * high];
        for (int i = 0; i < result.Length; i++) {
            // Narrow places between houses get less light from the sky.
            float shade = 1f - 0.42f * Mathf.Clamp01((around[i] - height[i]) / 14f) - 0.22f * Mathf.Clamp01((close[i] - height[i]) / 5f);
            Vector3 c = colour[i] * shade;
            result[i] = new Color(c.x, c.y, c.z, light[i] * Mathf.Clamp01(1.5f - height[i] * 0.3f));
            // The river mirrors the sky: half opacity means glass.
            if (river && (colour[i] - Water).sqrMagnitude < 0.0004f) result[i] = new Color(Water.x, Water.y, Water.z, 0.5f);
        }
        picture.SetPixels32(plan.pictureField % 8 * Field, WallRows + plan.pictureField / 8 * Field, wide, high, result);
    }

    // Light of the lamps on the ground at night.
    private static float[] Lamps(List<Part> parts, WorldBlockPlan plan, int wide, int high)
    {
        float[] light = new float[wide * high];
        float metres = plan.area.width / wide, metresHigh = plan.area.height / high;
        foreach (Part part in parts) {
            WorldModel model = models.Find(part.Name);
            if (model == null || part.IsGround) continue;
            foreach (WorldLamp lamp in model.lamps) if (lamp.ground > 0f) {
                Vector3 place = part.place.MultiplyPoint3x4(lamp.place);
                float px = (place.x - plan.area.xMin) / metres, py = (place.z - plan.area.yMin) / metresHigh, reach = lamp.ground * 0.5f;
                for (int y = Mathf.Max(0, (int)(py - reach / metresHigh)); y < Mathf.Min(high, py + reach / metresHigh); y++)
                    for (int x = Mathf.Max(0, (int)(px - reach / metres)); x < Mathf.Min(wide, px + reach / metres); x++) {
                        float far = new Vector2((x - px) * metres, (y - py) * metresHigh).magnitude / reach;
                        light[y * wide + x] = Mathf.Min(1f, light[y * wide + x] + 0.75f * Mathf.Pow(Mathf.Clamp01(1f - far * far), 2f));
                    }
            }
        }
        return light;
    }

    // Average over a square, twice, which looks like a soft circle.
    private static float[] Soft(float[] from, int wide, int high, int reach)
    {
        float[] a = from, b = new float[from.Length];
        for (int pass = 0; pass < 4; pass++) {
            bool across = pass % 2 == 0; int length = across ? wide : high, lines = across ? high : wide, step = across ? 1 : wide, next = across ? wide : 1;
            float[] to = pass == 0 ? b : new float[from.Length];
            for (int line = 0; line < lines; line++) {
                float sum = 0f; int start = line * next;
                for (int i = -reach; i <= reach; i++) sum += a[start + Mathf.Clamp(i, 0, length - 1) * step];
                for (int i = 0; i < length; i++) {
                    to[start + i * step] = sum / (2 * reach + 1);
                    sum += a[start + Mathf.Clamp(i + reach + 1, 0, length - 1) * step] - a[start + Mathf.Clamp(i - reach, 0, length - 1) * step];
                }
            }
            a = to;
        }
        return a;
    }
}
