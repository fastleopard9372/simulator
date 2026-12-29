using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.AudioSystem;
using UAVSimulator.AnimationSystem;
using UAVSimulator.Bluetooth;
using UAVSimulator.CameraSystem;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.FlightPhysics;
using UAVSimulator.InputSystem;
using UAVSimulator.Training;

namespace UAVSimulator.UI
{
    public sealed class SimulatorSession : MonoBehaviour
    {
        public int aircraftIndex;
        public Exercise exercise;
        private static readonly string[] Prefabs = { "D01_CameraDrone", "D02_FpvRacer", "D03_InspectionDrone", "D04_TrainingDrone", "A01_SurveyAircraft", "A02_ResearchAircraft", "A03_FlyingWing", "A04_VtolAircraft" };
        private SimulationAircraft aircraft;
        private ControllerInputManager input;
        private PrototypeCameraRig cameraRig;
        private TrainingDirector training;
        private SimulatorAudio audioSystem;
        private BluetoothSppClient bluetooth;
        private Text hud, warning, channelText, devices;
        private RectTransform horizonLine;
        private GameObject pausePanel;
        private float nextHud, nextFps, fps;
        private int frames, selectedDevice;
        private string[] deviceAddresses = new string[0];
        private string[] deviceNames = new string[0];
        private bool paused;
        private TouchInputProvider touchProvider;
        private GameObject touchControls;
        private LicensedVisualIntegration licensedVisuals;

