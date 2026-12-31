using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UAVSimulator.WorldSystem;

// Creates the first version of Assets/World/Landmarks.prefab: the television tower, wind turbines and wind socks.
// Places are metres east and north of the drone port. An existing prefab is never changed: drag it into a scene, edit it and press Apply.
public static class WorldLandmarks
{
    private const string PrefabPath = WorldFiles.Root + "Landmarks.prefab", MeshPath = WorldFiles.Root + "Baked/Landmarks.asset";
    private static readonly Vector2[] Turbines = {
        new Vector2(-4080f, -40f), new Vector2(-4420f, -120f), new Vector2(-4740f, -240f), new Vector2(-5120f, -280f), new Vector2(-5460f, -220f),
        new Vector2(3720f, 2740f), new Vector2(4120f, 2760f), new Vector2(3540f, 3080f), new Vector2(3480f, 3440f), new Vector2(3220f, 3800f), new Vector2(3060f, 4120f) };
    private static readonly Vector2[] Socks = { new Vector2(15f, 20f), new Vector2(3223f, -2690f) };
    private static readonly Color Red = new Color(1f, 0.12f, 0.06f);

    public static GameObject CreateIfMissing(WorldData world)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab != null) return prefab;
        AssetDatabase.DeleteAsset(MeshPath);
        WorldMap map = new WorldMap(world);
        GameObject root = new GameObject("Landmarks");
        Material walls = world.walls;
        Mesh cloth = Cloth(WorldCreator.Model("Sock")), towerLights = Lights("Tower lights", 4.5f, new Vector3(0f, 173.5f, 0f), new Vector3(9f, 118f, 0f), new Vector3(-9f, 118f, 0f), new Vector3(0f, 118f, 9f), new Vector3(0f, 118f, -9f)),
            turbineLights = Lights("Turbine lights", 3f, new Vector3(0f, 65.6f, 3.5f));

        GameObject tower = Part(root.transform, "Television tower", WorldCreator.Model("TvTower"), walls);
        tower.transform.localPosition = On(map, new Vector2(-2080f, 2480f));
        Box(tower, 5.8f, 0f, 24f); Box(tower, 60f, 0f, 8f); Box(tower, 118f, 58f, 5f); Box(tower, 128f, 112f, 16f); Box(tower, 173f, 127f, 1.6f);
        Part(tower.transform, "Red lights", towerLights, world.glow);

        foreach (Vector2 place in Turbines) {
            GameObject turbine = Part(root.transform, "Wind turbine", WorldCreator.Model("Turbine"), walls);
            turbine.transform.localPosition = On(map, place);
            Box(turbine, 65f, 0f, 3.4f);
            GameObject rotor = Part(turbine.transform, "Rotor", WorldCreator.Model("Rotor"), walls);
            rotor.transform.localPosition = new Vector3(0f, 63f, -3.4f);
            Part(turbine.transform, "Red light", turbineLights, world.glow);
            turbine.AddComponent<WindTurbine>().rotor = rotor.transform;
        }

        foreach (Vector2 place in Socks) {
            GameObject pole = Part(root.transform, "Wind sock", WorldCreator.Model("Sock"), walls);
            pole.transform.localPosition = On(map, place) + Vector3.up * 0.1f;
            Box(pole, 6.2f, 0f, 0.3f);
            GameObject sock = Part(pole.transform, "Cloth", cloth, walls);
            sock.transform.localPosition = new Vector3(0f, 5.95f, 0f);
            sock.AddComponent<WindSock>();
        }
        prefab = PrefabUtility.CreatePrefab(PrefabPath, root);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    private static Vector3 On(WorldMap map, Vector2 place) { return new Vector3(place.x, map.Height(place.x, place.y), place.y); }

    private static GameObject Part(Transform parent, string name, Mesh mesh, Material material)
    {
        MeshRenderer shown = WorldLand.Part(name, parent, material);
        shown.GetComponent<MeshFilter>().sharedMesh = mesh;
        return shown.gameObject;
    }

    private static void Box(GameObject thing, float top, float bottom, float width)
    {
        BoxCollider box = thing.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, (top + bottom) * 0.5f, 0f);
        box.size = new Vector3(width, top - bottom, width);
    }

    private static Mesh Store(MeshParts parts, string name)
    {
        Mesh mesh = new Mesh();
        mesh.name = name;
        parts.Fill(mesh, true);
        mesh.RecalculateBounds();
        if (!File.Exists(MeshPath)) AssetDatabase.CreateAsset(mesh, MeshPath); else AssetDatabase.AddObjectToAsset(mesh, MeshPath);
        return mesh;
    }

    // The shader turns these squares to the camera and shows them only at night.
    private static Mesh Lights(string name, float size, params Vector3[] places)
    {
        MeshParts parts = new MeshParts();
        foreach (Vector3 place in places) {
            int first = parts.Count;
            for (int k = 0; k < 4; k++) {
                parts.points.Add(place);
                parts.colours.Add(Red);
                parts.picture.Add(new Vector2(k < 2 ? -1f : 1f, k == 1 || k == 2 ? 1f : -1f));
                parts.tree.Add(new Vector4(size * 0.5f, 0f, 0f, 0f));
            }
            parts.Quad(0, first, first + 1, first + 2, first + 3);
        }
        Mesh mesh = Store(parts, name);
        Bounds bounds = mesh.bounds; bounds.Expand(20f); mesh.bounds = bounds;
        return mesh;
    }

    // Orange and white rings, seen from both sides. The colours come from the pole.
    private static Mesh Cloth(Mesh pole)
    {
        Vector3[] points = pole.vertices; Vector2[] pictures = pole.uv; Vector2 white = pictures[0], red = pictures[0];
        for (int i = 0; i < points.Length; i++) { if (points[i].y < 0.05f) white = pictures[i]; if (Mathf.Abs(points[i].y - 0.7f) < 0.02f) red = pictures[i]; }
        const int rings = 7, around = 10;
        MeshParts parts = new MeshParts();
        for (int r = 0; r < rings; r++)
            for (int k = 0; k < around; k++) {
                float turn = k * Mathf.PI * 2f / around, radius = Mathf.Lerp(0.42f, 0.22f, (float)r / (rings - 1));
                Vector3 out2 = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f);
                parts.points.Add(out2 * radius + Vector3.forward * r * 3.4f / (rings - 1));
                parts.normals.Add(out2);
                parts.colours.Add(new Color32(255, 255, 255, 255));
                parts.picture.Add(r % 2 == 0 ? red : white);
            }
        for (int r = 0; r + 1 < rings; r++)
            for (int k = 0; k < around; k++) {
                int a = r * around + k, b = r * around + (k + 1) % around;
                parts.Quad(0, a, a + around, b + around, b); parts.Quad(0, a, b, b + around, a + around);
            }
        return Store(parts, "Sock cloth");
    }
}
