using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.InputSystem;
using UAVSimulator.UI;

// Creates the first version of the flight screen as Assets/Resources/UI/FlightHud.prefab.
// An existing prefab is never changed: edit it by hand, or delete it to get this version again.
internal static class FlightHudBuilder
{
    public const string PrefabPath = "Assets/Resources/UI/FlightHud.prefab";

    public static void CreateIfMissing()
    {
        if (File.Exists(PrefabPath)) return;
        if (!AssetDatabase.IsValidFolder("Assets/Resources/UI")) AssetDatabase.CreateFolder("Assets/Resources", "UI");
        GameObject root = UiParts.Canvas("FlightHud", 0);
        FlightHud hud = root.AddComponent<FlightHud>();
        Horizon(hud);
        CameraTilt(hud);
        TouchControls(hud);
        hud.leftDisplay = Display(hud.transform, "Left stick display", UiParts.BottomLeft, false);
        hud.rightDisplay = Display(hud.transform, "Right stick display", UiParts.BottomRight, true);
        Compass(hud);
        Buttons(hud);
        RemoteControl(hud);
        Training(hud);
        Coordinates(hud);
        Values(hud);
        Messages(hud);
        Pause(hud);
        PrefabUtility.CreatePrefab(PrefabPath, root);
        Object.DestroyImmediate(root);
        Debug.Log("Created " + PrefabPath);
    }

    private static void Horizon(FlightHud hud)
    {
        RectTransform area = UiParts.Fill(hud.transform, "FPV horizon");
        hud.horizon = area.gameObject;
        Color tint = new Color(1f, 1f, 1f, 0.85f);
        hud.horizonLine = UiParts.Area(area, "Horizon line", UiParts.Centre, 0f, 0f, 520f, 2f);
        UiParts.Picture(UiParts.Area(hud.horizonLine, "Left part", UiParts.Left, 0f, 0f, 190f, 2f), null, tint, false);
        UiParts.Picture(UiParts.Area(hud.horizonLine, "Right part", UiParts.Right, 0f, 0f, 190f, 2f), null, tint, false);
        RectTransform nose = UiParts.Area(area, "Nose marker", UiParts.Centre, 0f, 0f, 90f, 3f);
        UiParts.Picture(UiParts.Area(nose, "Left part", UiParts.Left, 0f, 0f, 30f, 3f), null, UiParts.Orange, false);
        UiParts.Picture(UiParts.Area(nose, "Right part", UiParts.Right, 0f, 0f, 30f, 3f), null, UiParts.Orange, false);
        UiParts.Picture(UiParts.Area(nose, "Centre", UiParts.Centre, 0f, 0f, 7f, 7f), "circle", UiParts.Orange, false);
        area.gameObject.SetActive(false);
    }

    // Scale at the left edge with the tilt of the onboard camera: 0 is the horizon, -90 straight down.
    private static void CameraTilt(FlightHud hud)
    {
        RectTransform area = UiParts.Area(hud.transform, "Camera tilt", UiParts.Left, 24f, 26f, 90f, 190f);
        hud.tiltPanel = area.gameObject;
        RectTransform zero = UiParts.Area(area, "Horizon", UiParts.Left, 0f, 46f, 90f, 2f);
        int[] marks = { 30, 15, 0, -15, -30, -45, -60, -75, -90 };
        foreach (int mark in marks) {
            bool main = mark % 45 == 0;
            UiParts.Picture(UiParts.Area(zero, "Mark " + mark, UiParts.Left, 0f, mark * hud.tiltScale, main ? 16f : 9f, 2f), null, new Color(1f, 1f, 1f, main ? 0.9f : 0.55f), false);
        }
        hud.tiltPointer = UiParts.Area(zero, "Pointer", UiParts.Left, 18f, 0f, 70f, 26f);
        RectTransform arrow = UiParts.Area(hud.tiltPointer, "Arrow", UiParts.Left, 0f, 0f, 16f, 16f);
        UiParts.Picture(arrow, "left", UiParts.Orange, false);
        hud.tiltValue = UiParts.WithShadow(UiParts.Label(hud.tiltPointer, "Value", "0\u00b0", UiParts.Left, 18f, 0f, 52f, 26f, 21, TextAnchor.MiddleLeft, Color.white));
        area.gameObject.SetActive(false);
    }

