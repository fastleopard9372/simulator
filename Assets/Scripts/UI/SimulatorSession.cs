using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UAVSimulator.Aircraft;
using UAVSimulator.AnimationSystem;
using UAVSimulator.AudioSystem;
using UAVSimulator.CameraSystem;
using UAVSimulator.Core;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.FlightPhysics;
using UAVSimulator.InputSystem;
using UAVSimulator.Training;
using UAVSimulator.WorldSystem;

namespace UAVSimulator.UI
{
    // Runs one flight. The menu creates it; when the scene has loaded it puts the aircraft on the
    // launch pad, connects input, camera, training and screen, and handles pause and restart.
    public sealed class SimulatorSession : MonoBehaviour
    {
        public const string MenuScene = "SimulatorHub";
        private const float EndOfArea = 900f, WarnBefore = 1200f;       // metres to the edge of the world
        // Used when the settings file says nothing else.
        private const CameraView UsualView = CameraView.Onboard;
        private const Exercise UsualExercise = Exercise.Takeoff;

        // Chosen in the menu.
        public string aircraftPrefab = "D01_CameraDrone";
        public string sceneName = "ModernCity";
        public double latitude, longitude;

        public SimulationAircraft Aircraft { get; private set; }
        public ControllerInputManager Controls { get; private set; }
        public ControllerSwitch Controllers { get; private set; }
        public PrototypeCameraRig CameraRig { get; private set; }
        public TrainingDirector Training { get; private set; }
        public EnvironmentWeather Weather { get; private set; }
        public WorldStreamer World { get; private set; }
        public GeoReference Geo { get; private set; }
        public bool Paused { get; private set; }
        public float FramesPerSecond { get; private set; }

        private SimulatorAudio sound;
        private AircraftEffects effects;
        private WeatherEffects weatherEffects;
        private FlightHud hud;
        private string startView, startTraining;
        private bool restartHeld;
        private float fpsStart, batteryWarning;
        private int fpsFrames;

