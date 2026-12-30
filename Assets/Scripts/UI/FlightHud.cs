using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.Aircraft;
using UAVSimulator.Core;
using UAVSimulator.FlightPhysics;
using UAVSimulator.InputSystem;
using UAVSimulator.Training;

namespace UAVSimulator.UI
{
    // Shows the flight on screen. The layout is in Assets/Resources/UI/FlightHud.prefab;
    // this script only fills in the values.
    public sealed class FlightHud : MonoBehaviour
    {
        [Header("Flight values")]
        public Text speed;
        public Text height, flightMode, throttleValue, batteryValue;
        public Image throttleBar, batteryBar;
        public CompassTape compass;

        [Header("Training")]
        public Text exerciseTitle;
        public Text guidance, flightTime;
        public Image progressBar;

        [Header("Coordinates and map")]
        public Text latitude;
        public Text longitude;
        public Minimap map;

        [Header("First-person view")]
        public GameObject horizon;
        public RectTransform horizonLine;

        [Header("Messages")]
        public GameObject stopPanel;
        public Text stopTitle, stopText, stopButtonText;
        public GameObject hintPanel;
        public Text hint, notice;

        [Header("Touch controls")]
        public GameObject touchControls;
        public VirtualStick leftStick, rightStick;
        public RectTransform leftKnob, rightKnob;
        public Image armButton;
        public Text armText, leftStickLabel, rightStickLabel;

        [Header("Stick display for keyboard and real controller")]
        public StickDisplay leftDisplay;
        public StickDisplay rightDisplay;

        public PauseMenu pauseMenu;

        [Header("Colours")]
        public Color normal = new Color(1f, 0.48f, 0.10f);
        public Color good = new Color(0.25f, 0.85f, 0.45f);
        public Color danger = new Color(1f, 0.30f, 0.26f);

        private SimulatorSession session;
        private float nextText, noticeEnds;
        private bool completedShown;
        private TrainingFlightMode shownMode;

        public void Bind(SimulatorSession owner, Texture2D mapPicture, Rect mapArea)
        {
            session = owner;
            pauseMenu.session = owner;
            map.Set(mapPicture, mapArea, owner.Geo, owner.Aircraft.StartPosition);
            map.gameObject.SetActive(SimulatorSettings.ShowMap);
            pauseMenu.gameObject.SetActive(false);
            stopPanel.SetActive(false);
            notice.text = "";
        }

        public void Pause() { session.TogglePause(); }
        public void Restart() { session.Restart(); }
        public void NextCamera() { session.NextCamera(); }
        public void NextFlightMode() { session.Controls.NextMode(); session.PlayClick(); }
        public void ToggleArm() { session.Controllers.ToggleTouchArm(); session.PlayClick(); }
        public void StopButton() { if (session.Controls.AwaitingSafeResume) session.Resume(); else session.Restart(); }

        public void ToggleMap()
        {
            SimulatorSettings.SetShowMap(!SimulatorSettings.ShowMap);
            map.gameObject.SetActive(SimulatorSettings.ShowMap);
            session.PlayClick();
        }

        public void ShowNotice(string text)
        {
            notice.text = text;
            noticeEnds = Time.unscaledTime + 1.8f;
        }

        private void Update()
        {
            if (session == null || session.Aircraft == null) return;
            if (UnityEngine.Input.GetKeyDown(KeyCode.M)) ToggleMap();
            Transform craft = session.Aircraft.transform;
            float heading = craft.eulerAngles.y;
            compass.Show(heading);
            if (map.gameObject.activeSelf) map.Show(craft.position, heading);
            ShowHorizon(craft);
            if (touchControls.activeSelf) {
                leftKnob.anchoredPosition = leftStick.Value * 58f;
                rightKnob.anchoredPosition = rightStick.Value * 58f;
            } else ShowSticks();
            if (Time.unscaledTime < nextText) return;
            nextText = Time.unscaledTime + 0.1f;
            ShowValues();
            ShowTraining();
            ShowMessages();
        }

        private bool ThrottleIsLeft { get { return session.Controls.ProviderName == "Keyboard" || SimulatorSettings.StickLayout == 2; } }

        private void ShowSticks()
        {
            SimulatorChannels c = session.Controls.Channels;
            float throttle = c.throttle * 2f - 1f;
            leftDisplay.Show(c.yaw, ThrottleIsLeft ? throttle : c.pitch);
            rightDisplay.Show(c.roll, ThrottleIsLeft ? c.pitch : throttle);
        }

