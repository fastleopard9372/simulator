using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.Aircraft;
using UAVSimulator.CameraSystem;
using UAVSimulator.Core;
using UAVSimulator.FlightPhysics;
using UAVSimulator.InputSystem;
using UAVSimulator.Training;

namespace UAVSimulator.UI
{
    // Shows the flight on screen. The layout is in Assets/Resources/UI/FlightHud.prefab; this script fills in the values
    // and shows only the parts for the controller that is chosen in the settings file.
    public sealed class FlightHud : MonoBehaviour
    {
        [Header("Flight values")]
        public Text speed;
        public Text height, flightMode, throttleValue, batteryValue;
        public Image throttleBar, batteryBar;
        public CompassTape compass;

        [Header("Training")]
        public GameObject trainingPanel;
        public Text exerciseTitle;
        public Text guidance, flightTime;
        public Image progressBar;

        [Header("Coordinates and map")]
        public GameObject coordinates;
        public Text latitude;
        public Text longitude;
        public Minimap map;

        [Header("Cameras of the aircraft")]
        public GameObject horizon;
        public RectTransform horizonLine;
        public GameObject tiltPanel;
        public RectTransform tiltPointer;
        public Text tiltValue;
        [Tooltip("Pixels on the tilt scale for one degree.")]
        public float tiltScale = 1.35f;

        [Header("Messages")]
        public GameObject stopPanel;
        public Text stopTitle, stopText, stopButtonText;
        public GameObject stopButton;
        public GameObject hintPanel;
        public Text hint, notice;

        [Header("Only with the remote control")]
        public GameObject rcPanel;
        public Image[] rcBars = new Image[4];
        public Text rcState;

        [Header("Only for testing with the touchscreen")]
        public GameObject touchControls;
        public VirtualStick leftStick, rightStick;
        public RectTransform leftKnob, rightKnob;
        public Image armButton;
        public Text armText, leftStickLabel, rightStickLabel;

        [Header("Stick display for the remote control and the keyboard")]
        public StickDisplay leftDisplay;
        public StickDisplay rightDisplay;

        [Header("Buttons that a remote control has itself")]
        public GameObject cameraButton;
        public GameObject restartButton;
        public Button modeButton;
        public GameObject mapButton;

        public PauseMenu pauseMenu;

        [Header("Colours")]
        public Color normal = new Color(1f, 0.48f, 0.10f);
        public Color good = new Color(0.25f, 0.85f, 0.45f);
        public Color danger = new Color(1f, 0.30f, 0.26f);
        public Color barOff = new Color(1f, 1f, 1f, 0.22f);

        private SimulatorSession session;
        private float nextText, noticeEnds;
        private bool completedShown, showSticks;
        private TrainingFlightMode shownMode;
        private CameraView shownView;

        public void Bind(SimulatorSession owner)
        {
            session = owner;
            pauseMenu.session = owner;
            map.Set(owner.World, owner.Geo, owner.Aircraft.StartPosition);
            pauseMenu.gameObject.SetActive(false);
            stopPanel.SetActive(false);
            notice.text = "";
            shownView = owner.CameraRig.View;
            ShowInterface();
        }

        // CONTROLLER and the SHOW lines of the settings file decide what is on the screen.
        public void ShowInterface()
        {
            ControllerType type = session.Controllers.Selected;
            bool rc = type == ControllerType.Rc, buttons = SimulatorConfig.On("SHOW_BUTTONS");
            showSticks = type != ControllerType.Touch && SimulatorConfig.On("SHOW_STICKS");
            rcPanel.SetActive(rc);
            cameraButton.SetActive(!rc && buttons);
            restartButton.SetActive(!rc && buttons);
            modeButton.interactable = !rc;
            mapButton.SetActive(buttons && SimulatorConfig.On("SHOW_MAP"));
            map.gameObject.SetActive(SimulatorConfig.On("SHOW_MAP") && SimulatorSettings.ShowMap);
            coordinates.SetActive(SimulatorConfig.On("SHOW_MAP"));
            compass.gameObject.SetActive(SimulatorConfig.On("SHOW_COMPASS"));
            trainingPanel.SetActive(SimulatorConfig.On("SHOW_TRAINING"));
            nextText = 0f;
        }

        public void Pause() { session.TogglePause(); }
        public void Restart() { session.Restart(); }
        public void NextCamera() { session.NextCamera(); }
        public void NextFlightMode() { session.Controls.NextMode(); session.PlayClick(); }
        public void ToggleArm() { session.Controllers.ToggleTouchArm(); session.PlayClick(); }
        public void StopButton() { session.Restart(); }
        public void NextMapSize() { map.NextSize(); session.PlayClick(); }

        public void ToggleMap()
        {
            SimulatorSettings.SetShowMap(!SimulatorSettings.ShowMap);
            ShowInterface();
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
            if (session.Controls.UsesKeyboard && UnityEngine.Input.GetKeyDown(KeyCode.M)) ToggleMap();
            Transform craft = session.Aircraft.transform;
            float heading = craft.eulerAngles.y;
            if (compass.gameObject.activeSelf) compass.Show(heading);
            if (map.gameObject.activeSelf) map.Show(craft.position, heading, session.Aircraft.Height);
            ShowCameraSigns(craft);
            if (touchControls.activeSelf) {
                leftKnob.anchoredPosition = leftStick.Value * 58f;
                rightKnob.anchoredPosition = rightStick.Value * 58f;
            } else if (leftDisplay.gameObject.activeSelf) ShowSticks();
            if (Time.unscaledTime < nextText) return;
            nextText = Time.unscaledTime + 0.1f;
            ShowValues();
            ShowController();
            ShowTraining();
            ShowMessages();
        }

