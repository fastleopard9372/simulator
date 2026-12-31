using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Takes the pictures for the aircraft cards of the main menu: an aircraft alone in an empty scene with studio lights.
internal static class AircraftPictures
{
    private const string Prefabs = "Assets/Resources/Aircraft", Folder = Prefabs + "/Pictures";
    private const int Width = 352, Height = 360;
    private const int Fine = 4;                                     // each pixel is the mean of 4 x 4 smaller ones
    private const float Above = 27f, Aside = 38f;                   // direction of the camera in degrees

    private static string PathOf(string prefabName) { return Folder + "/" + prefabName + ".png"; }
    public static Texture2D Get(string prefabName) { return AssetDatabase.LoadAssetAtPath<Texture2D>(PathOf(prefabName)); }

    // Takes the pictures that do not exist yet.
    public static void CreateMissing()
    {
        List<string> names = new List<string>();
        foreach (string file in Directory.GetFiles(Prefabs, "*.prefab"))
            if (!File.Exists(PathOf(Path.GetFileNameWithoutExtension(file)))) names.Add(Path.GetFileNameWithoutExtension(file));
        Take(names);
    }

    // For a new or repainted aircraft: select its prefab or its picture. An older picture is replaced.
    [MenuItem("UAV Simulator/Take Picture Of Selected Aircraft")]
    private static void TakeSelected() { Take(SelectedAircraft()); }

    [MenuItem("UAV Simulator/Take Picture Of Selected Aircraft", true)]
    private static bool CanTakeSelected() { return SelectedAircraft().Count > 0; }

    private static List<string> SelectedAircraft()
    {
        List<string> names = new List<string>();
        foreach (Object item in Selection.objects)
            if (File.Exists(Prefabs + "/" + item.name + ".prefab") && !names.Contains(item.name)) names.Add(item.name);
        return names;
    }

    private static void Take(List<string> names)
    {
        if (names.Count == 0 || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SceneSetup[] open = EditorSceneManager.GetSceneManagerSetup();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory(Folder);
        Camera view = Studio();
        foreach (string name in names) Take(view, name);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (open.Length > 0 && open[0].path.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(open);
        Selection.objects = names.ConvertAll(name => (Object)Get(name)).ToArray();      // the Inspector shows the new picture
        Debug.Log("Took a picture of " + string.Join(", ", names.ToArray()) + " in " + Folder);
    }

    // ---- studio ----

    private static Camera Studio()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.56f, 0.60f, 0.66f);
        RenderSettings.ambientEquatorColor = new Color(0.36f, 0.40f, 0.46f);
        RenderSettings.ambientGroundColor = new Color(0.20f, 0.21f, 0.23f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflection = Room();
        Lamp(new Vector3(40f, 170f, 0f), new Color(1f, 0.97f, 0.92f), 0.9f);        // main light from the front
        Lamp(new Vector3(20f, 260f, 0f), new Color(0.70f, 0.82f, 1f), 0.5f);        // fills the dark side
        Lamp(new Vector3(25f, 20f, 0f), Color.white, 0.7f);                         // bright edges from behind
        Camera view = new GameObject("Camera").AddComponent<Camera>();
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = Color.clear;
        view.allowHDR = false;
        view.nearClipPlane = 0.05f;
        view.fieldOfView = 20f;
        view.aspect = (float)Width / Height;
        return view;
    }

    private static void Lamp(Vector3 direction, Color colour, float strength)
    {
        Light lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.type = LightType.Directional;
        lamp.renderMode = LightRenderMode.ForcePixel;
        lamp.transform.rotation = Quaternion.Euler(direction);
        lamp.color = colour;
        lamp.intensity = strength;
    }

    // What metal and paint mirror: a bright ceiling, a soft horizon and a dark floor.
    private static Cubemap Room()
    {
        const int size = 64;
        Color ceiling = new Color(0.95f, 0.97f, 1f), horizon = new Color(0.42f, 0.48f, 0.56f), floor = new Color(0.10f, 0.11f, 0.13f);
        Cubemap room = new Cubemap(size, TextureFormat.RGB24, true);
        for (int face = 0; face < 6; face++) for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) {
            float across = (x + 0.5f) / size * 2f - 1f, down = (y + 0.5f) / size * 2f - 1f;
            bool top = face == (int)CubemapFace.PositiveY, bottom = face == (int)CubemapFace.NegativeY;
            float height = (top ? 1f : bottom ? -1f : -down) / Mathf.Sqrt(1f + across * across + down * down);
            room.SetPixel((CubemapFace)face, x, y, Color.Lerp(horizon, height > 0f ? ceiling : floor, Mathf.Abs(height) * 1.4f));
        }
        room.Apply(true);
        return room;
    }

