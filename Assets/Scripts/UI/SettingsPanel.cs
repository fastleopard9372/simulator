using System;
using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.InputSystem;

namespace UAVSimulator.UI
{
    // Settings rows used by the main menu and the pause menu.
    // The arrow buttons call the Change functions with -1 or 1.
    public sealed class SettingsPanel : MonoBehaviour
    {
        public Text graphics, volume, fieldOfView, cameraDistance, cameraShake;
        [Tooltip("Hidden while STICK_MODE in the settings file says which one is used, and with the keyboard.")]
        public Text stickLayout;
        public event Action Changed;

        private void OnEnable() { Refresh(); }

        public void ChangeGraphics(int step) { SimulatorSettings.SetGraphics((SimulatorSettings.Graphics + step + 3) % 3); Done(); }
        public void ChangeVolume(int step) { SimulatorSettings.SetVolume(SimulatorSettings.Volume + step * 0.1f); Done(); }
        public void ChangeFieldOfView(int step) { SimulatorSettings.SetFieldOfView(SimulatorSettings.FieldOfView + step * 5f); Done(); }
        public void ChangeCameraDistance(int step) { SimulatorSettings.SetFollowDistance(SimulatorSettings.FollowDistance + step); Done(); }
        public void ChangeCameraShake(int step) { SimulatorSettings.SetShake(!SimulatorSettings.Shake); Done(); }

        public void ChangeStickLayout(int step) { SimulatorSettings.SetStickLayout(3 - SimulatorSettings.StickLayout); Done(); }

        private void Done()
        {
            Refresh();
            if (Changed != null) Changed();
        }

        public void Refresh()
        {
            graphics.text = SimulatorSettings.GraphicsName;
            volume.text = Mathf.RoundToInt(SimulatorSettings.Volume * 100f) + " %";
            fieldOfView.text = SimulatorSettings.FieldOfView.ToString("F0") + " deg";
            cameraDistance.text = SimulatorSettings.FollowDistance.ToString("F0") + " m";
            cameraShake.text = SimulatorSettings.Shake ? "On" : "Off";
            stickLayout.text = SimulatorSettings.StickLayout == 2 ? "Throttle left" : "Throttle right";
            stickLayout.transform.parent.gameObject.SetActive(CalibrationProfile.FixedLayout == 0 && ControllerSwitch.Wanted != ControllerType.Keyboard);
        }
    }
}
