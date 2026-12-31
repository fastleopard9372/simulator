using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.Aircraft;
using UAVSimulator.AnimationSystem;
using UAVSimulator.Core;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.FlightPhysics;
using UAVSimulator.InputSystem;
using UAVSimulator.Training;
using UAVSimulator.WorldSystem;

namespace UAVSimulator.UI
{
    [Serializable]
    public sealed class AircraftChoice
    {
        public string title;
        [TextArea] public string description;
        [Tooltip("Name of the prefab in Assets/Resources/Aircraft, without .prefab")]
        public string prefabName;
    }

    [Serializable]
    public sealed class LocationChoice
    {
        public string title;
        [Tooltip("Name of the scene. It must also be in File > Build Settings.")]
        public string sceneName;
        [Tooltip("Turns on the runway exercises.")]
        public bool hasRunway;
        [Tooltip("Orange frame shown while this location is selected.")]
        public GameObject selectedFrame;
        [Tooltip("Where the aircraft stands in the menu picture. North is the blue arrow.")]
        public Transform place;
    }

    // Main menu. The screen is laid out in SimulatorHub.unity and its buttons call the public functions here.
    public sealed class SimulatorHub : MonoBehaviour
    {
        [Header("What can be chosen")]
        public AircraftChoice[] aircraft = new AircraftChoice[0];
        public LocationChoice[] locations = new LocationChoice[0];

        [Header("Aircraft on display")]
        [Tooltip("Moves to the place of the chosen location. It carries the aircraft and the camera.")]
        public Transform stage;
        public WorldStreamer world;
        public Transform stand;
        public float turnSpeed = 9f;
        [Range(0f, 1f)] public float propellerSpeed = 0.06f;
        public EnvironmentWeather weather;

        [Header("Aircraft texts")]
        public Text aircraftNumber;
        public Text aircraftTitle, aircraftDescription, weight, flightTime, takeoffValue, takeoffLabel;

        [Header("Training")]
        public Text exerciseTitle;
        public Text exerciseTask;

        [Header("Launch pad position")]
        public InputField latitude;
        public InputField longitude;
        public Text coordinateMessage;
        public Color messageNormal = new Color(0.64f, 0.72f, 0.80f), messageError = new Color(1f, 0.42f, 0.36f);

        [Header("Weather")]
        public Text weatherValue;
        public Text timeValue, windValue;

        [Header("Controller from the settings file")]
        public Text controllerName;
        public Text controllerState;
        public Image controllerLight;
        [Tooltip("Shown only with the remote control.")]
        public GameObject setupButton;
        public Color lightOn = new Color(0.25f, 0.85f, 0.45f), lightOff = new Color(1f, 0.48f, 0.10f);

        [Header("Windows")]
        public SettingsPanel settings;
        public GameObject settingsWindow;
        public GameObject loadingScreen;
        public Text loadingTitle;
        public Image loadingBar;

        private readonly List<Exercise> exercises = new List<Exercise>();
        private GameObject[] models;
        private int aircraftIndex, locationIndex, exerciseIndex;
        private float nextState;
        private const string CoordinateHelp = "South and west are negative.";

        private void Start()
        {
            Time.timeScale = 1f;
            SimulatorSettings.ApplyGraphics();
            if (weather != null) weather.graphicsPreset = (MobileGraphicsPreset)SimulatorSettings.Graphics;
            ReadSettingsFile(true);
            settings.Changed += ApplyGraphics;
            settingsWindow.SetActive(false);
            loadingScreen.SetActive(false);
            latitude.text = SimulatorSettings.Latitude;
            longitude.text = SimulatorSettings.Longitude;
            coordinateMessage.text = CoordinateHelp;
            SurroundingReflections.AddTo(stand.gameObject, weather);
            if (Camera.main != null) WeatherEffects.AddTo(Camera.main.gameObject, weather);
            models = new GameObject[aircraft.Length];
            aircraftIndex = Mathf.Clamp(SimulatorSettings.LastAircraft, 0, aircraft.Length - 1);
            locationIndex = Mathf.Clamp(SimulatorSettings.LastLocation, 0, locations.Length - 1);
            ShowAircraft();
            ShowLocation();
            ListExercises((Exercise)SimulatorSettings.LastExercise);
        }

        private void Update()
        {
            stand.Rotate(0f, turnSpeed * Time.deltaTime, 0f);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
            if (SimulatorConfig.LookForChanges()) ReadSettingsFile(false);
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.25f;
            ShowController();
        }

