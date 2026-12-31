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
using UAVSimulator.WorldSystem;

// Creates the first version of the main menu scene: the aircraft on the launch pad of the chosen place, and the menu screen.
// An existing scene is never changed: edit it by hand, or delete it to get this version again.
internal static class MenuSceneBuilder
{
    public const string ScenePath = "Assets/Scenes/SimulatorHub.unity";

    public static void CreateIfMissing() { if (!File.Exists(ScenePath)) Create(); }

    public static void Create()
    {
        AircraftPictures.CreateMissing();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SimulatorHub hub = new GameObject("Menu logic").AddComponent<SimulatorHub>();
        Camera view = Stage(hub);
        hub.aircraft = new AircraftChoice[] {
            Aircraft("Camera Drone", "Four propellers. Stops and hovers by itself when you let go. Best for learning.", "D01_CameraDrone"),
            Aircraft("Survey Plane", "Small aeroplane. Rolls to take off, keeps its height by itself and flies wide turns.", "A01_SurveyAircraft"),
            Aircraft("VTOL Plane", "Takes off straight up like a drone. Mode 2 switches to fast flight on its wings.", "A04_VtolAircraft")
        };
        Screen(hub, view);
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

    // ---- 3D background: the real world, so the menu shows the chosen place and weather ----

    private static Camera Stage(SimulatorHub hub)
    {
        hub.weather = EnvironmentSceneGenerator.Surroundings(Vector2.zero);
        hub.world = Object.FindObjectOfType<WorldStreamer>();
        hub.stage = new GameObject("Stage").transform;
        Camera view = EnvironmentSceneGenerator.View();
        view.fieldOfView = 38f;
        view.transform.SetParent(hub.stage, false);
        view.transform.localPosition = new Vector3(0f, 1.8f, -8f);
        view.transform.LookAt(new Vector3(0f, 0.6f, 0f));
        view.transform.Rotate(0f, -10.5f, 0f, Space.World);         // the aircraft stands between the panel and the right edge of the screen
        hub.world.viewer = view.transform;
        return view;
    }

    private static Transform Place(string name, Vector3 position, float direction)
    {
        Transform place = new GameObject(name + " menu place").transform;
        place.position = position;
        place.rotation = Quaternion.Euler(0f, direction, 0f);
        return place;
    }

    // ---- menu screen ----

    private static void Screen(SimulatorHub hub, Camera view)
    {
        Transform screen = UiParts.Canvas("Menu screen", 0).transform;
        RectTransform free = UiParts.Fill(screen, "Aircraft display");
        free.offsetMin = new Vector2(444f, 210f); free.offsetMax = new Vector2(0f, -90f);
        UiParts.Picture(free, null, Color.clear, true);             // invisible, but it can be touched
        hub.display = free.gameObject.AddComponent<AircraftDisplay>();
        hub.display.view = view;
        hub.display.stand = new GameObject("Aircraft stand").transform;
        hub.display.stand.SetParent(hub.stage, false);
        hub.display.stand.localRotation = Quaternion.Euler(0f, 145f, 0f);
        Shade(screen, "Top shade", 1f, 150f);
        Shade(screen, "Bottom shade", 0f, 260f);
        UiParts.Picture(UiParts.Area(screen, "Title mark", UiParts.TopLeft, 40f, 28f, 6f, 58f), null, UiParts.Orange, false);
        UiParts.Label(screen, "Title", "CIVILIAN UAV SIMULATOR", UiParts.TopLeft, 60f, 24f, 600f, 42f, 38, TextAnchor.MiddleLeft, Color.white);
        UiParts.WithShadow(UiParts.Label(screen, "Subtitle", "Virtual flight training", UiParts.TopLeft, 60f, 62f, 600f, 26f, 21, TextAnchor.MiddleLeft, Color.white));
        Button settings = UiParts.IconButton(screen, "Settings button", "gear", UiParts.TopRight, 40f, 28f, 58f, 58f, 36f);
        UiParts.Click(settings, hub.OpenSettings);

        AircraftPanel(hub, screen);
        Locations(hub, screen);
        Coordinates(hub, screen);
        Weather(hub, screen);
        Controller(hub, screen);
        Problem(hub, screen);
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

    private static void AircraftPanel(SimulatorHub hub, Transform screen)
    {
        RectTransform panel = UiParts.Panel(screen, "Aircraft", UiParts.BottomLeft, 40f, 210f, 404f, 300f);
        Caption(panel, "AIRCRAFT");
        hub.aircraftCards = CardRow(panel);
        foreach (AircraftChoice choice in hub.aircraft) {
            AircraftCard card = Card(hub.aircraftCards, choice.title, AircraftPictures.Get(choice.prefabName), 27f, 17).gameObject.AddComponent<AircraftCard>();
            card.button = card.GetComponent<Button>();
            card.picture = card.GetComponent<RawImage>();
            card.title = card.GetComponentInChildren<Text>();
            card.selectedFrame = card.transform.Find("Selected frame").gameObject;
        }
        hub.aircraftDescription = UiParts.Label(panel, "Description", "", UiParts.TopLeft, 16f, 168f, 372f, 50f, 20, TextAnchor.UpperLeft, UiParts.Muted);
        hub.aircraftDescription.lineSpacing = 0.88f;
        hub.aircraftDescription.resizeTextForBestFit = true;        // a longer text gets smaller letters
        hub.aircraftDescription.resizeTextMinSize = 14;
        hub.aircraftDescription.resizeTextMaxSize = 20;
        hub.aircraftDescription.verticalOverflow = VerticalWrapMode.Truncate;
        UiParts.Picture(UiParts.Area(panel, "Line", UiParts.TopLeft, 16f, 225f, 372f, 1f), null, UiParts.LineColor, false);
        Text label;
        hub.weight = Stat(panel, "WEIGHT", 16f, out label);
        hub.flightTime = Stat(panel, "FLIGHT TIME", 128f, out label);
        hub.takeoffValue = Stat(panel, "TAKEOFF", 254f, out hub.takeoffLabel);
    }

    // Cards side by side. When there are more than the panel can show, the row can be dragged.
    private static RectTransform CardRow(Transform panel)
    {
        RectTransform window = UiParts.Area(panel, "Cards", UiParts.TopLeft, 16f, 38f, 372f, 120f);
        window.gameObject.AddComponent<RectMask2D>();
        RectTransform row = UiParts.Area(window, "Row", UiParts.TopLeft, 0f, 0f, 372f, 120f);
        HorizontalLayoutGroup list = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        list.spacing = 9f;
        list.childControlWidth = list.childControlHeight = true;
        list.childForceExpandWidth = list.childForceExpandHeight = true;
        ScrollRect scroll = window.gameObject.AddComponent<ScrollRect>();
        scroll.content = row; scroll.viewport = window;
        scroll.vertical = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        return row;
    }

    // A picture to press, with its name at the lower edge and an orange frame for the chosen one.
    private static RectTransform Card(Transform parent, string title, Texture picture, float nameHeight, int nameSize)
    {
        RectTransform card = UiParts.Area(parent, title, UiParts.TopLeft, 0f, 0f, 182f, 120f);
        RawImage image = card.gameObject.AddComponent<RawImage>();
        image.texture = picture;
        card.gameObject.AddComponent<Button>().targetGraphic = image;
        RectTransform strip = Side(card, "Name background", UiParts.Bottom, nameHeight);
        UiParts.Picture(strip, null, new Color(0.02f, 0.04f, 0.07f, 0.85f), false);
        Text name = UiParts.Label(strip, "Name", title, UiParts.Centre, 0f, 0f, 0f, 0f, nameSize, TextAnchor.MiddleCenter, Color.white);
        name.rectTransform.anchorMin = Vector2.zero; name.rectTransform.anchorMax = Vector2.one;
        RectTransform frame = UiParts.Fill(card, "Selected frame");
        foreach (Vector2 side in new Vector2[] { UiParts.Top, UiParts.Bottom, UiParts.Left, UiParts.Right })
            UiParts.Picture(Side(frame, "Edge", side, 3f), null, UiParts.Orange, false);
        return card;
    }

    // A strip along one side of its parent.
    private static RectTransform Side(Transform parent, string name, Vector2 side, float thickness)
    {
        RectTransform strip = UiParts.Fill(parent, name);
        bool flat = side.x == 0.5f;
        strip.anchorMin = new Vector2(flat ? 0f : side.x, flat ? side.y : 0f);
        strip.anchorMax = new Vector2(flat ? 1f : side.x, flat ? side.y : 1f);
        strip.pivot = side;
        strip.sizeDelta = flat ? new Vector2(0f, thickness) : new Vector2(thickness, 0f);
        strip.anchoredPosition = Vector2.zero;
        return strip;
    }

    private static Text Stat(Transform panel, string caption, float x, out Text label)
    {
        label = UiParts.Label(panel, caption, caption, UiParts.TopLeft, x, 235f, 124f, 20f, 15, TextAnchor.MiddleLeft, UiParts.Muted);
        return UiParts.Label(panel, caption + " value", "-", UiParts.TopLeft, x, 253f, 120f, 34f, 27, TextAnchor.MiddleLeft, Color.white);
    }

    private static void Locations(SimulatorHub hub, Transform screen)
    {
        RectTransform panel = UiParts.Panel(screen, "Location", UiParts.BottomLeft, 40f, 24f, 404f, 172f);
        Caption(panel, "LOCATION");
        hub.locations = new LocationChoice[] {
            Location(hub, panel, 0, "Modern City", "ModernCity", "City.jpg"),
            Location(hub, panel, 1, "Civilian Airport", "CivilianAirport", "Airport.jpg")
        };
        hub.locations[0].place = Place("City", new Vector3(-24f, 0f, 46f), 25f);
        hub.locations[1].place = Place("Airport", new Vector3(3160f, 0f, -2778f), 45f);
    }

    private static LocationChoice Location(SimulatorHub hub, Transform panel, int index, string title, string sceneName, string picture)
    {
        LocationChoice choice = new LocationChoice();
        choice.title = title; choice.sceneName = sceneName;
        RectTransform card = Card(panel, title, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/UI/" + picture), 30f, 20);
        card.anchoredPosition = new Vector2(16f + index * 190f, -38f);
        UiParts.Click(card.GetComponent<Button>(), hub.SelectLocation, index);
        choice.selectedFrame = card.Find("Selected frame").gameObject;
        return choice;
    }

    private static void Coordinates(SimulatorHub hub, Transform screen)
    {
        RectTransform panel = UiParts.Panel(screen, "Launch pad position", UiParts.BottomLeft, 456f, 24f, 272f, 172f);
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

    // Between the launch pad position and the start button.
    private static void Weather(SimulatorHub hub, Transform screen)
    {
        RectTransform panel = UiParts.Panel(screen, "Weather", UiParts.BottomRight, 250f, 24f, 290f, 172f);
        Caption(panel, "WEATHER");
        hub.weatherValue = Choice(panel, "Weather", 36f, hub.ChangeWeather);
        hub.timeValue = Choice(panel, "Time", 80f, hub.ChangeTime);
        hub.windValue = Choice(panel, "Wind", 124f, hub.ChangeWind);
    }

    private static Text Choice(Transform panel, string caption, float y, UnityEngine.Events.UnityAction<int> change)
    {
        UiParts.Label(panel, caption + " caption", caption, UiParts.TopLeft, 16f, y, 90f, 40f, 20, TextAnchor.MiddleLeft, UiParts.Muted);
        UiParts.Click(UiParts.IconButton(panel, caption + " previous", "left", UiParts.TopLeft, 98f, y, 44f, 40f, 22f), change, -1);
        UiParts.Click(UiParts.IconButton(panel, caption + " next", "right", UiParts.TopRight, 14f, y, 44f, 40f, 22f), change, 1);
        return UiParts.Label(panel, caption, "-", UiParts.TopLeft, 144f, y, 86f, 40f, 21, TextAnchor.MiddleCenter, Color.white);
    }

    // Signal of the remote control, as on the flight screen. Pressing it opens the setup with all details.
    private static void Controller(SimulatorHub hub, Transform screen)
    {
        Button sign = UiParts.Button(screen, "Remote control", UiParts.TopRight, 110f, 28f, 104f, 58f, UiParts.PanelColor);
        UiParts.Click(sign, hub.OpenControllerSetup);
        UiParts.Picture(UiParts.Fill(sign.transform, "Frame"), "button_line", UiParts.LineColor, false);
        UiParts.Label(sign.transform, "Caption", "RC", UiParts.Left, 16f, 0f, 34f, 40f, 24, TextAnchor.MiddleLeft, Color.white);
        UiParts.SignalBars(sign.transform, hub.rcBars, 53f, 17f, hub.barOff);
        hub.rcMissing = UiParts.Picture(UiParts.Area(sign.transform, "No signal", UiParts.TopLeft, 51f, 15f, 17f, 17f), "close", hub.barWeak, false).gameObject;
        hub.rcSign = sign.gameObject;
    }

    // One line about a mistake in the settings file. The box is as wide as its text.
    private static void Problem(SimulatorHub hub, Transform screen)
    {
        RectTransform box = UiParts.Panel(screen, "Settings file message", UiParts.TopRight, 40f, 96f, 500f, 32f);
        box.Find("Frame").gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        HorizontalLayoutGroup row = box.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(14, 14, 0, 0);
        row.childControlWidth = row.childControlHeight = true;
        box.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        hub.problemText = UiParts.Label(box, "Message", "", UiParts.Centre, 0f, 0f, 472f, 32f, 17, TextAnchor.MiddleLeft, hub.messageError);
        hub.problemText.horizontalOverflow = HorizontalWrapMode.Overflow;
        hub.problemBox = box.gameObject;
    }

    private static void Caption(Transform panel, string text)
    {
        UiParts.Label(panel, "Caption", text, UiParts.TopLeft, 16f, 8f, 250f, 26f, 18, TextAnchor.MiddleLeft, UiParts.Orange);
    }

    private static void SettingsWindow(SimulatorHub hub, Transform screen)
    {
        RectTransform area = UiParts.Fill(screen, "Settings window");
        UiParts.Picture(area, null, new Color(0.01f, 0.02f, 0.04f, 0.62f), true);
        RectTransform window = UiParts.Panel(area, "Window", UiParts.Centre, 0f, 0f, 660f, 500f);
        window.GetComponent<Image>().color = new Color(0.035f, 0.065f, 0.105f, 0.97f);
        UiParts.Label(window, "Title", "SETTINGS", UiParts.TopLeft, 34f, 20f, 300f, 44f, 36, TextAnchor.MiddleLeft, Color.white);
        UiParts.Click(UiParts.IconButton(window, "Close", "close", UiParts.TopRight, 24f, 18f, 52f, 48f, 26f), hub.CloseSettings);
        hub.settings = FlightHudBuilder.SettingsRows(window, 34f, 86f, 592f);
        Button setup = UiParts.TextButton(window, "CONTROLLER SETUP", UiParts.BottomLeft, 34f, 28f, 270f, 54f, 22, false);
        UiParts.Click(setup, hub.OpenControllerSetup);
        hub.setupButton = setup.gameObject;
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