    private static void TouchControls(FlightHud hud)
    {
        RectTransform area = UiParts.Fill(hud.transform, "Touch controls");
        hud.touchControls = area.gameObject;
        hud.leftStick = Stick(area, "Left stick", UiParts.BottomLeft, out hud.leftKnob, out hud.leftStickLabel);
        hud.rightStick = Stick(area, "Right stick", UiParts.BottomRight, out hud.rightKnob, out hud.rightStickLabel);
        Button arm = UiParts.TextButton(area, "ARM", UiParts.BottomLeft, 60f, 252f, 124f, 50f, 24, true);
        UiParts.Click(arm, hud.ToggleArm);
        hud.armButton = arm.GetComponent<Image>();
        hud.armText = arm.GetComponentInChildren<Text>();
        area.gameObject.SetActive(false);
    }

    private static VirtualStick Stick(Transform parent, string name, Vector2 corner, out RectTransform knob, out Text label)
    {
        RectTransform area = UiParts.Area(parent, name, corner, 26f, 24f, 192f, 192f);
        UiParts.Picture(area, "circle", new Color(0.035f, 0.065f, 0.105f, 0.5f), true);
        UiParts.Picture(UiParts.Fill(area, "Ring"), "ring", new Color(1f, 1f, 1f, 0.4f), false);
        knob = UiParts.Area(area, "Knob", UiParts.Centre, 0f, 0f, 76f, 76f);
        UiParts.Picture(knob, "circle", new Color(1f, 1f, 1f, 0.75f), false);
        label = UiParts.WithShadow(UiParts.Label(area, "Label", "", UiParts.Top, 0f, -22f, 220f, 20f, 16, TextAnchor.MiddleCenter, Color.white));
        return area.gameObject.AddComponent<VirtualStick>();
    }

    // Stick with its keys around it. It shows what the pilot does with the keyboard or a real controller.
    private static StickDisplay Display(Transform parent, string name, Vector2 corner, bool rightHand)
    {
        RectTransform area = UiParts.Area(parent, name, corner, 34f, 18f, 176f, 186f);
        StickDisplay display = area.gameObject.AddComponent<StickDisplay>();
        RectTransform gate = UiParts.Area(area, "Stick", UiParts.Bottom, 0f, 34f, 100f, 100f);
        UiParts.Picture(gate, "circle", new Color(0.035f, 0.065f, 0.105f, 0.6f), false);
        UiParts.Picture(UiParts.Fill(gate, "Ring"), "ring", new Color(1f, 1f, 1f, 0.45f), false);
        UiParts.Picture(UiParts.Area(gate, "Horizontal line", UiParts.Centre, 0f, 0f, 76f, 1f), null, UiParts.LineColor, false);
        UiParts.Picture(UiParts.Area(gate, "Vertical line", UiParts.Centre, 0f, 0f, 1f, 76f), null, UiParts.LineColor, false);
        display.knob = UiParts.Area(gate, "Knob", UiParts.Centre, 0f, 0f, 34f, 34f);
        UiParts.Picture(display.knob, "circle", UiParts.Orange, false);
        display.caption = UiParts.WithShadow(UiParts.Label(area, "Caption", "", UiParts.Top, 0f, 0f, 176f, 18f, 15, TextAnchor.MiddleCenter, Color.white));
        Vector2[] places = { new Vector2(0f, 64f), new Vector2(0f, -64f), new Vector2(-66f, 0f), new Vector2(66f, 0f) };
        string[] names = { "W", "S", "A", "D" };
        float[] turns = { -90f, 90f, 0f, 180f };                      // the arrow in the picture points left
        for (int i = 0; i < 4; i++) {
            RectTransform key = UiParts.Area(gate, "Key " + (i + 1), UiParts.Centre, places[i].x, places[i].y, 27f, 27f);
            display.keys[i] = UiParts.Picture(key, "button", display.released, false);
            display.letters[i] = UiParts.Label(key, "Letter", names[i], UiParts.Centre, 0f, 0f, 27f, 27f, 18, TextAnchor.MiddleCenter, Color.white).gameObject;
            RectTransform arrow = UiParts.Area(key, "Arrow", UiParts.Centre, 0f, 0f, 15f, 15f);
            UiParts.Picture(arrow, "left", Color.white, false);
            arrow.localRotation = Quaternion.Euler(0f, 0f, turns[i]);
            display.arrows[i] = arrow.gameObject;
        }
        display.SetUp(rightHand ? "PITCH / ROLL" : "THROTTLE / TURN", true, !rightHand);
        return display;
    }

