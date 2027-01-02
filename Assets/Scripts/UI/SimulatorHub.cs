using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.Aircraft;
using UAVSimulator.AnimationSystem;
using UAVSimulator.Core;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.FlightPhysics;
using UAVSimulator.InputSystem;
using UAVSimulator.WorldSystem;

namespace UAVSimulator.UI
{
    [Serializable]
    public sealed class AircraftChoice
    {
        public string title;
        [TextArea] public string description;
        [Tooltip("Name of the prefab in Assets/Resources/Aircraft, without .prefab. Its picture in the folder Pictures has the same name.")]
        public string prefabName;
    }

    [Serializable]
    public sealed class LocationChoice
    {
        public string title;
        [Tooltip("Name of the scene. It must also be in File > Build Settings.")]
        public string sceneName;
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
        public AircraftDisplay display;
        public WorldStreamer world;
        public EnvironmentWeather weather;

        [Header("Aircraft panel")]
        [Tooltip("Holds one card for each aircraft, in the order of the list. Missing cards are copied from the first one.")]
        public RectTransform aircraftCards;
        [Tooltip("With more aircraft than fit side by side, every card is this wide and the row can be dragged.")]
        public float narrowCard = 106f;
        public Text aircraftDescription, weight, flightTime, takeoffValue, takeoffLabel;

        [Header("Launch pad position")]
        public InputField latitude;
        public InputField longitude;
        public Text coordinateMessage;
        public Color messageNormal = new Color(0.64f, 0.72f, 0.80f), messageError = new Color(1f, 0.42f, 0.36f);

        [Header("Weather")]
        public Text weatherValue;
        public Text timeValue, windValue;

        [Header("Remote control")]
        [Tooltip("Small sign with the signal. Shown only with the remote control.")]
        public GameObject rcSign;
        public Image[] rcBars = new Image[4];
        [Tooltip("Red cross, shown while there is no signal.")]
        public GameObject rcMissing;
        [Tooltip("Button in the settings window. Shown only with the remote control.")]
        public GameObject setupButton;
        public Color barGood = new Color(0.25f, 0.85f, 0.45f), barWeak = new Color(1f, 0.30f, 0.26f), barOff = new Color(1f, 1f, 1f, 0.22f);

        [Header("Settings file")]
        [Tooltip("Shown only when something is wrong in simulator.env.")]
        public GameObject problemBox;
        public Text problemText;

        [Header("Windows")]
        public SettingsPanel settings;
        public GameObject settingsWindow;
        public GameObject loadingScreen;
        public Text loadingTitle;
        public Image loadingBar;

        private AircraftCard[] cards;
        private bool[] offered;                     // for each aircraft: AIRCRAFT in the settings file shows it
        private float rowWidth;                     // of the cards as they are in the scene
        private int sideBySide;                     // so many cards fit into the panel
        private int aircraftIndex, locationIndex;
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
            SurroundingReflections.AddTo(display.stand.gameObject, weather);
            if (Camera.main != null) WeatherEffects.AddTo(Camera.main.gameObject, weather);
            aircraftIndex = Mathf.Clamp(SimulatorSettings.LastAircraft, 0, aircraft.Length - 1);
            locationIndex = Mathf.Clamp(SimulatorSettings.LastLocation, 0, locations.Length - 1);
            FillCards();
            ShowAircraft();
            ShowLocation();
        }