        // ---- settings file ----

        private void ReadSettingsFile(bool atOnce)
        {
            if (ControllerSwitch.Wanted == ControllerType.Rc) RcLink.Open(); else RcLink.Close();
            if (weather == null) return;
            if (StartConditions.ReadSettings() || atOnce) StartConditions.ApplyTo(weather, atOnce);
            ShowWeather();
            settings.Refresh();
            nextState = 0f;
        }

        // The remote control connects already here, so it is ready when the flight begins.
        private void ShowController()
        {
            ControllerType type = ControllerSwitch.Wanted;
            bool rc = type == ControllerType.Rc, ready = !rc || RcLink.Open().HasSignal;
            controllerName.text = rc ? "REMOTE CONTROL" : type == ControllerType.Touch ? "TOUCHSCREEN" : "KEYBOARD";
            controllerState.text = SimulatorConfig.Problem.Length > 0 ? SimulatorConfig.Problem : rc ? RcLink.Open().State : "Only for testing";
            controllerState.color = SimulatorConfig.Problem.Length > 0 ? messageError : messageNormal;
            controllerLight.color = ready ? lightOn : lightOff;
            setupButton.SetActive(rc);
        }

        // ---- weather ----

        public void ChangeWeather(int step) { weather.ChangeWeather(step); StartConditions.Remember(weather, false); ShowWeather(); }
        public void ChangeTime(int step) { weather.ChangePhase(step); StartConditions.Remember(weather, false); ShowWeather(); }
        public void ChangeWind(int step) { weather.SetWind(weather.WindMetres + step); StartConditions.Remember(weather, true); ShowWeather(); }

        private void ShowWeather()
        {
            weatherValue.text = weather.weather.ToString();
            timeValue.text = weather.phase.ToString();
            windValue.text = weather.WindMetres > 0f ? weather.WindMetres.ToString("F0") + " m/s" : "Off";
        }

        private void ApplyGraphics()
        {
            if (weather == null) return;
            weather.graphicsPreset = (MobileGraphicsPreset)SimulatorSettings.Graphics;
            weather.Apply();
        }

        // ---- buttons ----

        public void ChangeAircraft(int step)
        {
            aircraftIndex = (aircraftIndex + step + aircraft.Length) % aircraft.Length;
            ShowAircraft();
            ListExercises(exercises[exerciseIndex]);
        }

        public void SelectLocation(int index)
        {
            locationIndex = index;
            ShowLocation();
            ListExercises(exercises[exerciseIndex]);
        }

        public void ChangeExercise(int step)
        {
            exerciseIndex = (exerciseIndex + step + exercises.Count) % exercises.Count;
            ShowExercise();
        }

        public void OpenSettings() { settingsWindow.SetActive(true); }
        public void CloseSettings() { settingsWindow.SetActive(false); }
        public void OpenControllerSetup() { StartCoroutine(Load("ControllerLab", "CONTROLLER SETUP")); }

        // Called when typing in a coordinate field ends.
        public void CheckCoordinates()
        {
            double north, east;
            ReadCoordinates(out north, out east);
        }

        public void StartFlight()
        {
            double north, east;
            if (!ReadCoordinates(out north, out east)) return;
            LocationChoice location = locations[locationIndex];
            Exercise exercise = exercises[exerciseIndex];
            if (!Application.CanStreamedLevelBeLoaded(location.sceneName)) {
                coordinateMessage.text = "Add the scene " + location.sceneName + " in File > Build Settings.";
                coordinateMessage.color = messageError;
                return;
            }
            SimulatorSettings.SetCoordinates(north, east);
            SimulatorSettings.SetLastChoice(aircraftIndex, locationIndex, (int)exercise);
            GameObject holder = new GameObject("Flight session");
            DontDestroyOnLoad(holder);
            SimulatorSession session = holder.AddComponent<SimulatorSession>();
            session.aircraftPrefab = aircraft[aircraftIndex].prefabName;
            session.sceneName = location.sceneName;
            session.exercise = exercise;
            session.latitude = north;
            session.longitude = east;
            StartCoroutine(Load(location.sceneName, location.title.ToUpper()));
        }

        // ---- display ----

