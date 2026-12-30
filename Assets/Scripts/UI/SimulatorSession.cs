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

namespace UAVSimulator.UI
{
    // Runs one flight. The menu creates it; when the scene has loaded it puts the aircraft on the
    // launch pad, connects input, camera, training and screen, and handles pause and restart.
    public sealed class SimulatorSession : MonoBehaviour
    {
        public const string MenuScene = "SimulatorHub";

        // Chosen in the menu.
        public string aircraftPrefab = "D01_CameraDrone";
        public string sceneName = "ModernCity";
        public Exercise exercise = Exercise.FreeFlight;
        public double latitude, longitude;

        public SimulationAircraft Aircraft { get; private set; }
        public ControllerInputManager Controls { get; private set; }
        public ControllerSwitch Controllers { get; private set; }
        public PrototypeCameraRig CameraRig { get; private set; }
        public TrainingDirector Training { get; private set; }
        public EnvironmentWeather Weather { get; private set; }
        public GeoReference Geo { get; private set; }
        public bool Paused { get; private set; }
        public float FramesPerSecond { get; private set; }

        private SimulatorAudio sound;
        private AircraftEffects effects;
        private FlightHud hud;
        private Texture2D mapPicture;
        private bool restartHeld;
        private float fpsStart;
        private int fpsFrames;

        private void Awake() { SceneManager.sceneLoaded += OnSceneLoaded; }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Controllers != null) Controllers.Dispose();
            if (mapPicture != null) Destroy(mapPicture);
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
            if (Weather != null) ApplySceneGraphics();
            Rect mapArea;
            mapPicture = MapCapture.Take(SimulatorSettings.Graphics == 0 ? 512 : 1024, out mapArea);

            hud = ((GameObject)Instantiate(screen)).GetComponent<FlightHud>();
            Controls = gameObject.AddComponent<ControllerInputManager>();
            Controls.SetKeyboardLayout(SimulatorSettings.WasdIsLeftStick);
            Controllers = new ControllerSwitch(Controls, hud.leftStick, hud.rightStick);
            if (SimulatorSettings.Controller != ControllerType.Bluetooth) Controllers.Select(SimulatorSettings.Controller);
            else if (Application.isMobilePlatform) Controllers.Select(ControllerType.Touch);     // until the controller is connected

            PlaceAircraft(prefab);
            SetUpCamera();
            Geo = new GeoReference(latitude, longitude, Aircraft.StartPosition);
            Training = gameObject.AddComponent<TrainingDirector>();
            Training.aircraft = Aircraft;
            Training.cameraRig = CameraRig;
            Training.Begin(exercise);
            sound = gameObject.AddComponent<SimulatorAudio>();
            sound.Begin(Aircraft);
            SurroundingReflections.AddTo(Aircraft.gameObject, Weather);
            GameObject particles = Resources.Load<GameObject>("Effects/FlightEffects");
            if (particles == null) Debug.LogWarning("Missing Assets/Resources/Effects/FlightEffects.prefab");
            else {
                effects = ((GameObject)Instantiate(particles)).GetComponent<AircraftEffects>();
                effects.Begin(Aircraft, CameraRig);
            }
            hud.Bind(this, mapPicture, mapArea);
            hud.pauseMenu.settings.Changed += ApplySettings;
            fpsStart = Time.realtimeSinceStartup;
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
            LaunchPad pad = FindObjectOfType<LaunchPad>();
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
            ApplyCameraSettings();
            view.fieldOfView = CameraRig.fieldOfView;
            CameraRig.Snap();
        }

        // ---- during the flight ----

        private void Update()
        {
            if (Aircraft == null || hud == null) return;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) TogglePause();      // also the Back button on Android
            bool restart = Controls.Channels.auxiliary > 0.5f;
            if (restart && !restartHeld && !Paused) Restart();
            restartHeld = restart;
            fpsFrames++;
            float elapsed = Time.realtimeSinceStartup - fpsStart;
            if (elapsed < 1f) return;
            FramesPerSecond = fpsFrames / elapsed;
            fpsFrames = 0; fpsStart = Time.realtimeSinceStartup;
        }

        public void TogglePause()
        {
            Paused = !Paused;
            hud.pauseMenu.gameObject.SetActive(Paused);
            // While the controller signal is missing the simulation stays stopped.
            if (!Controls.AwaitingSafeResume) Time.timeScale = Paused ? 0f : 1f;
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
            Aircraft.ResetAircraft();
            Controls.Restart();
            Training.Begin(exercise);
            CameraRig.Snap();
            if (effects != null) effects.Clear();
            if (Paused) TogglePause(); else sound.PlayUi();
        }

        public void ReturnToHub()
        {
            if (Training != null) Training.Save();
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(MenuScene, LoadSceneMode.Single);
        }

        public void NextCamera()
        {
            CameraRig.NextMode();
            hud.ShowNotice(CameraRig.ModeName.ToUpper() + " CAMERA");
            sound.PlayUi();
        }

        public void PlayClick() { sound.PlayUi(); }

        // Why the flight cannot go on, or empty text while everything is fine.
        public string StopReason {
            get {
                if (Controls.AwaitingSafeResume) return Controls.BluetoothProvider != null && Controls.BluetoothProvider.HasSignal ? "CONTROLLER READY" : "NO CONTROLLER SIGNAL";
                if (Aircraft.Crashed) return "CRASHED";
                if (Aircraft.TippedOver) return "TIPPED OVER";
                if (Aircraft.OutsideScene) return "LEFT THE AREA";
                return Aircraft.Battery01 <= 0f ? "BATTERY EMPTY" : "";
            }
        }

        public string StopHelp {
            get {
                if (Controls.AwaitingSafeResume) return "Lower the throttle, switch ARM off and press Resume.";
                if (Aircraft.Crashed) return "The impact was faster than " + Aircraft.profile.crashSpeed.ToString("F0") + " m/s.";
                return "Restart to continue from the launch pad.";
            }
        }

        public string TakeoffHelp {
            get {
                if (Training.HasFlown) return "";
                if (Aircraft.NeedsRunway) return Controllers.ThrottleHelp + " for full power. It lifts off at about " +
                    Aircraft.profile.TakeoffSpeed.ToString("F0") + " m/s.";
                return Controllers.ThrottleHelp + " to take off." + (Aircraft.HoldsHeight ? " Let go to hover." : "");
            }
        }

        // ---- pause menu ----

        public void ChangeController(int step)
        {
            Controllers.Step(step);
            SimulatorSettings.SetController(Controllers.Selected);
            if (Paused) Time.timeScale = 0f;
        }

        public void Connect()
        {
            if (Controllers.Connect()) sound.PlayConnection(); else sound.PlayWarning();
            if (Paused) Time.timeScale = 0f;
        }

        private void ApplySettings()
        {
            ApplyCameraSettings();
            Controls.SetKeyboardLayout(SimulatorSettings.WasdIsLeftStick);
            Controllers.SetTouchLayout(SimulatorSettings.StickLayout);
            if (Weather != null && (int)Weather.graphicsPreset != SimulatorSettings.Graphics) ApplySceneGraphics();
            sound.PlayUi();
        }

        private void ApplyCameraSettings()
        {
            CameraRig.fieldOfView = SimulatorSettings.FieldOfView;
            CameraRig.followDistance = SimulatorSettings.FollowDistance;
            CameraRig.shake = SimulatorSettings.Shake ? 1f : 0f;
        }

        private void ApplySceneGraphics()
        {
            Weather.graphicsPreset = (MobileGraphicsPreset)SimulatorSettings.Graphics;
            Weather.Apply();
        }
    }
}