        private void Update()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
            if (SimulatorConfig.LookForChanges()) ReadSettingsFile(false);
            if (Time.unscaledTime < nextState) return;
            nextState = Time.unscaledTime + 0.25f;
            ShowController();
        }

        // ---- settings file ----

        private void ReadSettingsFile(bool atOnce)
        {
            SimulatorSession.CheckSettings();
            ReadAircraft();
            if (cards != null) { ShowCards(); ShowAircraft(); }
            if (world != null) world.Refresh();
            if (ControllerSwitch.Wanted == ControllerType.Rc) RcLink.Open(); else RcLink.Close();
            if (weather == null) return;
            if (StartConditions.ReadSettings() || atOnce) StartConditions.ApplyTo(weather, atOnce);
            ShowWeather();
            settings.Refresh();
            nextState = 0f;
        }

        // The remote control connects already here, so it is ready when the flight begins. Keyboard and touchscreen need no sign.
        private void ShowController()
        {
            problemBox.SetActive(SimulatorConfig.Problem.Length > 0);
            problemText.text = SimulatorConfig.Problem;
            bool rc = ControllerSwitch.Wanted == ControllerType.Rc;
            rcSign.SetActive(rc);
            setupButton.SetActive(rc);
            if (!rc) return;
            int bars = RcLink.Open().Bars;
            rcMissing.SetActive(!RcLink.Open().HasSignal);
            for (int i = 0; i < rcBars.Length; i++) rcBars[i].color = i < bars ? bars > 1 ? barGood : barWeak : barOff;
        }

        // ---- weather ----

        public void ChangeWeather(int step) { weather.ChangeWeather(step); StartConditions.Remember(weather, false); ShowWeather(); }
        public void ChangeTime(int step) { weather.ChangePhase(step); StartConditions.Remember(weather, true); ShowWeather(); }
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

        public void SelectAircraft(int index)
        {
            aircraftIndex = index;
            ShowAircraft();
        }

        public void SelectLocation(int index)
        {
            locationIndex = index;
            ShowLocation();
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
            if (!Application.CanStreamedLevelBeLoaded(location.sceneName)) {
                coordinateMessage.text = "Add the scene " + location.sceneName + " in File > Build Settings.";
                coordinateMessage.color = messageError;
                return;
            }
            SimulatorSettings.SetCoordinates(north, east);
            SimulatorSettings.SetLastChoice(aircraftIndex, locationIndex);
            GameObject holder = new GameObject("Flight session");
            DontDestroyOnLoad(holder);
            SimulatorSession session = holder.AddComponent<SimulatorSession>();
            session.aircraftPrefab = aircraft[aircraftIndex].prefabName;
            session.sceneName = location.sceneName;
            session.latitude = north;
            session.longitude = east;
            StartCoroutine(Load(location.sceneName, location.title.ToUpper()));
        }

        // ---- display ----

        // AIRCRAFT in the settings file decides which aircraft can be chosen.
        private void ReadAircraft()
        {
            string[] titles = new string[aircraft.Length];
            for (int i = 0; i < titles.Length; i++) titles[i] = aircraft[i].title;
            offered = SimulatorConfig.Listed("AIRCRAFT", titles);
        }

        private void FillCards()
        {
            int ready = aircraftCards.childCount;
            rowWidth = aircraftCards.sizeDelta.x;
            sideBySide = Mathf.Min(ready, aircraft.Length);
            for (int i = ready; i < aircraft.Length; i++) Instantiate(aircraftCards.GetChild(0).gameObject, aircraftCards, false);
            for (int i = aircraft.Length; i < ready; i++) aircraftCards.GetChild(i).gameObject.SetActive(false);
            // A finger always moves a little when it taps. Only 2 millimetres or more count as dragging.
            EventSystem.current.pixelDragThreshold = Mathf.Max(5, Mathf.RoundToInt(Screen.dpi * 0.08f));
            cards = new AircraftCard[aircraft.Length];
            for (int i = 0; i < cards.Length; i++) {
                int index = i;
                cards[i] = aircraftCards.GetChild(i).GetComponent<AircraftCard>();
                cards[i].button.onClick.AddListener(delegate { SelectAircraft(index); });
            }
            ShowCards();
        }

        // Only the offered aircraft. When the chosen one is not among them, the first one is taken.
        private void ShowCards()
        {
            if (!offered[aircraftIndex]) aircraftIndex = Array.IndexOf(offered, true);
            int count = 0, before = 0;
            for (int i = 0; i < cards.Length; i++) {
                cards[i].gameObject.SetActive(offered[i]);
                if (offered[i]) { count++; if (i < aircraftIndex) before++; }
            }
            // The cards share the whole width of the panel. A row that is wider than its panel can be dragged. The next card then looks in at the edge.
            float gap = aircraftCards.GetComponent<HorizontalLayoutGroup>().spacing;
            float wide = count > sideBySide ? narrowCard : (rowWidth + gap) / count - gap;
            aircraftCards.sizeDelta = new Vector2(count * (wide + gap) - gap, aircraftCards.sizeDelta.y);
            LayoutRebuilder.ForceRebuildLayoutImmediate(aircraftCards);
            ScrollRect window = aircraftCards.GetComponentInParent<ScrollRect>();
            window.horizontalNormalizedPosition = before / Mathf.Max(1f, count - 1f);
            window.enabled = count > sideBySide;
            for (int i = 0; i < cards.Length; i++)
                if (offered[i]) cards[i].Show(aircraft[i].title, Resources.Load<Texture>("Aircraft/Pictures/" + aircraft[i].prefabName));
        }

        private void ShowAircraft()
        {
            AircraftChoice choice = aircraft[aircraftIndex];
            for (int i = 0; i < cards.Length; i++) cards[i].selectedFrame.SetActive(i == aircraftIndex);
            aircraftDescription.text = choice.description;
            SimulationAircraft craft = display.Show(choice.prefabName);
            if (craft == null || craft.profile == null) return;
            FlightProfile profile = craft.profile;
            weight.text = profile.mass.ToString("0.0") + " kg";
            flightTime.text = Mathf.RoundToInt(profile.batterySeconds / 60f) + " min";
            takeoffLabel.text = craft.NeedsRunway ? "TAKEOFF SPEED" : "TAKEOFF";
            takeoffValue.text = craft.NeedsRunway ? profile.TakeoffSpeed.ToString("F0") + " m/s" : "Vertical";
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