    private static void Compass(FlightHud hud)
    {
        RectTransform panel = UiParts.Panel(hud.transform, "Compass", UiParts.Top, 0f, 16f, 380f, 46f);
        panel.gameObject.AddComponent<Canvas>();                      // redraws alone, which is cheaper
        CompassTape tape = panel.gameObject.AddComponent<CompassTape>();
        tape.marks = UiParts.Area(panel, "Marks", UiParts.Top, 0f, 4f, 360f, 10f).gameObject.AddComponent<UiLines>();
        tape.marks.raycastTarget = false;
        string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        for (int i = 0; i < names.Length; i++)
            tape.letters[i] = UiParts.Label(panel, names[i], names[i], UiParts.Centre, 0f, -7f, 40f, 26f,
                i % 2 == 0 ? 23 : 17, TextAnchor.MiddleCenter, i == 0 ? UiParts.Orange : Color.white);
        UiParts.Picture(UiParts.Area(panel, "Pointer", UiParts.Top, 0f, 0f, 2f, 16f), null, UiParts.Orange, false);
        RectTransform value = UiParts.Panel(panel, "Heading", UiParts.Top, 0f, 48f, 74f, 30f);
        tape.headingValue = UiParts.Label(value, "Value", "000", UiParts.Centre, 0f, 0f, 70f, 28f, 21, TextAnchor.MiddleCenter, Color.white);
        hud.compass = tape;
    }

    private static void Buttons(FlightHud hud)
    {
        UiParts.Click(UiParts.IconButton(hud.transform, "Pause button", "pause", UiParts.TopLeft, 20f, 16f, 54f, 54f, 30f), hud.Pause);
        Button camera = UiParts.IconButton(hud.transform, "Camera button", "camera", UiParts.TopLeft, 82f, 16f, 54f, 54f, 32f);
        Button restart = UiParts.IconButton(hud.transform, "Restart button", "restart", UiParts.TopLeft, 144f, 16f, 54f, 54f, 32f);
        Button map = UiParts.IconButton(hud.transform, "Map button", "map", UiParts.TopRight, 308f, 16f, 54f, 54f, 32f);
        UiParts.Click(camera, hud.NextCamera); UiParts.Click(restart, hud.Restart); UiParts.Click(map, hud.ToggleMap);
        hud.cameraButton = camera.gameObject; hud.restartButton = restart.gameObject; hud.mapButton = map.gameObject;
    }

    // Signal strength and the ARM switch. Shown only with the remote control, in the place of the camera and restart buttons.
    private static void RemoteControl(FlightHud hud)
    {
        RectTransform panel = UiParts.Panel(hud.transform, "Remote control", UiParts.TopLeft, 82f, 16f, 248f, 54f);
        hud.rcPanel = panel.gameObject;
        UiParts.Label(panel, "Caption", "RC", UiParts.Left, 16f, 0f, 34f, 40f, 24, TextAnchor.MiddleLeft, Color.white);
        for (int i = 0; i < 4; i++)
            hud.rcBars[i] = UiParts.Picture(UiParts.Area(panel, "Signal " + (i + 1), UiParts.BottomLeft, 54f + i * 10f, 15f, 7f, 7f + i * 6f), null, hud.barOff, false);
        UiParts.Picture(UiParts.Area(panel, "Line", UiParts.Left, 106f, 0f, 1f, 34f), null, UiParts.LineColor, false);
        hud.rcState = UiParts.Label(panel, "State", "DISARMED", UiParts.Left, 118f, 0f, 124f, 40f, 23, TextAnchor.MiddleLeft, Color.white);
        panel.gameObject.SetActive(false);
    }

