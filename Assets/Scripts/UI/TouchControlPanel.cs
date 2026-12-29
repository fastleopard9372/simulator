using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.InputSystem;

namespace UAVSimulator.UI
{
    public sealed class TouchControlPanel : MonoBehaviour
    {
        public ControllerInputManager inputManager;
        public VirtualStick left;
        public VirtualStick right;
        public Text status;
        private CalibrationProfile calibration;
        private TouchInputProvider provider;

        private void Start()
        {
            calibration = new CalibrationProfile();
            calibration.Load();
            provider = new TouchInputProvider(left, right, calibration);
            inputManager.SetProvider(provider);
        }
        private void Update()
        {
            status.text = "Touch Mode " + calibration.layout + " | " + (provider.armed ? "ARMED" : "DISARMED") +
                " | Throttle " + inputManager.Channels.throttle.ToString("F2");
        }
        public void ToggleMode()
        {
            provider.SetLayout(calibration.layout == 1 ? 2 : 1);
            calibration.Save();
        }
        public void ToggleArm() { provider.armed = !provider.armed; }
        public void ToggleInput()
        {
            if (inputManager.ProviderName == "Touch") inputManager.UseKeyboard();
            else inputManager.SetProvider(provider);
        }
    }
}
