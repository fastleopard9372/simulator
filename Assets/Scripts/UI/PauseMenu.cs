using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.InputSystem;

namespace UAVSimulator.UI
{
    // Pause window. Its buttons call these functions; the flight session does the work.
    public sealed class PauseMenu : MonoBehaviour
    {
        public SettingsPanel settings;
        public Text controller, device, timeOfDay, wind, framesPerSecond;
        [Tooltip("Shown only while the RC controller is selected.")]
        public GameObject deviceRow;
        [Tooltip("List of keys, shown only while the keyboard is selected.")]
        public GameObject keyboardHelp;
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
            ControllerSwitch controllers = session.Controllers;
            controller.text = controllers.Name;
            deviceRow.SetActive(controllers.Selected == ControllerType.Bluetooth);
            keyboardHelp.SetActive(controllers.Selected == ControllerType.Keyboard);
            device.text = controllers.Device;
            if (session.Weather != null) {
                timeOfDay.text = session.Weather.phase.ToString();
                wind.text = session.Weather.windStrength > 0f ? session.Weather.windStrength.ToString("F2") : "Off";
            }
            // Measured once a second, so there is nothing to show in the first second.
            framesPerSecond.text = session.FramesPerSecond > 0f ? session.FramesPerSecond.ToString("F0") + " FPS" : "";
        }

        public void Resume() { session.Resume(); }
        public void Restart() { session.Restart(); }
        public void ExitToMenu() { session.ReturnToHub(); }
        public void ChangeController(int step) { session.ChangeController(step); Refresh(); }
        public void ChangeDevice(int step) { session.Controllers.StepDevice(step); Refresh(); }
        public void Connect() { session.Connect(); Refresh(); }
        public void ChangeTimeOfDay(int step) { if (session.Weather != null) session.Weather.ChangePhase(step); Refresh(); }
        public void ChangeWind(int step)
        {
            if (session.Weather != null) { if (step > 0) session.Weather.IncreaseWind(); else session.Weather.DecreaseWind(); }
            Refresh();
        }
    }
}
