using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.InputSystem;

namespace UAVSimulator.UI
{
    // Controller setup screen (ControllerLab.unity): choose the remote control, check and calibrate its channels.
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
        private RcLink link;
        private CalibrationProfile calibration;
        private int selectedChannel;
        private float nextRefresh;

        private void Start()
        {
            link = RcLink.Open();
            calibration = link.Calibration;
            inputManager.SetProvider(link.Provider);
            RefreshDevices();
            RefreshCalibrationText();
            if (CalibrationProfile.FixedLayout == 0) return;
            foreach (Button button in calibrationText.transform.parent.GetComponentsInChildren<Button>())
                if (button.name == "STICK MODE") button.gameObject.SetActive(false);        // the settings file says it
        }

        private void Update()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) BackToMenu();       // also the Back button on Android
            if (Time.realtimeSinceStartup < nextRefresh) return;
            nextRefresh = Time.realtimeSinceStartup + 0.1f;
            string status = link.State;
            if (link.HasSignal) status += "   " + link.PacketsPerSecond + " packets in a second." + (inputManager.ArmIsOn ? "   ARM is on." : "");
            statusText.text = status;
            for (int i = 0; i < 8; i++) {
                float value = link.HasSignal ? calibration.Check(link.Provider.raw).Get(i) : 0f;
                channelTexts[i].text = link.HasSignal ? link.Provider.raw[i] + "   " + value.ToString("F2") : "";
                // Roll, pitch and yaw rest in the middle; the others start at zero.
                bool centred = i == 0 || i == 1 || i == 3;
                if (channelBars[i] != null) channelBars[i].fillAmount = centred ? value * 0.5f + 0.5f : value;
            }
        }

        public void RefreshDevices()
        {
            if (link == null) return;
            link.ReadDevices();
            for (int i = 0; i < deviceTexts.Length; i++) {
                bool used = i < link.DeviceCount;
                deviceTexts[i].text = used ? link.DeviceName(i) : i == 0 ? "No remote control found." : "";
                if (deviceButtons[i] != null) deviceButtons[i].SetActive(used);
            }
        }

        public void SelectDevice(int index) { link.Choose(index); }
        public void BackToMenu() { SceneManager.LoadScene(SimulatorSession.MenuScene); }
        public void NextChannel() { selectedChannel = (selectedChannel + 1) % 8; RefreshCalibrationText(); }
        public void CaptureMinimum() { Capture(0); }
        public void CaptureCenter() { Capture(1); }
        public void CaptureMaximum() { Capture(2); }
        private void Capture(int point)
        {
            if (!link.HasSignal) return;
            int raw = link.Provider.raw[calibration.sourceChannel[selectedChannel]];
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
                (CalibrationProfile.FixedLayout == 0 ? "      Stick mode " + calibration.layout : "") + "      Dead zone " + calibration.deadZone.ToString("F2") +
                "      Sensitivity " + calibration.sensitivity.ToString("F1") +
                "      Smoothing " + calibration.smoothing.ToString("F2");
        }

        // Changes that were not saved are forgotten.
        private void OnDestroy() { if (calibration != null) calibration.Load(); }
    }
}
