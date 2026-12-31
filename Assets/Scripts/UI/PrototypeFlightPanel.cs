using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.InputSystem;
using UAVSimulator.FlightPhysics;
using UAVSimulator.CameraSystem;

namespace UAVSimulator.UI
{
    // Panel of the old test scenes MultirotorPrototype and FixedWingPrototype.
    public sealed class PrototypeFlightPanel : MonoBehaviour
    {
        public ControllerInputManager inputManager;
        public SimulationAircraft aircraft;
        public PrototypeCameraRig cameraRig;
        public Text status;
        public Text deviceText;
        private int selectedDevice;
        private float nextUpdate;

        private void Update()
        {
            Time.timeScale = inputManager.AwaitingSafeResume ? 0f : 1f;
            if (Time.realtimeSinceStartup < nextUpdate) return;
            nextUpdate = Time.realtimeSinceStartup + 0.15f;
            status.text = aircraft.profile.aircraftName + " | " + aircraft.ModeName +
                " | Alt " + aircraft.Altitude.ToString("F1") + " m | Speed " + aircraft.Airspeed.ToString("F1") +
                " m/s | Battery " + (aircraft.Battery01 * 100f).ToString("F0") + "% | " +
                (aircraft.Crashed ? "CRASHED - RESET" : inputManager.AwaitingSafeResume ?
                    "NO SIGNAL OR ARM IS ON" : inputManager.ProviderName) +
                " | Camera " + cameraRig.ModeName;
        }

        public void RefreshDevices() { RcLink.Open().ReadDevices(); selectedDevice = 0; ShowDevice(); }
        public void NextDevice()
        {
            if (RcLink.Open().DeviceCount > 0) selectedDevice = (selectedDevice + 1) % RcLink.Open().DeviceCount;
            ShowDevice();
        }
        private void ShowDevice()
        {
            deviceText.text = RcLink.Open().DeviceCount == 0 ? "No remote control" : "Selected: " + RcLink.Open().DeviceName(selectedDevice);
        }
        public void Connect() { RcLink.Open().Choose(selectedDevice); inputManager.SetProvider(RcLink.Open().Provider); }
        public void UseKeyboard() { RcLink.Close(); inputManager.UseKeyboard(); }
        public void Resume() { inputManager.TryResume(); }
        public void ResetAircraft() { aircraft.ResetAircraft(); }
        public void NextCamera() { cameraRig.NextMode(); }
        private void OnDestroy() { Time.timeScale = 1f; }
    }
}