        private bool ThrottleIsLeft { get { return session.Controls.UsesKeyboard || SimulatorSettings.StickLayout == 2; } }

        private void ShowSticks()
        {
            SimulatorChannels c = session.Controls.Channels;
            float throttle = c.throttle * 2f - 1f;
            leftDisplay.Show(c.yaw, ThrottleIsLeft ? throttle : c.pitch);
            rightDisplay.Show(c.roll, ThrottleIsLeft ? c.pitch : throttle);
        }

        // Horizon line in the FPV picture, and the scale with the tilt of the onboard camera.
        private void ShowCameraSigns(Transform craft)
        {
            PrototypeCameraRig rig = session.CameraRig;
            if (rig.View != shownView) {
                shownView = rig.View;
                ShowNotice(rig.ModeName.ToUpper() + " CAMERA");
                session.PlayClick();
            }
            Switch(horizon, rig.View == CameraView.Fpv);
            Switch(tiltPanel, rig.View == CameraView.Onboard);
            if (rig.View == CameraView.Onboard) {
                tiltPointer.anchoredPosition = new Vector2(tiltPointer.anchoredPosition.x, -rig.Tilt * tiltScale);
                string text = Mathf.RoundToInt(-rig.Tilt) + "\u00b0";
                if (tiltValue.text != text) tiltValue.text = text;
            }
            if (rig.View != CameraView.Fpv) return;
            float pitch = Mathf.DeltaAngle(0f, craft.eulerAngles.x), roll = Mathf.DeltaAngle(0f, craft.eulerAngles.z);
            float halfHeight = ((RectTransform)transform).rect.height * 0.5f;
            float distance = Mathf.Tan(Mathf.Clamp(pitch, -60f, 60f) * Mathf.Deg2Rad) /
                Mathf.Tan(rig.ViewAngle * 0.5f * Mathf.Deg2Rad) * halfHeight;
            Quaternion tilt = Quaternion.Euler(0f, 0f, -roll);
            horizonLine.localRotation = tilt;
            horizonLine.anchoredPosition = tilt * new Vector3(0f, Mathf.Clamp(distance, -halfHeight, halfHeight), 0f);
        }

        private static void Switch(GameObject part, bool on) { if (part.activeSelf != on) part.SetActive(on); }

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
        }

        private void ShowController()
        {
            ControllerSwitch controllers = session.Controllers;
            Switch(touchControls, controllers.UsesTouch && !session.Paused);
            if (controllers.UsesTouch) {
                armText.text = controllers.TouchArmed ? "ARMED" : "ARM";
                armButton.color = controllers.TouchArmed ? good : normal;
                leftStickLabel.text = leftStick.holdVertical ? "THROTTLE / TURN" : "PITCH / TURN";
                rightStickLabel.text = rightStick.holdVertical ? "THROTTLE / ROLL" : "PITCH / ROLL";
            }
            Switch(leftDisplay.gameObject, showSticks && !session.Paused);
            Switch(rightDisplay.gameObject, showSticks && !session.Paused);
            if (showSticks) {
                bool keyboard = session.Controls.UsesKeyboard;
                leftDisplay.SetUp(ThrottleIsLeft ? "THROTTLE / TURN" : "PITCH / TURN", keyboard, SimulatorSettings.WasdIsLeftStick);
                rightDisplay.SetUp(ThrottleIsLeft ? "PITCH / ROLL" : "THROTTLE / ROLL", keyboard, !SimulatorSettings.WasdIsLeftStick);
            }
            if (controllers.Rc == null) return;
            // Good programs send 17 to 50 packets each second.
            int packets = controllers.Rc.HasSignal ? controllers.Rc.PacketsPerSecond : 0, bars = packets == 0 ? 0 : packets < 6 ? 1 : packets < 10 ? 2 : packets < 14 ? 3 : 4;
            for (int i = 0; i < rcBars.Length; i++) rcBars[i].color = i < bars ? bars > 1 ? good : danger : barOff;
            bool armed = session.Controls.Channels.arm > 0.5f;
            rcState.text = !controllers.Rc.HasSignal ? "NO SIGNAL" : armed ? "ARMED" : "DISARMED";
            rcState.color = !controllers.Rc.HasSignal ? danger : armed ? good : Color.white;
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
            Switch(stopPanel, reason.Length > 0 && !session.Paused);
            if (reason.Length > 0) {
                stopTitle.text = reason;
                stopText.text = session.StopHelp;
                Switch(stopButton, !session.Controls.AwaitingSafeResume);       // the flight goes on by itself
            }
            string help = reason.Length > 0 || session.Paused ? "" : session.Hint;
            Switch(hintPanel, help.Length > 0);
            hint.text = help;
            if (notice.text.Length > 0 && (Time.unscaledTime > noticeEnds || reason.Length > 0)) notice.text = "";
        }
    }
}