    // Dark blue with a light spot behind the aircraft. x and y go from 0 to 1.
    private static Color Backdrop(float x, float y)
    {
        float spot = Mathf.Clamp01(1.1f - new Vector2((x - 0.5f) * 1.5f, (y - 0.62f) * 1.5f).magnitude);
        return Color.Lerp(new Color(0.10f, 0.15f, 0.22f), new Color(0.44f, 0.58f, 0.72f), spot * spot * (3f - 2f * spot));
    }

    // ---- picture ----

    private static void Take(Camera view, string prefabName)
    {
        GameObject craft = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + prefabName + ".prefab"));
        craft.transform.position = Vector3.zero;
        // Light beams and the blurred discs of turning propellers are transparent. The aircraft is photographed switched off.
        foreach (Renderer part in craft.GetComponentsInChildren<Renderer>())
            if (part.sharedMaterial == null || part.sharedMaterial.renderQueue > (int)RenderQueue.AlphaTest) part.enabled = false;
        Aim(view, craft);
        RenderTexture film = new RenderTexture(Width * Fine, Height * Fine, 24, RenderTextureFormat.ARGB32);
        film.antiAliasing = 4;
        view.targetTexture = film;
        view.Render();
        RenderTexture.active = film;
        Texture2D raw = new Texture2D(film.width, film.height, TextureFormat.ARGB32, false);
        raw.ReadPixels(new Rect(0f, 0f, film.width, film.height), 0, 0);
        RenderTexture.active = null;
        view.targetTexture = null;
        File.WriteAllBytes(PathOf(prefabName), Develop(raw.GetPixels32()).EncodeToPNG());
        Object.DestroyImmediate(craft); Object.DestroyImmediate(raw); film.Release(); Object.DestroyImmediate(film);
        AssetDatabase.ImportAsset(PathOf(prefabName));
        TextureImporter settings = (TextureImporter)AssetImporter.GetAtPath(PathOf(prefabName));
        settings.npotScale = TextureImporterNPOTScale.None;
        settings.wrapMode = TextureWrapMode.Clamp;
        settings.SaveAndReimport();
    }

    // Makes the picture smaller and puts the backdrop behind the aircraft.
    private static Texture2D Develop(Color32[] raw)
    {
        Color[] picture = new Color[Width * Height];
        for (int y = 0; y < Height; y++) for (int x = 0; x < Width; x++) {
            Color sum = Color.clear;
            for (int v = 0; v < Fine; v++) for (int u = 0; u < Fine; u++) sum += raw[(y * Fine + v) * Width * Fine + x * Fine + u];
            sum /= Fine * Fine;
            Color colour = sum + Backdrop((x + 0.5f) / Width, (y + 0.5f) / Height) * (1f - sum.a);
            colour.a = 1f;
            picture[y * Width + x] = colour;
        }
        Texture2D result = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        result.SetPixels(picture);
        return result;
    }

    // From the front and above. The aircraft fills the width of the card, and it stands above the middle, because the name covers the lower edge.
    private static void Aim(Camera view, GameObject craft)
    {
        List<Vector3> points = new List<Vector3>();
        foreach (MeshFilter part in craft.GetComponentsInChildren<MeshFilter>()) {
            Renderer look = part.GetComponent<Renderer>();
            if (look == null || !look.enabled) continue;
            foreach (Vector3 point in part.sharedMesh.vertices) points.Add(part.transform.TransformPoint(point));
        }
        view.transform.rotation = Quaternion.Euler(Above, 180f + Aside, 0f);
        Vector3 middle = Vector3.zero;
        float distance = 20f;
        for (int turn = 0; turn < 6; turn++) {
            view.transform.position = middle - view.transform.forward * distance;
            Vector2 least = Vector2.one * 9f, most = -least;
            foreach (Vector3 point in points) {
                Vector2 seen = view.WorldToViewportPoint(point);
                least = Vector2.Min(least, seen); most = Vector2.Max(most, seen);
            }
            float height = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * 2f * distance;
            middle += view.transform.right * ((least.x + most.x) * 0.5f - 0.5f) * height * view.aspect
                + view.transform.up * ((least.y + most.y) * 0.5f - 0.62f) * height;
            distance *= Mathf.Max((most.x - least.x) / 0.9f, (most.y - least.y) / 0.66f);
        }
    }
}
