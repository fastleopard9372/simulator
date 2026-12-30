using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.Core;
using UAVSimulator.InputSystem;
using UAVSimulator.UI;

// Creates the first version of the controller setup screen (connect, check, calibrate).
// An existing scene is never changed: edit it by hand, or delete it to get this version again.
internal static class ControllerSetupBuilder
{
    public const string ScenePath = "Assets/Scenes/ControllerLab.unity";
    private static readonly string[] ChannelNames = { "Roll", "Pitch", "Throttle", "Yaw", "Arm", "Mode", "Camera", "Restart" };

    public static void CreateIfMissing() { if (!File.Exists(ScenePath)) Create(); }

    public static void Create()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject view = new GameObject("Main Camera");
        view.tag = "MainCamera";
        Camera camera = view.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.07f, 0.11f, 0.16f);
        view.AddComponent<AudioListener>();
        GameObject logic = new GameObject("Controller setup logic");
        logic.AddComponent<RuntimeConfiguration>();
        PhaseTwoPanel panel = logic.AddComponent<PhaseTwoPanel>();
        panel.inputManager = logic.AddComponent<ControllerInputManager>();

        Transform screen = UiParts.Canvas("Controller setup screen", 0).transform;
        UiParts.Picture(UiParts.Area(screen, "Title mark", UiParts.TopLeft, 40f, 24f, 6f, 58f), null, UiParts.Orange, false);
        UiParts.Label(screen, "Title", "CONTROLLER SETUP", UiParts.TopLeft, 60f, 20f, 600f, 42f, 38, TextAnchor.MiddleLeft, Color.white);
        UiParts.Label(screen, "Subtitle", "Pair the HC-05 or HC-06 module in the Android settings first.", UiParts.TopLeft, 60f, 58f, 700f, 26f, 21, TextAnchor.MiddleLeft, UiParts.Muted);
        UiParts.Click(UiParts.TextButton(screen, "BACK TO MENU", UiParts.TopRight, 40f, 26f, 210f, 54f, 23, true), panel.BackToMenu);
        Connect(panel, screen);
        Channels(panel, screen);
        Calibrate(panel, screen);

        GameObject events = new GameObject("EventSystem");
        events.AddComponent<EventSystem>();
        events.AddComponent<StandaloneInputModule>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("Created " + ScenePath);
    }

    private static void Connect(PhaseTwoPanel panel, Transform screen)
    {
        RectTransform area = Step(screen, "1   CONNECT", UiParts.TopLeft, 40f, 104f, 640f, 386f);
        panel.statusText = UiParts.Label(area, "Status", "", UiParts.TopLeft, 16f, 36f, 608f, 48f, 19, TextAnchor.MiddleLeft, Color.white);
        for (int i = 0; i < panel.deviceTexts.Length; i++) {
            float y = 94f + i * 47f;
            Button choose = UiParts.TextButton(area, "CONNECT", UiParts.TopLeft, 16f, y, 112f, 41f, 19, false);
            UiParts.Click(choose, panel.SelectDevice, i);
            panel.deviceButtons[i] = choose.gameObject;
            panel.deviceTexts[i] = UiParts.Label(area, "Device " + (i + 1), "", UiParts.TopLeft, 140f, y, 310f, 41f, 18, TextAnchor.MiddleLeft, Color.white);
        }
        Column(area, "REFRESH LIST", 0, panel.RefreshDevices);
        Column(area, "DISCONNECT", 1, panel.Disconnect);
        Column(area, "RESUME", 2, panel.Resume);
        Column(area, "KEYBOARD", 3, panel.UseKeyboard);
    }

    private static void Column(Transform area, string caption, int row, UnityAction action)
    {
        UiParts.Click(UiParts.TextButton(area, caption, UiParts.TopRight, 16f, 94f + row * 58f, 166f, 48f, 20, false), action);
    }

    private static void Channels(PhaseTwoPanel panel, Transform screen)
    {
        RectTransform area = Step(screen, "2   CHECK THE CHANNELS", UiParts.TopRight, 40f, 104f, 548f, 386f);
        for (int i = 0; i < 8; i++) {
            float y = 48f + i * 41f;
            UiParts.Label(area, ChannelNames[i], (i + 1) + "   " + ChannelNames[i], UiParts.TopLeft, 16f, y, 140f, 36f, 20, TextAnchor.MiddleLeft, UiParts.Muted);
            panel.channelTexts[i] = UiParts.Label(area, ChannelNames[i] + " value", "", UiParts.TopLeft, 150f, y, 170f, 36f, 20, TextAnchor.MiddleLeft, Color.white);
            panel.channelBars[i] = UiParts.Bar(area, ChannelNames[i] + " bar", UiParts.TopRight, 18f, y + 14f, 196f, 8f, UiParts.Orange);
        }
    }

    private static void Calibrate(PhaseTwoPanel panel, Transform screen)
    {
        RectTransform area = Step(screen, "3   CALIBRATE", UiParts.BottomLeft, 40f, 20f, 1200f, 198f);
        panel.calibrationText = UiParts.Label(area, "Calibration", "", UiParts.TopLeft, 16f, 36f, 1168f, 32f, 19, TextAnchor.MiddleLeft, Color.white);
        string[] captions = {
            "NEXT CHANNEL", "SET MINIMUM", "SET CENTRE", "SET MAXIMUM", "CHANGE INPUT", "REVERSE", "STICK MODE",
            "DEAD ZONE -", "DEAD ZONE +", "SENSITIVITY -", "SENSITIVITY +", "SMOOTHING -", "SMOOTHING +", "SAVE" };
        UnityAction[] actions = {
            panel.NextChannel, panel.CaptureMinimum, panel.CaptureCenter, panel.CaptureMaximum, panel.NextSource, panel.ToggleReverse, panel.ToggleLayout,
            panel.DecreaseDeadZone, panel.IncreaseDeadZone, panel.DecreaseSensitivity, panel.IncreaseSensitivity, panel.DecreaseSmoothing, panel.IncreaseSmoothing, panel.Save };
        for (int i = 0; i < captions.Length; i++) {
            Button button = UiParts.TextButton(area, captions[i], UiParts.TopLeft, 16f + i % 7 * 168f, 74f + i / 7 * 58f, 160f, 50f, 19, captions[i] == "SAVE");
            UiParts.Click(button, actions[i]);
        }
    }

    private static RectTransform Step(Transform screen, string caption, Vector2 corner, float x, float y, float width, float height)
    {
        RectTransform area = UiParts.Panel(screen, caption, corner, x, y, width, height);
        UiParts.Label(area, "Caption", caption, UiParts.TopLeft, 16f, 8f, 400f, 28f, 20, TextAnchor.MiddleLeft, UiParts.Orange);
        return area;
    }
}
