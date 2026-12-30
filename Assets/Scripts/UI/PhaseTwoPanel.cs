using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.Bluetooth;
using UAVSimulator.InputSystem;

namespace UAVSimulator.UI
{
    // Controller setup screen (ControllerLab.unity): connect a Bluetooth controller, check and calibrate its channels.
    public sealed class PhaseTwoPanel : MonoBehaviour
    {
        public ControllerInputManager inputManager;
        public Text statusText;
        public Text[] channelTexts = new Text[8];
        public Image[] channelBars = new Image[8];
        public Text[] deviceTexts = new Text[6];
        [Tooltip("Connect buttons, one for each device text. Empty rows are hidden.")]
        public GameObject[] deviceButtons = new GameObject[6];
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
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) BackToMenu();       // also the Back button on Android
            if (Time.realtimeSinceStartup < nextRefresh) return;
            nextRefresh = Time.realtimeSinceStartup + 0.1f;
            string status = !client.Available ? "Bluetooth works only on Android. The keyboard works here." :
                !client.Enabled ? "Bluetooth is switched off. Switch it on in the Android settings." :
                client.Connected ? "Connected." : "Not connected.";
            if (inputManager.AwaitingSafeResume && inputManager.BluetoothProvider != null &&
                inputManager.BluetoothProvider.HasSignal)
                status += " Switch ARM off, lower the throttle and press Resume.";
            else if (inputManager.SignalLost) status += " No signal from the controller.";
            if (client.Available && client.Error.Length != 0) status += " " + client.Error;
            statusText.text = status + "  Active: " + inputManager.ProviderName;
            for (int i = 0; i < 8; i++) {
                float value = inputManager.Channels.Get(i);
                int raw = inputManager.BluetoothProvider == null ? -1 :
                    inputManager.BluetoothProvider.raw[i];
                channelTexts[i].text = (raw < 0 ? "" : raw + "   ") + value.ToString("F2");
                // Roll, pitch, yaw and camera rest in the middle; the others start at zero.
                bool centred = i == 0 || i == 1 || i == 3 || i == 6;
                if (channelBars[i] != null) channelBars[i].fillAmount = centred ? value * 0.5f + 0.5f : value;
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
            for (int i = 0; i < deviceButtons.Length; i++)
                if (deviceButtons[i] != null) deviceButtons[i].SetActive(deviceAddresses[i].Length > 0);
            if (deviceAddresses[0].Length == 0) deviceTexts[0].text = "No paired controller found.";
        }

        public void SelectDevice(int index)
        {
            if (index < 0 || index >= deviceAddresses.Length || deviceAddresses[index].Length == 0) return;
            client.Connect(deviceAddresses[index]);
            inputManager.UseBluetooth(client, calibration);
        }

        public void BackToMenu() { SceneManager.LoadScene(SimulatorSession.MenuScene); }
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
            calibrationText.text = "Channel " + (i + 1) + ":  input " + (calibration.sourceChannel[i] + 1) +
                ",  minimum " + calibration.minimum[i] + ",  centre " + calibration.center[i] +
                ",  maximum " + calibration.maximum[i] + (calibration.reversed[i] ? ",  reversed" : ",  normal") +
                "      Stick mode " + calibration.layout + "      Dead zone " + calibration.deadZone.ToString("F2") +
                "      Sensitivity " + calibration.sensitivity.ToString("F1") +
                "      Smoothing " + calibration.smoothing.ToString("F2");
        }

        private void OnDestroy()
        {
            if (client != null) client.Dispose();
            if (inputManager != null) inputManager.UseKeyboard();
        }
    }
}