        private void Awake() { SceneManager.sceneLoaded += OnSceneLoaded; }
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (bluetooth != null) bluetooth.Dispose();
            Time.timeScale = 1f;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "SimulatorHub") { Destroy(gameObject); return; }
            if (scene.name != "ModernCity" && scene.name != "CivilianAirport" &&
                scene.name != "Countryside" && scene.name != "TrainingCenter") return;
            SimulatorSettings.ApplyGraphics();
            EnvironmentSceneSelector selector = FindObjectOfType<EnvironmentSceneSelector>();
            if (selector != null) selector.gameObject.SetActive(false);
            Canvas[] oldCanvases = FindObjectsOfType<Canvas>();
            for (int i = 0; i < oldCanvases.Length; i++) oldCanvases[i].gameObject.SetActive(false);
            GameObject prefab = Resources.Load<GameObject>("Aircraft/" + Prefabs[aircraftIndex]);
            if (prefab == null) { Debug.LogError("Generate aircraft prefabs and Resources copies before launching: " + Prefabs[aircraftIndex]); ReturnToHub(); return; }
            Vector3 spawn = scene.name == "Countryside" ? new Vector3(-55f, 8f, -120f) :
                scene.name == "CivilianAirport" ? new Vector3(0f, 3f, -120f) :
                scene.name == "TrainingCenter" ? new Vector3(-50f, 3f, -45f) : new Vector3(0f, 12f, -100f);
            GameObject craft = (GameObject)Instantiate(prefab, spawn, Quaternion.identity);
            aircraft = craft.GetComponent<SimulationAircraft>();
            licensedVisuals = gameObject.AddComponent<LicensedVisualIntegration>();
            licensedVisuals.Build(scene.name, craft, aircraftIndex);
            input = gameObject.AddComponent<ControllerInputManager>();
            aircraft.inputManager = input;
            AircraftVisualRig[] visualRigs = craft.GetComponentsInChildren<AircraftVisualRig>(true);
            for (int i = 0; i < visualRigs.Length; i++) visualRigs[i].inputManager = input;
            Camera sceneCamera = Camera.main;
            if (sceneCamera == null) { GameObject obj = new GameObject("Simulator Camera"); sceneCamera = obj.AddComponent<Camera>(); obj.tag = "MainCamera"; }
            EnvironmentPreviewCamera preview = sceneCamera.GetComponent<EnvironmentPreviewCamera>();
            if (preview != null) preview.enabled = false;
            cameraRig = sceneCamera.gameObject.AddComponent<PrototypeCameraRig>();
            cameraRig.target = craft.transform;
            cameraRig.inputManager = input;
            cameraRig.fieldOfView = SimulatorSettings.FieldOfView;
            cameraRig.followDistance = SimulatorSettings.FollowDistance;
            cameraRig.shake = SimulatorSettings.Shake ? 0.04f : 0f;
            training = gameObject.AddComponent<TrainingDirector>();
            training.aircraft = aircraft;
            training.cameraRig = cameraRig;
            training.Begin(exercise);
            audioSystem = gameObject.AddComponent<SimulatorAudio>();
            audioSystem.aircraft = aircraft;
            bluetooth = new BluetoothSppClient();
            EnvironmentWeather weather = FindObjectOfType<EnvironmentWeather>();
            if (weather != null) { weather.graphicsPreset = (MobileGraphicsPreset)SimulatorSettings.Graphics; weather.Apply(); }
            BuildHud();
        }

        private void BuildHud()
        {
            Canvas canvas = SimulatorUiFactory.Canvas("Simulator HUD");
            hud = SimulatorUiFactory.Label(canvas.transform, "Flight data", new Vector2(-385f, 275f), new Vector2(510f, 155f), 18);
            hud.alignment = TextAnchor.UpperLeft;
            warning = SimulatorUiFactory.Label(canvas.transform, "", new Vector2(0f, 240f), new Vector2(640f, 80f), 22);
            channelText = SimulatorUiFactory.Label(canvas.transform, "RC", new Vector2(465f, 215f), new Vector2(300f, 180f), 15);
            channelText.alignment = TextAnchor.UpperLeft;
            GameObject horizon = new GameObject("Artificial horizon line");
            horizon.transform.SetParent(canvas.transform, false);
            horizonLine = horizon.AddComponent<RectTransform>();
            horizonLine.sizeDelta = new Vector2(150f, 4f);
            horizonLine.anchoredPosition = new Vector2(0f, 0f);
            Image horizonImage = horizon.AddComponent<Image>();
            horizonImage.color = new Color(0.7f, 0.9f, 1f, 0.8f);
            SimulatorUiFactory.Label(canvas.transform, "+", Vector2.zero, new Vector2(40f, 40f), 24);
            SimulatorUiFactory.Button(canvas.transform, "Pause", new Vector2(555f, 326f), new Vector2(120f, 46f), TogglePause);
            SimulatorUiFactory.Button(canvas.transform, "Camera", new Vector2(555f, -318f), new Vector2(120f, 46f), NextCamera);
            SimulatorUiFactory.Button(canvas.transform, "Zoom -", new Vector2(420f, -318f), new Vector2(120f, 46f), ZoomOut);
            SimulatorUiFactory.Button(canvas.transform, "Zoom +", new Vector2(285f, -318f), new Vector2(120f, 46f), ZoomIn);
            touchControls = new GameObject("Touch sticks");
            touchControls.transform.SetParent(canvas.transform, false);
            VirtualStick leftStick = CreateStick(touchControls.transform, new Vector2(-480f, -235f));
            VirtualStick rightStick = CreateStick(touchControls.transform, new Vector2(470f, -210f));
            CalibrationProfile touchCalibration = new CalibrationProfile(); touchCalibration.Load();
            touchProvider = new TouchInputProvider(leftStick, rightStick, touchCalibration);
            SimulatorUiFactory.Button(touchControls.transform, "Arm", new Vector2(-310f, -318f), new Vector2(110f, 44f), ToggleTouchArm);
            touchControls.SetActive(false);
            pausePanel = new GameObject("Pause controls");
            pausePanel.transform.SetParent(canvas.transform, false);
            SimulatorUiFactory.Label(pausePanel.transform, "PAUSED / CRASHED", new Vector2(0f, 165f), new Vector2(600f, 55f), 28);
            SimulatorUiFactory.Button(pausePanel.transform, "Resume", new Vector2(-245f, 105f), new Vector2(155f, 44f), Resume);
            SimulatorUiFactory.Button(pausePanel.transform, "Restart", new Vector2(-80f, 105f), new Vector2(155f, 44f), Restart);
            SimulatorUiFactory.Button(pausePanel.transform, "Hub", new Vector2(85f, 105f), new Vector2(155f, 44f), ReturnToHub);
            SimulatorUiFactory.Button(pausePanel.transform, "Keyboard", new Vector2(250f, 105f), new Vector2(155f, 44f), UseKeyboard);
            SimulatorUiFactory.Button(pausePanel.transform, "Touch", new Vector2(415f, 105f), new Vector2(145f, 44f), UseTouch);
            SimulatorUiFactory.Button(pausePanel.transform, "Find RC", new Vector2(-245f, 45f), new Vector2(155f, 44f), FindDevices);
            SimulatorUiFactory.Button(pausePanel.transform, "Next RC", new Vector2(-80f, 45f), new Vector2(155f, 44f), NextDevice);
            SimulatorUiFactory.Button(pausePanel.transform, "Connect", new Vector2(85f, 45f), new Vector2(155f, 44f), Connect);
            SimulatorUiFactory.Button(pausePanel.transform, "Safe resume", new Vector2(250f, 45f), new Vector2(155f, 44f), SafeResume);
            devices = SimulatorUiFactory.Label(pausePanel.transform, "No RC selected", new Vector2(0f, -5f), new Vector2(640f, 40f), 17);
            SimulatorUiFactory.Button(pausePanel.transform, "Graphics", new Vector2(-245f, -65f), new Vector2(155f, 44f), NextGraphics);
            SimulatorUiFactory.Button(pausePanel.transform, "Volume -", new Vector2(-80f, -65f), new Vector2(155f, 44f), LessVolume);
            SimulatorUiFactory.Button(pausePanel.transform, "Volume +", new Vector2(85f, -65f), new Vector2(155f, 44f), MoreVolume);
            SimulatorUiFactory.Button(pausePanel.transform, "Shake", new Vector2(250f, -65f), new Vector2(155f, 44f), ToggleShake);
            SimulatorUiFactory.Button(pausePanel.transform, "Follow -", new Vector2(-160f, -125f), new Vector2(155f, 44f), LessFollow);
            SimulatorUiFactory.Button(pausePanel.transform, "Follow +", new Vector2(5f, -125f), new Vector2(155f, 44f), MoreFollow);
            SimulatorUiFactory.Button(pausePanel.transform, "Save result", new Vector2(170f, -125f), new Vector2(155f, 44f), SaveResult);
            SimulatorUiFactory.Button(pausePanel.transform, "Time of day", new Vector2(-160f, -185f), new Vector2(155f, 44f), NextWeather);
            SimulatorUiFactory.Button(pausePanel.transform, "Wind -", new Vector2(5f, -185f), new Vector2(155f, 44f), LessWind);
            SimulatorUiFactory.Button(pausePanel.transform, "Wind +", new Vector2(170f, -185f), new Vector2(155f, 44f), MoreWind);
            pausePanel.SetActive(false);
        }

        private VirtualStick CreateStick(Transform parent, Vector2 position)
        {
            GameObject obj = new GameObject("Virtual RC stick");
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(150f, 150f); rect.anchoredPosition = position;
            Image image = obj.AddComponent<Image>();
            image.color = new Color(0.1f, 0.3f, 0.45f, 0.45f);
            return obj.AddComponent<VirtualStick>();
        }

        private void Update()
        {
            if (aircraft == null || hud == null) return;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) TogglePause();
            frames++;
            if (Time.realtimeSinceStartup >= nextFps) { fps = frames / Mathf.Max(0.01f, Time.realtimeSinceStartup - (nextFps - 1f)); frames = 0; nextFps = Time.realtimeSinceStartup + 1f; }
            if (Time.realtimeSinceStartup < nextHud) return;
            nextHud = Time.realtimeSinceStartup + 0.15f;
            Rigidbody body = aircraft.GetComponent<Rigidbody>();
            Vector3 velocity = body.velocity;
            float heading = aircraft.transform.eulerAngles.y;
            float pitch = Mathf.DeltaAngle(0f, aircraft.transform.eulerAngles.x);
            float roll = Mathf.DeltaAngle(0f, aircraft.transform.eulerAngles.z);
            horizonLine.localRotation = Quaternion.Euler(0f, 0f, -roll);
            horizonLine.anchoredPosition = new Vector2(0f, Mathf.Clamp(pitch * 1.5f, -70f, 70f));
            hud.text = aircraft.profile.aircraftName + " | " + aircraft.Mode + " | " + cameraRig.ModeName +
                "\nALT " + aircraft.Altitude.ToString("F1") + " m  AIR " + aircraft.Airspeed.ToString("F1") +
                " m/s  GND " + new Vector2(velocity.x, velocity.z).magnitude.ToString("F1") + " m/s" +
                "\nHDG " + heading.ToString("F0") + " deg  BAT " + (aircraft.Battery01 * 100f).ToString("F0") +
                "%  THR " + (input.Channels.throttle * 100f).ToString("F0") + "%" +
                "\nTIME " + training.FlightSeconds.ToString("F0") + " s  FPS " + fps.ToString("F0") +
                "  RC " + input.ProviderName + "  PIX " + SimulatorSettings.GraphicsName +
                (input.ProviderName == "Bluetooth" ? (bluetooth.Connected ? " connected" : " disconnected") : "") +
                "  CP " + training.Checkpoints;
            channelText.text = "Horizon pitch " + pitch.ToString("F0") +
                "  roll " + roll.ToString("F0") +
                "\nCompass " + heading.ToString("F0") + " deg" +
                "\nRC R " + input.Channels.roll.ToString("F1") + " P " + input.Channels.pitch.ToString("F1") +
                "\nT " + input.Channels.throttle.ToString("F1") + " Y " + input.Channels.yaw.ToString("F1") +
                "\nArm " + input.Channels.arm.ToString("F1") + " Mode " + input.Channels.mode.ToString("F1") +
                "\nCam " + input.Channels.camera.ToString("F1") + " Aux " + input.Channels.auxiliary.ToString("F1");
            warning.text = aircraft.Crashed ? "CRASHED - PAUSE / RESTART" :
                input.AwaitingSafeResume ? "SIGNAL LOST - DISARM AND SAFE RESUME" : training.Guidance;
        }

        public void TogglePause()
        {
            paused = !paused;
            if (pausePanel != null) pausePanel.SetActive(paused);
            if (!input.AwaitingSafeResume) Time.timeScale = paused ? 0f : 1f;
            if (audioSystem != null) audioSystem.PlayUi();
        }
        public void Resume() { if (input.AwaitingSafeResume && !input.TryResume()) return; if (paused) TogglePause(); }
        public void Restart() { aircraft.ResetAircraft(); training.Begin(exercise); if (paused) TogglePause(); }
        public void NextCamera() { cameraRig.NextMode(); audioSystem.PlayUi(); }
        public void ZoomIn() { cameraRig.Zoom(-5f); SimulatorSettings.SetFieldOfView(cameraRig.fieldOfView); }
        public void ZoomOut() { cameraRig.Zoom(5f); SimulatorSettings.SetFieldOfView(cameraRig.fieldOfView); }
        public void NextGraphics() { SimulatorSettings.SetGraphics((SimulatorSettings.Graphics + 1) % 3); EnvironmentWeather weather = FindObjectOfType<EnvironmentWeather>(); if (weather != null) { weather.graphicsPreset = (MobileGraphicsPreset)SimulatorSettings.Graphics; weather.Apply(); } if (licensedVisuals != null) licensedVisuals.ApplyQuality(); }
        public void NextWeather() { EnvironmentWeather weather = FindObjectOfType<EnvironmentWeather>(); if (weather != null) weather.NextPhase(); }
        public void LessWind() { EnvironmentWeather weather = FindObjectOfType<EnvironmentWeather>(); if (weather != null) weather.DecreaseWind(); }
        public void MoreWind() { EnvironmentWeather weather = FindObjectOfType<EnvironmentWeather>(); if (weather != null) weather.IncreaseWind(); }
        public void LessVolume() { SimulatorSettings.SetVolume(SimulatorSettings.Volume - 0.1f); }
        public void MoreVolume() { SimulatorSettings.SetVolume(SimulatorSettings.Volume + 0.1f); }
        public void ToggleShake() { SimulatorSettings.SetShake(!SimulatorSettings.Shake); cameraRig.shake = SimulatorSettings.Shake ? 0.04f : 0f; }
        public void LessFollow() { SimulatorSettings.SetFollowDistance(SimulatorSettings.FollowDistance - 1f); cameraRig.followDistance = SimulatorSettings.FollowDistance; }
        public void MoreFollow() { SimulatorSettings.SetFollowDistance(SimulatorSettings.FollowDistance + 1f); cameraRig.followDistance = SimulatorSettings.FollowDistance; }
        public void SaveResult() { training.Save(); }
        public void UseKeyboard() { bluetooth.Disconnect(); input.UseKeyboard(); touchControls.SetActive(false); }
        public void UseTouch() { bluetooth.Disconnect(); input.SetProvider(touchProvider); touchControls.SetActive(true); }
        public void ToggleTouchArm() { touchProvider.armed = !touchProvider.armed; }
        public void FindDevices()
        {
            string listing = bluetooth.PairedDevices();
            string[] lines = listing.Length == 0 ? new string[0] : listing.Split('\n');
            deviceAddresses = new string[lines.Length]; deviceNames = new string[lines.Length];
            for (int i = 0; i < lines.Length; i++) { int split = lines[i].IndexOf('|'); if (split >= 0) { deviceAddresses[i] = lines[i].Substring(0, split); deviceNames[i] = lines[i].Substring(split + 1); } }
            selectedDevice = 0; ShowDevice();
        }
        public void NextDevice() { if (deviceAddresses.Length > 0) selectedDevice = (selectedDevice + 1) % deviceAddresses.Length; ShowDevice(); }
        private void ShowDevice() { devices.text = deviceAddresses.Length == 0 ? "No paired RC" : deviceNames[selectedDevice] + " " + deviceAddresses[selectedDevice]; }
        public void Connect()
        {
            if (deviceAddresses.Length == 0 || string.IsNullOrEmpty(deviceAddresses[selectedDevice])) return;
            CalibrationProfile calibration = new CalibrationProfile(); calibration.Load();
            bluetooth.Connect(deviceAddresses[selectedDevice]); input.UseBluetooth(bluetooth, calibration);
            touchControls.SetActive(false);
            audioSystem.PlayConnection();
        }
        public void SafeResume() { if (input.TryResume()) { audioSystem.PlayConnection(); if (paused) TogglePause(); } else audioSystem.PlayWarning(); }
        public void ReturnToHub()
        {
            if (training != null) training.Save();
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync("SimulatorHub", LoadSceneMode.Single);
        }
    }
}