    private static void Training(FlightHud hud)
    {
        RectTransform panel = UiParts.Panel(hud.transform, "Training", UiParts.TopLeft, 20f, 80f, 310f, 98f);
        hud.trainingPanel = panel.gameObject;
        hud.exerciseTitle = UiParts.Label(panel, "Exercise", "FREE FLIGHT", UiParts.TopLeft, 16f, 8f, 210f, 26f, 20, TextAnchor.MiddleLeft, UiParts.Orange);
        hud.flightTime = UiParts.Label(panel, "Time", "0:00", UiParts.TopRight, 16f, 8f, 70f, 26f, 20, TextAnchor.MiddleRight, Color.white);
        hud.guidance = UiParts.Label(panel, "Task", "", UiParts.TopLeft, 16f, 35f, 280f, 46f, 18, TextAnchor.UpperLeft, Color.white);
        hud.guidance.lineSpacing = 0.85f;
        hud.progressBar = UiParts.Bar(panel, "Progress", UiParts.BottomLeft, 16f, 9f, 270f, 4f, UiParts.Orange);
    }

    private static void Coordinates(FlightHud hud)
    {
        RectTransform panel = UiParts.Panel(hud.transform, "Coordinates", UiParts.TopRight, 20f, 16f, 280f, 54f);
        hud.coordinates = panel.gameObject;
        UiParts.Label(panel, "Latitude caption", "LAT", UiParts.TopLeft, 16f, 4f, 50f, 24f, 17, TextAnchor.MiddleLeft, UiParts.Muted);
        UiParts.Label(panel, "Longitude caption", "LON", UiParts.TopLeft, 16f, 26f, 50f, 24f, 17, TextAnchor.MiddleLeft, UiParts.Muted);
        hud.latitude = UiParts.Label(panel, "Latitude", "0.000000 N", UiParts.TopRight, 16f, 4f, 170f, 24f, 21, TextAnchor.MiddleRight, Color.white);
        hud.longitude = UiParts.Label(panel, "Longitude", "0.000000 E", UiParts.TopRight, 16f, 26f, 170f, 24f, 21, TextAnchor.MiddleRight, Color.white);

        RectTransform area = UiParts.Area(hud.transform, "Minimap", UiParts.TopRight, 20f, 80f, 280f, 280f);
        area.gameObject.AddComponent<Canvas>();                       // redraws alone, which is cheaper
        area.gameObject.AddComponent<GraphicRaycaster>();             // the map can be touched
        Minimap map = area.gameObject.AddComponent<Minimap>();
        hud.map = map;
        RectTransform shape = UiParts.Fill(area, "Map shape");
        UiParts.Picture(shape, "panel", Color.white, false);
        shape.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        map.picture = UiParts.Fill(shape, "Picture").gameObject.AddComponent<RawImage>();
        map.picture.raycastTarget = false;
        map.picture.color = new Color(0.80f, 0.84f, 0.90f);             // a little darker, so the grid stands out
        map.grid = UiParts.Fill(shape, "Grid").gameObject.AddComponent<UiLines>();
        map.grid.raycastTarget = false;
        map.latitudeLabels = new Text[6];
        for (int i = 0; i < 6; i++) map.latitudeLabels[i] = GridLabel(shape, "Latitude " + (i + 1));
        map.longitudeLabels = new Text[5];
        for (int i = 0; i < 5; i++) map.longitudeLabels[i] = GridLabel(shape, "Longitude " + (i + 1));
        map.padIcon = UiParts.Area(shape, "Launch pad", UiParts.Centre, 0f, 0f, 24f, 24f);
        UiParts.Picture(map.padIcon, "helipad", UiParts.Orange, false);
        map.aircraftIcon = UiParts.Area(shape, "Aircraft", UiParts.Centre, 0f, 0f, 26f, 26f);
        UiParts.Picture(map.aircraftIcon, "aircraft", Color.white, false).gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        RectTransform strip = UiParts.Area(shape, "Top strip", UiParts.Top, 0f, 0f, 280f, 26f);
        UiParts.Picture(strip, null, new Color(0.035f, 0.065f, 0.105f, 0.8f), false);
        UiParts.Label(strip, "North", "N", UiParts.Centre, 0f, 0f, 30f, 26f, 21, TextAnchor.MiddleCenter, UiParts.Orange);
        map.gridSize = UiParts.Label(strip, "Grid size", "", UiParts.Left, 12f, 0f, 90f, 26f, 18, TextAnchor.MiddleLeft, Color.white);
        UiParts.Picture(UiParts.Area(strip, "Launch pad sign", UiParts.Right, 72f, 0f, 18f, 18f), "helipad", UiParts.Orange, false);
        map.padDistance = UiParts.Label(strip, "Distance to pad", "0 m", UiParts.Right, 10f, 0f, 60f, 26f, 18, TextAnchor.MiddleRight, Color.white);
        UiParts.Picture(UiParts.Fill(area, "Frame"), "panel_line", new Color(1f, 1f, 1f, 0.35f), false);
        UiParts.Click(UiParts.Button(area, "Next size", UiParts.Centre, 0f, 0f, 280f, 280f, Color.clear), hud.NextMapSize);
    }

