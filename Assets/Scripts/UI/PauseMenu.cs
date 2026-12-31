using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.Core;
using UAVSimulator.InputSystem;

namespace UAVSimulator.UI
{
    // Pause window. Its buttons call these functions; the flight session does the work.
    // Only the rows and the help for the chosen controller are shown.
    public sealed class PauseMenu : MonoBehaviour
    {
        public SettingsPanel settings;
        public Text device, weather, timeOfDay, wind, framesPerSecond;
        [Tooltip("Shown only with the remote control.")]
        public GameObject deviceRow;
        [Tooltip("How to fly with the chosen controller.")]
        public Text help;
        [HideInInspector] public SimulatorSession session;
        private float nextRefresh;

        private void OnEnable() { nextRefresh = 0f; }

        private void Update()
        {
            if (session == null || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            ControllerType type = session.Controllers.Selected;
            deviceRow.SetActive(type == ControllerType.Rc);
            help.text = Help(type);
            if (session.Controllers.Rc != null) device.text = (session.Controllers.Rc.HasSignal ? "" : "Searching: ") + session.Controllers.Rc.Name;
            if (session.Weather != null) {
                weather.text = session.Weather.weather.ToString();
                timeOfDay.text = session.Weather.phase.ToString();
                wind.text = session.Weather.WindMetres > 0f ? session.Weather.WindMetres.ToString("F0") + " m/s" : "Off";
            }
            // Measured once a second, so there is nothing to show in the first second.
            framesPerSecond.text = session.FramesPerSecond > 0f ? session.FramesPerSecond.ToString("F0") + " FPS" : "";
        }

        private static string Help(ControllerType type)
        {
            bool throttleLeft = SimulatorSettings.StickLayout == 2;
            if (type == ControllerType.Rc) return "REMOTE CONTROL\n" +
                (throttleLeft ? "Left stick   up, down, turn\nRight stick   move\n" : "Left stick   forward, back, turn\nRight stick   up, down, sideways\n") +
                "ARM   motors on\n" + ModeHelp("MODE   flight mode\n") + "CAMERA   next view\nHold CAMERA and move the right stick   turn the camera\nRESTART   back to the pad";
            if (type == ControllerType.Touch) return "TOUCHSCREEN\n" +
                (throttleLeft ? "Left stick   up, down, turn\nRight stick   move\n" : "Left stick   forward, back, turn\nRight stick   up, down, sideways\n") +
                "ARM   motors on\n" + (SimulatorConfig.On("SHOW_MODE") ? ModeHelp("Touch MODE   flight mode\n") : "") + "Touch the map   background\nTouch its top strip   map size\nDrag the picture   turn the camera\nTap twice   camera to the front";
            return "KEYBOARD\nW / S   up, down\nA / D   turn\nARROWS   move\n" +
                ModeHelp("1  2  3   flight mode\n") + "C   camera      Z / X   zoom\nT  G  F  H   turn the camera\nV   camera to the front\nM   map            R   restart\nESC   pause";
        }

        private static string ModeHelp(string line) { return ControllerInputManager.FixedMode > 0 ? "" : line; }

        public void Resume() { session.Resume(); }
        public void Restart() { session.Restart(); }
        public void ExitToMenu() { session.ReturnToHub(); }
        public void ChangeDevice(int step) { session.ChooseDevice(step); Refresh(); }
        public void ChangeWeather(int step) { if (session.Weather != null) session.ChangeWeather(step); Refresh(); }
        public void ChangeTimeOfDay(int step) { if (session.Weather != null) session.ChangeTimeOfDay(step); Refresh(); }
        public void ChangeWind(int step) { if (session.Weather != null) session.ChangeWind(step); Refresh(); }
    }
}