        private void ShowAircraft()
        {
            AircraftChoice choice = aircraft[aircraftIndex];
            aircraftNumber.text = (aircraftIndex + 1) + " / " + aircraft.Length;
            aircraftTitle.text = choice.title.ToUpper();
            aircraftDescription.text = choice.description;
            if (models[aircraftIndex] == null) models[aircraftIndex] = CreateModel(choice.prefabName);
            for (int i = 0; i < models.Length; i++) if (models[i] != null) models[i].SetActive(i == aircraftIndex);
            SimulationAircraft craft = SelectedAircraft();
            if (craft == null || craft.profile == null) return;
            FlightProfile profile = craft.profile;
            weight.text = profile.mass.ToString("0.0") + " kg";
            flightTime.text = Mathf.RoundToInt(profile.batterySeconds / 60f) + " min";
            takeoffLabel.text = craft.NeedsRunway ? "TAKEOFF SPEED" : "TAKEOFF";
            takeoffValue.text = craft.NeedsRunway ? profile.TakeoffSpeed.ToString("F0") + " m/s" : "Vertical";
        }

        private SimulationAircraft SelectedAircraft()
        {
            return models[aircraftIndex] == null ? null : models[aircraftIndex].GetComponent<SimulationAircraft>();
        }

        // The real flight prefab with its physics switched off, so the menu always shows what will fly.
        private GameObject CreateModel(string prefabName)
        {
            GameObject prefab = Resources.Load<GameObject>("Aircraft/" + prefabName);
            if (prefab == null) { Debug.LogError("Missing Assets/Resources/Aircraft/" + prefabName + ".prefab"); return null; }
            GameObject model = (GameObject)Instantiate(prefab, stand, false);
            BoxCollider shape = model.GetComponent<BoxCollider>();
            model.transform.localPosition = Vector3.down * (shape.center.y - shape.size.y * 0.5f);
            Rigidbody body = model.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None;
            model.GetComponent<SimulationAircraft>().enabled = false;
            foreach (AircraftVisualRig rig in model.GetComponentsInChildren<AircraftVisualRig>()) rig.idleMotor = propellerSpeed;
            SurroundingReflections.LeaveOut(model);
            return model;
        }

        private void ShowLocation()
        {
            for (int i = 0; i < locations.Length; i++)
                if (locations[i].selectedFrame != null) locations[i].selectedFrame.SetActive(i == locationIndex);
            Transform place = locations[locationIndex].place;
            if (place == null || stage == null) return;
            stage.position = place.position; stage.rotation = Quaternion.Euler(0f, place.eulerAngles.y, 0f);
            if (world == null) return;
            world.Prepare(stage.position);
            RaycastHit hit;
            if (Physics.Raycast(stage.position + Vector3.up * 3f, Vector3.down, out hit, 50f)) stage.position = hit.point;
        }

        // Offers only exercises that can be finished with the chosen aircraft and location.
        private void ListExercises(Exercise wanted)
        {
            bool plane = SelectedAircraft() != null && SelectedAircraft().NeedsRunway;
            exercises.Clear();
            foreach (Exercise exercise in TrainingDirector.MenuOrder)
                if (TrainingDirector.IsAvailable(exercise, plane, locations[locationIndex].hasRunway)) exercises.Add(exercise);
            exerciseIndex = Mathf.Max(0, exercises.IndexOf(wanted));
            ShowExercise();
        }

        private void ShowExercise()
        {
            exerciseTitle.text = TrainingDirector.Title(exercises[exerciseIndex]);
            exerciseTask.text = TrainingDirector.Task(exercises[exerciseIndex]);
        }

        private bool ReadCoordinates(out double north, out double east)
        {
            bool northGood = GeoReference.TryParse(latitude.text, 90.0, out north);
            bool eastGood = GeoReference.TryParse(longitude.text, 180.0, out east);
            coordinateMessage.text = !northGood ? "Latitude must be from -90 to 90." : !eastGood ? "Longitude must be from -180 to 180." : CoordinateHelp;
            coordinateMessage.color = northGood && eastGood ? messageNormal : messageError;
            return northGood && eastGood;
        }

        private IEnumerator Load(string scene, string title)
        {
            loadingScreen.SetActive(true);
            loadingTitle.text = title;
            loadingBar.fillAmount = 0f;
            yield return null;
            AsyncOperation operation = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            while (operation != null && !operation.isDone) {
                loadingBar.fillAmount = Mathf.Clamp01(operation.progress / 0.9f);
                yield return null;
            }
        }
    }
}