    private static Text GridLabel(Transform parent, string name)
    {
        Text label = UiParts.WithShadow(UiParts.Label(parent, name, "", UiParts.Centre, 0f, 0f, 80f, 16f, 15, TextAnchor.LowerLeft, Color.white));
        label.rectTransform.pivot = Vector2.zero;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        return label;
    }

    private static void Values(FlightHud hud)
    {
        RectTransform panel = UiParts.Panel(hud.transform, "Flight values", UiParts.Bottom, 0f, 14f, 700f, 72f);
        hud.flightMode = Value(panel, "MODE", 0, null, 18);
        Button mode = UiParts.Button(panel, "Mode button", UiParts.Left, 4f, 0f, 134f, 64f, Color.clear);        // touching the mode changes it
        UiParts.Click(mode, hud.NextFlightMode);
        hud.modeButton = mode;
        hud.speed = Value(panel, "SPEED", 1, "m/s", 30);
        hud.height = Value(panel, "HEIGHT", 2, "m", 30);
        hud.throttleValue = Value(panel, "THROTTLE", 3, null, 26);
        hud.batteryValue = Value(panel, "BATTERY", 4, null, 26);
        hud.throttleBar = UiParts.Bar(panel, "Throttle bar", UiParts.BottomLeft, 436f, 10f, 108f, 5f, UiParts.Orange);
        hud.batteryBar = UiParts.Bar(panel, "Battery bar", UiParts.BottomLeft, 576f, 10f, 108f, 5f, hud.good);
    }

    private static Text Value(Transform panel, string caption, int column, string unit, int size)
    {
        float left = 16f + column * 140f;
        UiParts.Label(panel, caption + " caption", caption, UiParts.TopLeft, left, 6f, 120f, 20f, 16, TextAnchor.MiddleLeft, UiParts.Muted);
        if (unit != null) UiParts.Label(panel, caption + " unit", unit, UiParts.TopLeft, left + 76f, 34f, 40f, 24f, 18, TextAnchor.LowerLeft, UiParts.Muted);
        if (column > 0) UiParts.Picture(UiParts.Area(panel, "Line", UiParts.Left, left - 12f, 0f, 1f, 44f), null, UiParts.LineColor, false);
        return UiParts.Label(panel, caption, "0", UiParts.TopLeft, left, 26f, unit == null ? 120f : 72f, 32f, size, TextAnchor.MiddleLeft, Color.white);
    }

    private static void Messages(FlightHud hud)
    {
        RectTransform hint = UiParts.Panel(hud.transform, "Takeoff hint", UiParts.Bottom, 0f, 96f, 700f, 42f);
        hud.hintPanel = hint.gameObject;
        hud.hint = UiParts.Label(hint, "Text", "", UiParts.Centre, 0f, 0f, 680f, 40f, 20, TextAnchor.MiddleCenter, Color.white);
        hud.notice = UiParts.WithShadow(UiParts.Label(hud.transform, "Notice", "", UiParts.Centre, 0f, 170f, 900f, 60f, 40, TextAnchor.MiddleCenter, Color.white));

        RectTransform stop = UiParts.Panel(hud.transform, "Stop message", UiParts.Centre, 0f, 120f, 500f, 220f);
        hud.stopPanel = stop.gameObject;
        UiParts.Picture(UiParts.Area(stop, "Warning sign", UiParts.Top, 0f, 14f, 44f, 44f), "warning", hud.danger, false);
        hud.stopTitle = UiParts.Label(stop, "Title", "CRASHED", UiParts.Top, 0f, 58f, 480f, 46f, 38, TextAnchor.MiddleCenter, Color.white);
        hud.stopText = UiParts.Label(stop, "Text", "", UiParts.Top, 0f, 102f, 470f, 28f, 20, TextAnchor.MiddleCenter, UiParts.Muted);
        Button button = UiParts.TextButton(stop, "RESTART", UiParts.Bottom, 0f, 20f, 260f, 58f, 28, true);
        UiParts.Click(button, hud.StopButton);
        hud.stopButton = button.gameObject;
        hud.stopButtonText = button.GetComponentInChildren<Text>();
        stop.gameObject.SetActive(false);
    }

