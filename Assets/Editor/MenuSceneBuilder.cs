using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.UI;

// Creates the first version of the main menu scene: a launch pad at the airport and the menu screen.
// An existing scene is never changed: edit it by hand, or delete it to get this version again.
internal static class MenuSceneBuilder
{
    public const string ScenePath = "Assets/Scenes/SimulatorHub.unity";

    public static void CreateIfMissing() { if (!File.Exists(ScenePath)) Create(); }

    public static void Create()
    {
        SceneryMaterials.Prepare();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SimulatorHub hub = new GameObject("Menu logic").AddComponent<SimulatorHub>();
        hub.weather = Stage();
        hub.stand = new GameObject("Aircraft stand").transform;
        hub.stand.position = new Vector3(0f, 0.16f, 0f);
        hub.stand.rotation = Quaternion.Euler(0f, 145f, 0f);
        hub.aircraft = new AircraftChoice[] {
            Aircraft("Camera Drone", "Four propellers. Stops and hovers by itself when you let go. Best for learning.", "D01_CameraDrone"),
            Aircraft("Survey Plane", "Small aeroplane. Rolls to take off, keeps its height by itself and flies wide turns.", "A01_SurveyAircraft"),
            Aircraft("VTOL Plane", "Takes off straight up like a drone. Mode 2 switches to fast flight on its wings.", "A04_VtolAircraft")
        };
        Screen(hub);
        GameObject events = new GameObject("EventSystem");
        events.AddComponent<EventSystem>();
        events.AddComponent<StandaloneInputModule>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("Created " + ScenePath);
    }

    private static AircraftChoice Aircraft(string title, string description, string prefabName)
    {
        AircraftChoice choice = new AircraftChoice();
        choice.title = title; choice.description = description; choice.prefabName = prefabName;
        return choice;
    }

    // ---- 3D background ----

    private static EnvironmentWeather Stage()
    {
        Transform stage = new GameObject("Background").transform;
        GameObject grass = GameObject.CreatePrimitive(PrimitiveType.Plane);
        Object.DestroyImmediate(grass.GetComponent<Collider>());
        grass.name = "Grass";
        grass.transform.SetParent(stage, false);
        grass.transform.localScale = new Vector3(60f, 1f, 60f);
        grass.transform.position = new Vector3(0f, -0.06f, 0f);
        grass.GetComponent<Renderer>().sharedMaterial = SceneryMaterials.Surface("AirportGrass");
        Vector3 size = new Vector3(90f, 0.1f, 80f);
        GameObject apron = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(apron.GetComponent<Collider>());
        apron.name = "Concrete ground";
        apron.transform.SetParent(stage, false);
        apron.transform.localScale = size;
        apron.transform.position = new Vector3(0f, -0.05f, 18f);
        apron.GetComponent<MeshFilter>().sharedMesh = SceneryMeshes.Box(size, new Vector2(10f, 10f));
        apron.GetComponent<Renderer>().sharedMaterial = SceneryMaterials.Surface("Apron");
        SceneryMaterials.AddLaunchPad(stage, new Vector3(0f, 0.08f, 0f), new Vector3(11f, 0.16f, 11f), "Airport_3");
        Model(stage, "AircraftHangar", new Vector3(-13f, 0f, 46f), 165f, 11f);
        Model(stage, "ControlTower", new Vector3(37f, 0f, 84f), 0f, 27f);

        Light sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        EnvironmentWeather weather = new GameObject("Weather and graphics").AddComponent<EnvironmentWeather>();
        weather.sun = sun;
        weather.phase = DayPhase.Day;
        RenderSettings.skybox = SceneryMaterials.Surface("Sky");

        GameObject view = new GameObject("Main Camera");
        view.tag = "MainCamera";
        Camera camera = view.AddComponent<Camera>();
        camera.fieldOfView = 38f;
        view.AddComponent<AudioListener>();
        view.transform.position = new Vector3(-0.9f, 1.95f, -9.8f);
        view.transform.LookAt(new Vector3(-0.9f, 0.75f, 0f));
        return weather;
    }