        // Draws the line over the real horizon in the first-person picture.
        private void ShowHorizon(Transform craft)
        {
            bool visible = session.CameraRig.ModeIndex == 0;
            if (horizon.activeSelf != visible) horizon.SetActive(visible);
            if (!visible) return;
            float pitch = Mathf.DeltaAngle(0f, craft.eulerAngles.x), roll = Mathf.DeltaAngle(0f, craft.eulerAngles.z);
            float halfHeight = ((RectTransform)transform).rect.height * 0.5f;
            float distance = Mathf.Tan(Mathf.Clamp(pitch, -60f, 60f) * Mathf.Deg2Rad) /
                Mathf.Tan(session.CameraRig.ViewAngle * 0.5f * Mathf.Deg2Rad) * halfHeight;
            Quaternion tilt = Quaternion.Euler(0f, 0f, -roll);
            horizonLine.localRotation = tilt;
            horizonLine.anchoredPosition = tilt * new Vector3(0f, Mathf.Clamp(distance, -halfHeight, halfHeight), 0f);
        }

        private void ShowValues()
        {
            SimulationAircraft aircraft = session.Aircraft;
            float throttle = session.Controls.Channels.throttle;
            speed.text = aircraft.Airspeed.ToString("F1");
            height.text = aircraft.Height.ToString("F1");
            flightMode.text = aircraft.ModeName;
            if (aircraft.Mode != shownMode) { shownMode = aircraft.Mode; ShowNotice(aircraft.ModeName); }
            throttleValue.text = Mathf.RoundToInt(throttle * 100f) + "%";
            throttleBar.fillAmount = throttle;
            batteryValue.text = Mathf.CeilToInt(aircraft.Battery01 * 100f) + "%";
            batteryBar.fillAmount = aircraft.Battery01;
            batteryBar.color = aircraft.Battery01 > 0.25f ? good : danger;
            Vector3 position = aircraft.transform.position;
            latitude.text = GeoReference.LatitudeText(session.Geo.Latitude(position.z));
            longitude.text = GeoReference.LongitudeText(session.Geo.Longitude(position.x));
            ControllerSwitch controllers = session.Controllers;
            touchControls.SetActive(controllers.UsesTouch && !session.Paused);
            armText.text = controllers.TouchArmed ? "ARMED" : "ARM";
            armButton.color = controllers.TouchArmed ? good : normal;
            leftStickLabel.text = leftStick.holdVertical ? "THROTTLE / TURN" : "PITCH / TURN";
            rightStickLabel.text = rightStick.holdVertical ? "THROTTLE / ROLL" : "PITCH / ROLL";
            bool showDisplay = !controllers.UsesTouch && !session.Paused, keyboard = session.Controls.ProviderName == "Keyboard";
            leftDisplay.gameObject.SetActive(showDisplay);
            rightDisplay.gameObject.SetActive(showDisplay);
            leftDisplay.SetUp(ThrottleIsLeft ? "THROTTLE / TURN" : "PITCH / TURN", keyboard, SimulatorSettings.WasdIsLeftStick);
            rightDisplay.SetUp(ThrottleIsLeft ? "PITCH / ROLL" : "THROTTLE / ROLL", keyboard, !SimulatorSettings.WasdIsLeftStick);
        }

        private void ShowTraining()
        {
            TrainingDirector training = session.Training;
            exerciseTitle.text = TrainingDirector.Title(training.exercise).ToUpper();
            guidance.text = training.Guidance;
            int seconds = Mathf.FloorToInt(training.FlightSeconds);
            flightTime.text = (seconds / 60) + ":" + (seconds % 60).ToString("00");
            progressBar.fillAmount = training.Progress01;
            progressBar.color = training.Completed ? good : normal;
            if (training.Completed && !completedShown) ShowNotice("EXERCISE COMPLETE");
            completedShown = training.Completed;
        }

        private void ShowMessages()
        {
            string reason = session.StopReason;
            stopPanel.SetActive(reason.Length > 0 && !session.Paused);
            if (reason.Length > 0) {
                stopTitle.text = reason;
                stopText.text = session.StopHelp;
                stopButtonText.text = session.Controls.AwaitingSafeResume ? "RESUME" : "RESTART";
            }
            string help = session.TakeoffHelp;
            hintPanel.SetActive(help.Length > 0 && reason.Length == 0 && !session.Paused);
            hint.text = help;
            if (notice.text.Length > 0 && Time.unscaledTime > noticeEnds) notice.text = "";
        }
    }
}
