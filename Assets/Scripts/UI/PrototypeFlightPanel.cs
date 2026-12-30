using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.InputSystem;
using UAVSimulator.Bluetooth;
using UAVSimulator.FlightPhysics;
using UAVSimulator.CameraSystem;

namespace UAVSimulator.UI
{
    public sealed class PrototypeFlightPanel : MonoBehaviour
    {
        public ControllerInputManager inputManager;
        public SimulationAircraft aircraft;
        public PrototypeCameraRig cameraRig;
        public Text status;
        public Text deviceText;
        private BluetoothSppClient client;
        private CalibrationProfile calibration;
        private string[] deviceAddresses = new string[0];
        private string[] deviceNames = new string[0];
        private int selectedDevice;
        private float nextUpdate;

        private void Start()
        {
            client = new BluetoothSppClient();
            calibration = new CalibrationProfile();
            calibration.Load();
            RefreshDevices();
        }

        private void Update()
        {
            if (Time.realtimeSinceStartup < nextUpdate) return;
            nextUpdate = Time.realtimeSinceStartup + 0.15f;
            status.text = aircraft.profile.aircraftName + " | " + aircraft.ModeName +
                " | Alt " + aircraft.Altitude.ToString("F1") + " m | Speed " + aircraft.Airspeed.ToString("F1") +
                " m/s | Battery " + (aircraft.Battery01 * 100f).ToString("F0") + "% | " +
                (aircraft.Crashed ? "CRASHED - RESET" : inputManager.AwaitingSafeResume ?
                    "SIGNAL LOST - DISARM / LOW THROTTLE / RESUME" : inputManager.ProviderName) +
                " | Camera " + cameraRig.ModeName;
        }

        public void RefreshDevices()
        {
            string listing = client.PairedDevices();
            string[] lines = listing.Length == 0 ? new string[0] : listing.Split('\n');
            deviceAddresses = new string[lines.Length];
            deviceNames = new string[lines.Length];
            for (int i = 0; i < lines.Length; i++) {
                int separator = lines[i].IndexOf('|');
                if (separator < 0) continue;
                deviceAddresses[i] = lines[i].Substring(0, separator);
                deviceNames[i] = lines[i].Substring(separator + 1);
            }
            selectedDevice = 0;
            ShowDevice();
        }
        public void NextDevice()
        {
            if (deviceAddresses.Length > 0) selectedDevice = (selectedDevice + 1) % deviceAddresses.Length;
            ShowDevice();
        }
        private void ShowDevice()
        {
            deviceText.text = deviceAddresses.Length == 0 ? "No paired SPP device" :
                "Selected: " + deviceNames[selectedDevice] + " " + deviceAddresses[selectedDevice];
        }
        public void Connect()
        {
            if (deviceAddresses.Length == 0 || string.IsNullOrEmpty(deviceAddresses[selectedDevice])) return;
            client.Connect(deviceAddresses[selectedDevice]);
            inputManager.UseBluetooth(client, calibration);
        }
        public void UseKeyboard() { client.Disconnect(); inputManager.UseKeyboard(); }
        public void Resume() { inputManager.TryResume(); }
        public void ResetAircraft() { aircraft.ResetAircraft(); }
        public void NextCamera() { cameraRig.NextMode(); }
        private void OnDestroy() { if (client != null) client.Dispose(); }
    }
}
