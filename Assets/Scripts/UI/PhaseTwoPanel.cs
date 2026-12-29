using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.Bluetooth;
using UAVSimulator.InputSystem;

namespace UAVSimulator.UI
{
    public sealed class PhaseTwoPanel : MonoBehaviour
    {
        public ControllerInputManager inputManager;
        public Text statusText;
        public Text[] channelTexts = new Text[8];
        public Text[] deviceTexts = new Text[6];
        public Text calibrationText;
        private readonly string[] deviceAddresses = new string[6];
        private BluetoothSppClient client;
        private CalibrationProfile calibration;
        private int selectedChannel;
        private float nextRefresh;

        private void Start()
        {
            client = new BluetoothSppClient();
            calibration = new CalibrationProfile();
            calibration.Load();
            RefreshDevices();
            RefreshCalibrationText();
        }

        private void Update()
        {
            if (Time.realtimeSinceStartup < nextRefresh) return;
            nextRefresh = Time.realtimeSinceStartup + 0.1f;
            string status = !client.Available ? "Bluetooth unavailable (keyboard works on PC)" :
                !client.Enabled ? "Bluetooth disabled: enable it in Android settings" :
                client.Connected ? "Connected" : "Disconnected / reconnecting";
            if (inputManager.AwaitingSafeResume && inputManager.BluetoothProvider != null &&
                inputManager.BluetoothProvider.HasSignal)
                status += " | Disarm, throttle low, press Resume";
            else if (inputManager.SignalLost) status += " | SIGNAL LOST - SIMULATION PAUSED";
            if (client.Error.Length != 0) status += " | " + client.Error;
            statusText.text = status + " | Provider: " + inputManager.ProviderName;
            for (int i = 0; i < 8; i++) {
                float value = inputManager.Channels.Get(i);
                int raw = inputManager.BluetoothProvider == null ? -1 :
                    inputManager.BluetoothProvider.raw[i];
                channelTexts[i].text = "CH" + (i + 1) + "  raw " + raw + "  value " + value.ToString("F2");
            }
        }

        public void RefreshDevices()
        {
            if (client == null) return;
            string listing = client.PairedDevices();
            string[] lines = listing.Length == 0 ? new string[0] : listing.Split('\n');
            for (int i = 0; i < deviceTexts.Length; i++) {
                deviceAddresses[i] = "";
                deviceTexts[i].text = "";
                if (i >= lines.Length) continue;
                int separator = lines[i].IndexOf('|');
                if (separator < 0) continue;
                deviceAddresses[i] = lines[i].Substring(0, separator);
                deviceTexts[i].text = lines[i].Substring(separator + 1) + "  " + deviceAddresses[i];
            }
        }

        public void SelectDevice(int index)
        {
            if (index < 0 || index >= deviceAddresses.Length || deviceAddresses[index].Length == 0) return;
            client.Connect(deviceAddresses[index]);
            inputManager.UseBluetooth(client, calibration);
        }

        public void Disconnect() { client.Disconnect(); inputManager.UseKeyboard(); }
        public void UseKeyboard() { inputManager.UseKeyboard(); }
        public void Resume() { inputManager.TryResume(); }
        public void NextChannel() { selectedChannel = (selectedChannel + 1) % 8; RefreshCalibrationText(); }
        public void CaptureMinimum() { Capture(0); }
        public void CaptureCenter() { Capture(1); }
        public void CaptureMaximum() { Capture(2); }
        private void Capture(int point)
        {
            if (inputManager.BluetoothProvider == null || !inputManager.BluetoothProvider.HasSignal) return;
            int raw = inputManager.BluetoothProvider.raw[calibration.sourceChannel[selectedChannel]];
            if (point == 0) calibration.minimum[selectedChannel] = raw;
            if (point == 1) calibration.center[selectedChannel] = raw;
            if (point == 2) calibration.maximum[selectedChannel] = raw;
            RefreshCalibrationText();
        }
        public void NextSource()
        {
            calibration.sourceChannel[selectedChannel] = (calibration.sourceChannel[selectedChannel] + 1) % 8;
            RefreshCalibrationText();
        }
        public void ToggleReverse()
        {
            calibration.reversed[selectedChannel] = !calibration.reversed[selectedChannel];
            RefreshCalibrationText();
        }
        public void ToggleLayout()
        {
            calibration.layout = calibration.layout == 1 ? 2 : 1;
            RefreshCalibrationText();
        }
        public void IncreaseDeadZone() { calibration.deadZone = Mathf.Min(0.3f, calibration.deadZone + 0.01f); RefreshCalibrationText(); }
        public void DecreaseDeadZone() { calibration.deadZone = Mathf.Max(0f, calibration.deadZone - 0.01f); RefreshCalibrationText(); }
        public void IncreaseSensitivity() { calibration.sensitivity = Mathf.Min(2f, calibration.sensitivity + 0.1f); RefreshCalibrationText(); }
        public void DecreaseSensitivity() { calibration.sensitivity = Mathf.Max(0.2f, calibration.sensitivity - 0.1f); RefreshCalibrationText(); }
        public void IncreaseSmoothing() { calibration.smoothing = Mathf.Min(1f, calibration.smoothing + 0.02f); RefreshCalibrationText(); }
        public void DecreaseSmoothing() { calibration.smoothing = Mathf.Max(0f, calibration.smoothing - 0.02f); RefreshCalibrationText(); }
        public void Save() { calibration.Save(); RefreshCalibrationText(); }
        private void RefreshCalibrationText()
        {
            if (calibrationText == null) return;
            int i = selectedChannel;
            calibrationText.text = "CH" + (i + 1) + " source CH" + (calibration.sourceChannel[i] + 1) +
                "  min " + calibration.minimum[i] + " center " + calibration.center[i] +
                " max " + calibration.maximum[i] + " reverse " + calibration.reversed[i] +
                " | Mode " + calibration.layout + " | dead zone " + calibration.deadZone.ToString("F2") +
                " | sensitivity " + calibration.sensitivity.ToString("F1") +
                " | smoothing " + calibration.smoothing.ToString("F2");
        }

        private void OnDestroy()
        {
            if (client != null) client.Dispose();
            if (inputManager != null) inputManager.UseKeyboard();
        }
    }
}