    private static void Pause(FlightHud hud)
    {
        RectTransform area = UiParts.Fill(hud.transform, "Pause menu");
        UiParts.Picture(area, null, new Color(0.01f, 0.02f, 0.04f, 0.62f), true);
        PauseMenu menu = area.gameObject.AddComponent<PauseMenu>();
        hud.pauseMenu = menu;
        RectTransform window = UiParts.Panel(area, "Window", UiParts.Centre, 0f, 0f, 940f, 620f);
        window.GetComponent<Image>().color = new Color(0.035f, 0.065f, 0.105f, 0.97f);
        UiParts.Label(window, "Title", "PAUSED", UiParts.TopLeft, 34f, 22f, 240f, 44f, 38, TextAnchor.MiddleLeft, Color.white);
        UiParts.Click(UiParts.TextButton(window, "RESUME", UiParts.TopLeft, 34f, 84f, 250f, 60f, 27, true), menu.Resume);
        UiParts.Click(UiParts.TextButton(window, "RESTART", UiParts.TopLeft, 34f, 154f, 250f, 54f, 24, false), menu.Restart);
        UiParts.Click(UiParts.TextButton(window, "EXIT TO MENU", UiParts.TopLeft, 34f, 218f, 250f, 54f, 24, false), menu.ExitToMenu);
        menu.help = UiParts.Label(window, "Help", "", UiParts.TopLeft, 34f, 296f, 266f, 260f, 18, TextAnchor.UpperLeft, UiParts.Muted);
        menu.framesPerSecond = UiParts.Label(window, "Frames per second", "", UiParts.BottomLeft, 34f, 18f, 120f, 24f, 18, TextAnchor.MiddleLeft, UiParts.Muted);
        UiParts.Picture(UiParts.Area(window, "Line", UiParts.TopLeft, 314f, 30f, 1f, 560f), null, UiParts.LineColor, false);

        const float left = 344f, width = 562f;
        RectTransform rows = UiParts.Rows(window, "Rows", left, 26f, width, 570f, 6f);
        menu.device = UiParts.Selector(rows, "Remote control", 0f, 0f, width, menu.ChangeDevice);
        menu.deviceRow = menu.device.transform.parent.gameObject;
        menu.weather = UiParts.Selector(rows, "Weather", 0f, 0f, width, menu.ChangeWeather);
        menu.timeOfDay = UiParts.Selector(rows, "Time of day", 0f, 0f, width, menu.ChangeTimeOfDay);
        menu.wind = UiParts.Selector(rows, "Wind", 0f, 0f, width, menu.ChangeWind);
        menu.settings = SettingsRows(rows, 0f, 0f, width);
        area.gameObject.SetActive(false);
    }

    // The same settings are shown in the main menu and in the pause menu.
    public static SettingsPanel SettingsRows(Transform parent, float x, float y, float width)
    {
        RectTransform area = UiParts.Rows(parent, "Settings", x, y, width, 330f, 6f);
        SettingsPanel panel = area.gameObject.AddComponent<SettingsPanel>();
        panel.graphics = UiParts.Selector(area, "Graphics", 0f, 0f, width, panel.ChangeGraphics);
        panel.volume = UiParts.Selector(area, "Volume", 0f, 0f, width, panel.ChangeVolume);
        panel.fieldOfView = UiParts.Selector(area, "Field of view", 0f, 0f, width, panel.ChangeFieldOfView);
        panel.cameraDistance = UiParts.Selector(area, "Camera distance", 0f, 0f, width, panel.ChangeCameraDistance);
        panel.cameraShake = UiParts.Selector(area, "Camera shake", 0f, 0f, width, panel.ChangeCameraShake);
        panel.keyboard = UiParts.Selector(area, "Keyboard", 0f, 0f, width, panel.ChangeKeyboard);
        panel.stickLayout = UiParts.Selector(area, "Stick mode", 0f, 0f, width, panel.ChangeStickLayout);
        return panel;
    }
}