    // Downloaded building scaled to the given height and standing on the ground.
    private static void Model(Transform stage, string name, Vector3 position, float turn, float height)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/" + name + "/" + name + "_Visual.prefab");
        if (source == null) { Debug.LogWarning("Menu background model not found: " + name); return; }
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source);
        model.transform.SetParent(stage, false);
        model.transform.rotation = Quaternion.Euler(0f, turn, 0f) * model.transform.rotation;
        model.transform.localScale *= height / Size(model).size.y;
        Bounds bounds = Size(model);
        model.transform.position += position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    private static Bounds Size(GameObject model)
    {
        Renderer[] parts = model.GetComponentsInChildren<Renderer>();
        Bounds bounds = parts[0].bounds;
        foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);
        return bounds;
    }

    // ---- menu screen ----

    private static void Screen(SimulatorHub hub)
    {
        Transform screen = UiParts.Canvas("Menu screen", 0).transform;
        Shade(screen, "Top shade", 1f, 150f);
        Shade(screen, "Bottom shade", 0f, 260f);
        UiParts.Picture(UiParts.Area(screen, "Title mark", UiParts.TopLeft, 40f, 28f, 6f, 58f), null, UiParts.Orange, false);
        UiParts.Label(screen, "Title", "CIVILIAN UAV SIMULATOR", UiParts.TopLeft, 60f, 24f, 600f, 42f, 38, TextAnchor.MiddleLeft, Color.white);
        UiParts.WithShadow(UiParts.Label(screen, "Subtitle", "Virtual flight training", UiParts.TopLeft, 60f, 62f, 600f, 26f, 21, TextAnchor.MiddleLeft, Color.white));
        Button settings = UiParts.IconButton(screen, "Settings button", "gear", UiParts.TopRight, 40f, 28f, 58f, 58f, 36f);
        UiParts.Click(settings, hub.OpenSettings);

        AircraftInfo(hub, screen);
        Locations(hub, screen);
        TrainingChoice(hub, screen);
        Coordinates(hub, screen);
        Button start = UiParts.Button(screen, "Start flight", UiParts.BottomRight, 40f, 24f, 198f, 172f, UiParts.Orange);
        UiParts.Click(start, hub.StartFlight);
        UiParts.Picture(UiParts.Area(start.transform, "Icon", UiParts.Centre, 0f, 26f, 64f, 64f), "play", UiParts.Dark, false);
        UiParts.Label(start.transform, "Caption", "START FLIGHT", UiParts.Bottom, 0f, 26f, 190f, 40f, 29, TextAnchor.MiddleCenter, UiParts.Dark);
        SettingsWindow(hub, screen);
        LoadingScreen(hub, screen);
    }

    // Dark gradient that keeps texts readable over the background.
    private static void Shade(Transform screen, string name, float edge, float height)
    {
        RectTransform area = UiParts.Fill(screen, name);
        area.anchorMin = new Vector2(0f, edge); area.anchorMax = new Vector2(1f, edge);
        area.pivot = new Vector2(0.5f, 1f);
        area.sizeDelta = new Vector2(0f, height);
        if (edge < 0.5f) area.localScale = new Vector3(1f, -1f, 1f);
        UiParts.Picture(area, "fade", new Color(0.01f, 0.03f, 0.06f, 0.8f), false);
    }

    private static void AircraftInfo(SimulatorHub hub, Transform screen)
    {
        RectTransform panel = UiParts.Panel(screen, "Aircraft", UiParts.TopLeft, 40f, 122f, 340f, 236f);
        hub.aircraftNumber = UiParts.Label(panel, "Number", "1 / 3", UiParts.TopLeft, 20f, 12f, 100f, 24f, 19, TextAnchor.MiddleLeft, UiParts.Orange);
        hub.aircraftTitle = UiParts.Label(panel, "Name", "CAMERA DRONE", UiParts.TopLeft, 20f, 32f, 310f, 46f, 39, TextAnchor.MiddleLeft, Color.white);
        hub.aircraftDescription = UiParts.Label(panel, "Description", "", UiParts.TopLeft, 20f, 80f, 304f, 70f, 20, TextAnchor.UpperLeft, UiParts.Muted);
        hub.aircraftDescription.lineSpacing = 0.88f;
        UiParts.Picture(UiParts.Area(panel, "Line", UiParts.TopLeft, 20f, 160f, 300f, 1f), null, UiParts.LineColor, false);
        Text label;
        hub.weight = Stat(panel, "WEIGHT", 20f, out label);
        hub.flightTime = Stat(panel, "FLIGHT TIME", 108f, out label);
        hub.takeoffValue = Stat(panel, "TAKEOFF", 206f, out hub.takeoffLabel);
        UiParts.Click(UiParts.IconButton(screen, "Previous aircraft", "left", UiParts.TopLeft, 412f, 232f, 60f, 104f, 40f), hub.ChangeAircraft, -1);
        UiParts.Click(UiParts.IconButton(screen, "Next aircraft", "right", UiParts.TopRight, 40f, 232f, 60f, 104f, 40f), hub.ChangeAircraft, 1);
    }

    private static Text Stat(Transform panel, string caption, float x, out Text label)
    {
        label = UiParts.Label(panel, caption, caption, UiParts.TopLeft, x, 170f, 124f, 20f, 15, TextAnchor.MiddleLeft, UiParts.Muted);
        return UiParts.Label(panel, caption + " value", "-", UiParts.TopLeft, x, 188f, 110f, 34f, 27, TextAnchor.MiddleLeft, Color.white);
    }

    private static void Locations(SimulatorHub hub, Transform screen)
    {
        RectTransform panel = UiParts.Panel(screen, "Location", UiParts.BottomLeft, 40f, 24f, 404f, 172f);
        Caption(panel, "LOCATION");
        hub.locations = new LocationChoice[] {
            Location(hub, panel, 0, "Modern City", "ModernCity", false, "City.jpg"),
            Location(hub, panel, 1, "Civilian Airport", "CivilianAirport", true, "Airport.jpg")
        };
    }

    private static LocationChoice Location(SimulatorHub hub, Transform panel, int index, string title, string sceneName, bool runway, string picture)
    {
        LocationChoice choice = new LocationChoice();
        choice.title = title; choice.sceneName = sceneName; choice.hasRunway = runway;
        RectTransform card = UiParts.Area(panel, title, UiParts.TopLeft, 16f + index * 190f, 38f, 182f, 120f);
        RawImage image = card.gameObject.AddComponent<RawImage>();
        image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/UI/" + picture);
        Button button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        UiParts.Click(button, hub.SelectLocation, index);
        UiParts.Picture(UiParts.Area(card, "Name background", UiParts.Bottom, 0f, 0f, 182f, 30f), null, new Color(0.02f, 0.04f, 0.07f, 0.85f), false);
        UiParts.Label(card, "Name", title, UiParts.Bottom, 0f, 0f, 176f, 30f, 20, TextAnchor.MiddleCenter, Color.white);
        RectTransform frame = UiParts.Fill(card, "Selected frame");
        Edge(frame, UiParts.Top, 182f, 3f); Edge(frame, UiParts.Bottom, 182f, 3f);
        Edge(frame, UiParts.Left, 3f, 120f); Edge(frame, UiParts.Right, 3f, 120f);
        choice.selectedFrame = frame.gameObject;
        return choice;
    }

    private static void Edge(Transform frame, Vector2 side, float width, float height)
    {
        UiParts.Picture(UiParts.Area(frame, "Edge", side, 0f, 0f, width, height), null, UiParts.Orange, false);
    }

    private static void TrainingChoice(SimulatorHub hub, Transform screen)
    {
        RectTransform panel = UiParts.Panel(screen, "Training", UiParts.BottomLeft, 456f, 24f, 290f, 172f);
        Caption(panel, "TRAINING");
        UiParts.Click(UiParts.IconButton(panel, "Previous", "left", UiParts.TopLeft, 14f, 42f, 46f, 50f, 26f), hub.ChangeExercise, -1);
        UiParts.Click(UiParts.IconButton(panel, "Next", "right", UiParts.TopRight, 14f, 42f, 46f, 50f, 26f), hub.ChangeExercise, 1);
        hub.exerciseTitle = UiParts.Label(panel, "Exercise", "", UiParts.Top, 0f, 42f, 168f, 50f, 24, TextAnchor.MiddleCenter, Color.white);
        hub.exerciseTitle.lineSpacing = 0.8f;
        hub.exerciseTask = UiParts.Label(panel, "Task", "", UiParts.Top, 0f, 104f, 260f, 56f, 19, TextAnchor.UpperCenter, UiParts.Muted);
        hub.exerciseTask.lineSpacing = 0.88f;
    }

    private static void Coordinates(SimulatorHub hub, Transform screen)
    {
        RectTransform panel = UiParts.Panel(screen, "Launch pad position", UiParts.BottomLeft, 758f, 24f, 272f, 172f);
        Caption(panel, "LAUNCH PAD POSITION");
        hub.latitude = Field(hub, panel, "Latitude", 40f);
        hub.longitude = Field(hub, panel, "Longitude", 88f);
        hub.coordinateMessage = UiParts.Label(panel, "Message", "", UiParts.BottomLeft, 16f, 6f, 250f, 26f, 16, TextAnchor.MiddleLeft, UiParts.Muted);
    }

    private static InputField Field(SimulatorHub hub, Transform panel, string caption, float y)
    {
        UiParts.Label(panel, caption + " caption", caption, UiParts.TopLeft, 16f, y, 90f, 42f, 20, TextAnchor.MiddleLeft, Color.white);
        RectTransform area = UiParts.Area(panel, caption, UiParts.TopRight, 14f, y, 152f, 42f);
        Image image = UiParts.Picture(area, "button", UiParts.ButtonColor, true);
        UiParts.Picture(UiParts.Fill(area, "Frame"), "button_line", new Color(1f, 1f, 1f, 0.35f), false);
        Text text = UiParts.Label(area, "Text", "", UiParts.Centre, 0f, 0f, 130f, 34f, 22, TextAnchor.MiddleLeft, Color.white);
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        InputField field = area.gameObject.AddComponent<InputField>();
        field.targetGraphic = image;
        field.textComponent = text;
        field.contentType = InputField.ContentType.Custom;           // a decimal comma is accepted too
        field.lineType = InputField.LineType.SingleLine;
        field.keyboardType = TouchScreenKeyboardType.NumbersAndPunctuation;
        field.characterLimit = 12;
        field.customCaretColor = true;
        field.caretColor = UiParts.Orange;
        UnityEventTools.AddVoidPersistentListener(field.onEndEdit, hub.CheckCoordinates);
        return field;
    }

    private static void Caption(Transform panel, string text)
    {
        UiParts.Label(panel, "Caption", text, UiParts.TopLeft, 16f, 8f, 250f, 26f, 18, TextAnchor.MiddleLeft, UiParts.Orange);
    }

    private static void SettingsWindow(SimulatorHub hub, Transform screen)
    {
        RectTransform area = UiParts.Fill(screen, "Settings window");
        UiParts.Picture(area, null, new Color(0.01f, 0.02f, 0.04f, 0.62f), true);
        RectTransform window = UiParts.Panel(area, "Window", UiParts.Centre, 0f, 0f, 660f, 550f);
        window.GetComponent<Image>().color = new Color(0.035f, 0.065f, 0.105f, 0.97f);
        UiParts.Label(window, "Title", "SETTINGS", UiParts.TopLeft, 34f, 20f, 300f, 44f, 36, TextAnchor.MiddleLeft, Color.white);
        UiParts.Click(UiParts.IconButton(window, "Close", "close", UiParts.TopRight, 24f, 18f, 52f, 48f, 26f), hub.CloseSettings);
        hub.settings = FlightHudBuilder.SettingsRows(window, 34f, 86f, 592f);
        UiParts.Click(UiParts.TextButton(window, "CONTROLLER SETUP", UiParts.BottomLeft, 34f, 28f, 270f, 54f, 22, false), hub.OpenControllerSetup);
        UiParts.Click(UiParts.TextButton(window, "DONE", UiParts.BottomRight, 34f, 28f, 200f, 54f, 25, true), hub.CloseSettings);
        hub.settingsWindow = area.gameObject;
        area.gameObject.SetActive(false);
    }

    private static void LoadingScreen(SimulatorHub hub, Transform screen)
    {
        RectTransform area = UiParts.Fill(screen, "Loading screen");
        UiParts.Picture(area, null, new Color(0.02f, 0.04f, 0.07f), true);
        UiParts.Label(area, "Caption", "LOADING", UiParts.Centre, 0f, 52f, 400f, 30f, 22, TextAnchor.MiddleCenter, UiParts.Orange);
        hub.loadingTitle = UiParts.Label(area, "Title", "", UiParts.Centre, 0f, 14f, 900f, 60f, 46, TextAnchor.MiddleCenter, Color.white);
        hub.loadingBar = UiParts.Bar(area, "Progress", UiParts.Centre, 0f, -34f, 420f, 6f, UiParts.Orange);
        hub.loadingScreen = area.gameObject;
        area.gameObject.SetActive(false);
    }
}