        private void Awake() { SceneManager.sceneLoaded += OnSceneLoaded; }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Controllers != null) Controllers.Dispose();
            Time.timeScale = 1f;
        }

        // ---- start of the flight ----

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != sceneName) { Destroy(gameObject); return; }
            GameObject prefab = Resources.Load<GameObject>("Aircraft/" + aircraftPrefab);
            GameObject screen = Resources.Load<GameObject>("UI/FlightHud");
            if (prefab == null || screen == null) {
                Debug.LogError("Missing " + (prefab == null ? "Assets/Resources/Aircraft/" + aircraftPrefab : "Assets/Resources/UI/FlightHud") + ".prefab");
                ReturnToHub(); return;
            }
            SimulatorSettings.ApplyGraphics();
            HidePreviewTools();
            Weather = FindObjectOfType<EnvironmentWeather>();
            if (Weather != null) {
                Weather.graphicsPreset = (MobileGraphicsPreset)SimulatorSettings.Graphics;
                StartConditions.ReadSettings();
                StartConditions.ApplyTo(Weather, true);
            }

            hud = ((GameObject)Instantiate(screen)).GetComponent<FlightHud>();
            Controls = gameObject.AddComponent<ControllerInputManager>();
            Controllers = new ControllerSwitch(Controls, hud.leftStick, hud.rightStick);
            Controllers.Select(ControllerSwitch.Wanted);

            PlaceAircraft(prefab);
            SetUpCamera();
            Geo = new GeoReference(latitude, longitude, Aircraft.StartPosition);
            Training = gameObject.AddComponent<TrainingDirector>();
            Training.aircraft = Aircraft;
            BeginTraining();
            sound = gameObject.AddComponent<SimulatorAudio>();
            sound.Begin(Aircraft, Weather);
            SurroundingReflections.AddTo(Aircraft.gameObject, Weather);
            AircraftShadow.AddTo(Aircraft);
            weatherEffects = WeatherEffects.AddTo(CameraRig.gameObject, Weather);
            GameObject particles = Resources.Load<GameObject>("Effects/FlightEffects");
            if (particles == null) Debug.LogWarning("Missing Assets/Resources/Effects/FlightEffects.prefab");
            else {
                effects = ((GameObject)Instantiate(particles)).GetComponent<AircraftEffects>();
                effects.Begin(Aircraft, CameraRig, Weather);
            }
            hud.Bind(this);
            hud.pauseMenu.settings.Changed += ApplySettings;
            fpsStart = Time.realtimeSinceStartup;
            batteryWarning = 0.25f;
            RunTime();
        }

        // The scenes have their own small panel and camera for looking around in the editor.
        private static void HidePreviewTools()
        {
            EnvironmentSceneSelector selector = FindObjectOfType<EnvironmentSceneSelector>();
            if (selector != null) selector.gameObject.SetActive(false);
            foreach (Canvas canvas in FindObjectsOfType<Canvas>()) canvas.gameObject.SetActive(false);
            EventSystem events = FindObjectOfType<EventSystem>();
            if (events == null) {
                GameObject holder = new GameObject("EventSystem");
                events = holder.AddComponent<EventSystem>();
                holder.AddComponent<StandaloneInputModule>();
            }
            // Arrow keys and Space fly the aircraft, so they must not also press buttons.
            events.sendNavigationEvents = false;
        }

        private void PlaceAircraft(GameObject prefab)
        {
            Vector3 position = new Vector3(0f, 1f, 0f);
            Quaternion rotation = Quaternion.identity;
            World = FindObjectOfType<WorldStreamer>();
            SimulationAircraft kind = prefab.GetComponent<SimulationAircraft>();
            LaunchPad pad = LaunchPad.Find(kind != null && kind.NeedsRunway);
            if (World != null) World.Prepare(pad == null ? position : pad.transform.position);
            if (pad == null) Debug.LogWarning("This scene has no launch pad. Add the LaunchPad component to an object to choose the start point.");
            else { position = pad.StartPosition(prefab.GetComponent<BoxCollider>()); rotation = pad.StartRotation; }
            GameObject craft = (GameObject)Instantiate(prefab, position, rotation);
            craft.name = prefab.name;
            Aircraft = craft.GetComponent<SimulationAircraft>();
            Aircraft.inputManager = Controls;
            foreach (AircraftVisualRig rig in craft.GetComponentsInChildren<AircraftVisualRig>(true)) rig.inputManager = Controls;
        }

        private void SetUpCamera()
        {
            Camera view = Camera.main;
            if (view == null) {
                GameObject holder = new GameObject("Main Camera");
                holder.tag = "MainCamera";
                view = holder.AddComponent<Camera>();
                holder.AddComponent<AudioListener>();
            }
            EnvironmentPreviewCamera preview = view.GetComponent<EnvironmentPreviewCamera>();
            if (preview != null) preview.enabled = false;
            CameraRig = view.gameObject.AddComponent<PrototypeCameraRig>();
            CameraRig.target = Aircraft.transform;
            CameraRig.inputManager = Controls;
            CameraRig.pilotView = Aircraft.transform.Find("FPV view");
            CameraRig.bellyView = Aircraft.transform.Find("Belly view");
            CameraRig.groundPosition = Aircraft.transform.TransformPoint(new Vector3(9f, 1.6f, -9f));
            CameraRig.groundDistance = 0f;
            ApplyCameraSettings();
            CameraRig.Allow(SimulatorConfig.Listed("CAMERA_VIEWS", PrototypeCameraRig.ViewNames));
            ShowStartView();
            if (World != null) { World.viewer = view.transform; World.aircraft = Aircraft.transform; }
        }

        // CAMERA in the settings file. When CAMERA_VIEWS leaves this view out, the next one in the list is used.
        private void ShowStartView()
        {
            startView = SimulatorConfig.Text("CAMERA");
            CameraView wanted = SimulatorConfig.Choice("CAMERA", UsualView);
            CameraRig.Show(CameraRig.Has(wanted) ? wanted : CameraRig.After(wanted));
        }

        // TRAINING in the settings file.
        private void BeginTraining()
        {
            startTraining = SimulatorConfig.Text("TRAINING");
            Training.Begin(SimulatorConfig.Choice("TRAINING", UsualExercise));
        }

        // The menu calls this, so a wrong word in the settings file is reported before the flight.
        public static void CheckSettings()
        {
            SimulatorConfig.Choice("CAMERA", UsualView);
            SimulatorConfig.Listed("CAMERA_VIEWS", PrototypeCameraRig.ViewNames);
            SimulatorConfig.Choice("TRAINING", UsualExercise);
        }

        // ---- during the flight ----

        private void Update()
        {
            if (Aircraft == null || hud == null) return;
            if (SimulatorConfig.LookForChanges()) TakeOverSettingsFile();
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) TogglePause();      // also the Back button on Android
            bool restart = Controls.Channels.auxiliary > 0.5f;
            if (restart && !restartHeld && !Paused) Restart();
            restartHeld = restart;
            RunTime();
            CameraRig.groundDistance = Aircraft.GroundDistance;
            weatherEffects.lens = CameraRig.IsCarried;
            WarnAboutBattery();
            fpsFrames++;
            float elapsed = Time.realtimeSinceStartup - fpsStart;
            if (elapsed < 1f) return;
            FramesPerSecond = fpsFrames / elapsed;
            fpsFrames = 0; fpsStart = Time.realtimeSinceStartup;
        }

        // The simulation stands still during a pause and while there is no signal from the remote control.
        private void RunTime() { Time.timeScale = Paused || Controls.AwaitingSafeResume ? 0f : 1f; }

        // Somebody has saved the settings file during the flight.
        private void TakeOverSettingsFile()
        {
            if (ControllerSwitch.Wanted != Controllers.Selected) Controllers.Select(ControllerSwitch.Wanted);
            if (Weather != null && StartConditions.ReadSettings()) StartConditions.ApplyTo(Weather, false);
            Controllers.SetTouchLayout(SimulatorSettings.StickLayout);
            ApplyCameraSettings();
            CameraRig.Allow(SimulatorConfig.Listed("CAMERA_VIEWS", PrototypeCameraRig.ViewNames));
            if (startView != SimulatorConfig.Text("CAMERA") || !CameraRig.Has(CameraRig.View)) ShowStartView();
            if (World != null) World.Refresh();
            if (startTraining != SimulatorConfig.Text("TRAINING")) BeginTraining();
            hud.ShowInterface();
        }

        private void WarnAboutBattery()
        {
            if (Aircraft.Battery01 > batteryWarning || Aircraft.Crashed) return;
            batteryWarning = batteryWarning > 0.2f ? 0.1f : -1f;
            hud.ShowNotice(batteryWarning > 0f ? "LOW BATTERY" : "BATTERY ALMOST EMPTY - LAND NOW");
            sound.PlayWarning();
        }

        public void TogglePause()
        {
            Paused = !Paused;
            hud.pauseMenu.gameObject.SetActive(Paused);
            RunTime();
            sound.PlayUi();
        }

        public void Resume()
        {
            if (Paused) TogglePause();
            if (Controls.AwaitingSafeResume && !Controls.TryResume()) sound.PlayWarning();
        }

        // Puts the aircraft back on the launch pad with a full battery and the motors off.
        public void Restart()
        {
            if (World != null) World.Prepare(Aircraft.StartPosition);
            Aircraft.ResetAircraft();
            Controls.Restart();
            BeginTraining();
            CameraRig.groundDistance = 0f;
            CameraRig.Restart();
            batteryWarning = 0.25f;
            if (effects != null) effects.Clear();
            if (Paused) TogglePause(); else sound.PlayUi();
        }

        public void ReturnToHub()
        {
            if (Training != null) Training.Save();
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(MenuScene, LoadSceneMode.Single);
        }

        public void NextCamera() { CameraRig.NextMode(); }

        public void PlayClick() { sound.PlayUi(); }

        // Why the flight cannot go on, or empty text while everything is fine.
        public string StopReason {
            get {
                if (Controls.AwaitingSafeResume) return Controls.SignalLost ? "NO RC SIGNAL" : "CHECK THE SWITCHES";
                if (Aircraft.Crashed) return "FLIGHT FAILED";
                if (Aircraft.TippedOver) return "TIPPED OVER";
                if (ToEdge < 0f) return "LEFT THE AREA";
                return Aircraft.Battery01 <= 0f ? "BATTERY EMPTY" : "";
            }
        }

        public string StopHelp {
            get {
                if (Controls.SignalLost) return Controllers.Rc == null ? "" : Controllers.Rc.State;
                if (Controls.AwaitingSafeResume) return Controls.ArmIsOn ? Controls.ThrottleIsHigh ? "Switch ARM off and lower the throttle." : "Switch ARM off." :
                    Controls.ThrottleIsHigh ? "Lower the throttle." : "Ready";
                string again = Controllers.Selected == ControllerType.Rc ? "Press RESTART on the remote control." : "Restart to continue from the launch pad.";
                if (Aircraft.InWater) return "Fell into the water. " + again;
                return Aircraft.Crashed ? "Crashed with more than " + Aircraft.profile.crashSpeed.ToString("F0") + " m/s. " + again : again;
            }
        }

        // Metres to the edge of the area for flying. Negative = outside.
        private float ToEdge {
            get {
                Vector3 place = Aircraft.transform.position;
                return World == null ? place.y - Aircraft.StartPosition.y + 5f : place.y < -30f ? -1f : World.EdgeDistance(place) - EndOfArea;
            }
        }

        // One sentence at the lower edge of the screen, or empty text.
        public string Hint {
            get {
                if (World != null && ToEdge < WarnBefore) return "The area ends in " + (Mathf.Ceil(ToEdge / 50f) * 50f).ToString("F0") + " m. Turn back.";
                if (Training.HasFlown || !SimulatorConfig.On("SHOW_HINTS")) return "";
                if (Aircraft.NeedsRunway) return Controllers.ThrottleHelp + " for full power. It lifts off at about " +
                    Aircraft.profile.TakeoffSpeed.ToString("F0") + " m/s.";
                return Controllers.ThrottleHelp + " to take off." + (Aircraft.HoldsHeight ? " Let go to hover." : "");
            }
        }

        // ---- pause menu ----

        public void ChangeWeather(int step) { Weather.ChangeWeather(step); StartConditions.Remember(Weather, false); }
        public void ChangeTimeOfDay(int step) { Weather.ChangePhase(step); StartConditions.Remember(Weather, true); }
        public void ChangeWind(int step) { Weather.SetWind(Weather.WindMetres + step); StartConditions.Remember(Weather, true); }

        public void ChooseDevice(int step)
        {
            RcLink rc = Controllers.Rc;
            if (rc == null) return;
            rc.ReadDevices();
            if (rc.DeviceCount > 0) rc.Choose((Mathf.Max(0, rc.Device) + step + rc.DeviceCount) % rc.DeviceCount);
        }

        private void ApplySettings()
        {
            ApplyCameraSettings();
            Controllers.SetTouchLayout(SimulatorSettings.StickLayout);
            if (Weather != null && (int)Weather.graphicsPreset != SimulatorSettings.Graphics) {
                Weather.graphicsPreset = (MobileGraphicsPreset)SimulatorSettings.Graphics;
                Weather.Apply();
            }
            sound.PlayUi();
        }

        private void ApplyCameraSettings()
        {
            CameraRig.fieldOfView = SimulatorSettings.FieldOfView;
            CameraRig.followDistance = SimulatorSettings.FollowDistance;
            CameraRig.shake = SimulatorSettings.Shake ? 1f : 0f;
            CameraRig.SetPicture(SimulatorConfig.On("CAMERA_EFFECTS"), SimulatorSettings.Graphics > 0);
        }
    }
}
