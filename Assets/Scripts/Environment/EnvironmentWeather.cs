using UnityEngine;

namespace UAVSimulator.EnvironmentSystem
{
    public enum DayPhase { Day, Sunset, Night }
    public enum WeatherKind { Clear, Cloudy, Windy, Rain, Wet, Snow }
    public enum MobileGraphicsPreset { Low, Medium, High }

    // Weather, time of day, wind and graphics level of the scene. The looks are in Assets/World/Weather.asset
    public sealed class EnvironmentWeather : MonoBehaviour
    {
        public const float MetresPerSecond = 3.5f;          // wind strength 1 in metres per second
        private const float WindFrom = 235f;                // usual direction of the wind, in degrees: south-west
        private const float SecondsToWet = 9f, SecondsToSnow = 25f;

        public Light sun;
        public WeatherLooks looks;
        public DayPhase phase = DayPhase.Day;
        public WeatherKind weather = WeatherKind.Clear;
        public MobileGraphicsPreset graphicsPreset = MobileGraphicsPreset.Low;
        [Tooltip("1 = 3.5 metres per second.")]
        public float windStrength = 0.5f;

        // Wind at this moment in units of 3.5 metres per second. It changes a little all the time.
        public static Vector3 Wind { get; private set; }
        public WeatherLook Look { get; private set; }
        // From 0 to 1, for the effects: what falls now, and how wet or white the ground is.
        public float Rain { get; private set; }
        public float Snowfall { get; private set; }
        public float Wet { get; private set; }
        public float Snow { get; private set; }
        // Batteries give less energy when it is cold. 1 = normal.
        public static float BatteryUse { get { return cold ? 1.3f : 1f; } }
        private static bool cold;

        private readonly SkyLighting lighting = new SkyLighting();

        private void Awake() { Apply(); Settle(); }

        private void Update()
        {
            float time = Time.time, turn = (WindFrom + 180f + 28f * (Mathf.PerlinNoise(time * 0.02f, 0.5f) - 0.5f) * 2f) * Mathf.Deg2Rad;
            float strength = windStrength * (0.75f + 0.5f * Mathf.PerlinNoise(0.5f, time * 0.11f));
            Wind = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * strength;
            lighting.Move(Wind * MetresPerSecond);
            if (Look == null) return;
            Rain = Mathf.MoveTowards(Rain, Look.rain, Time.deltaTime * 0.3f);
            Snowfall = Mathf.MoveTowards(Snowfall, Look.snowfall, Time.deltaTime * 0.3f);
            Wet = Mathf.MoveTowards(Wet, Look.wet, Time.deltaTime / SecondsToWet);
            Snow = Mathf.MoveTowards(Snow, Look.snow, Time.deltaTime / SecondsToSnow);
            ShowGround();
        }

        private void ShowGround() { SkyLighting.SetWeather(Wet, Snow, NightLights, Rain); }
        // From 0 to 1: lamps and windows.
        public float NightLights { get { return phase == DayPhase.Night ? 1f : phase == DayPhase.Sunset ? 0.45f : Look != null && Look.rain > 0f ? 0.25f : 0f; } }

        // The ground gets wet or white at once, for the start of a flight.
        public void Settle()
        {
            if (Look == null) return;
            Rain = Look.rain; Snowfall = Look.snowfall; Wet = Look.wet; Snow = Look.snow;
            ShowGround();
        }

        public void NextPhase() { ChangePhase(1); }
        public void ChangePhase(int step) { phase = (DayPhase)(((int)phase + step + 3) % 3); Apply(); }

        // Every weather brings its usual wind; the wind can be changed afterwards.
        public void SetWeather(WeatherKind kind)
        {
            weather = kind;
            Apply();
            if (Look != null) windStrength = looks.day[(int)kind].wind / MetresPerSecond;
        }
        public void ChangeWeather(int step)
        {
            int count = System.Enum.GetValues(typeof(WeatherKind)).Length;
            SetWeather((WeatherKind)(((int)weather + step + count) % count));
        }

        public void NextGraphicsPreset()
        {
            graphicsPreset = (MobileGraphicsPreset)(((int)graphicsPreset + 1) % 3);
            Apply();
        }
        public void IncreaseWind() { SetWind(windStrength * MetresPerSecond + 1f); }
        public void DecreaseWind() { SetWind(windStrength * MetresPerSecond - 1f); }
        public float WindMetres { get { return Mathf.Round(windStrength * MetresPerSecond); } }
        public void SetWind(float metresPerSecond) { windStrength = Mathf.Clamp(Mathf.Round(metresPerSecond), 0f, 12f) / MetresPerSecond; }

        public void Apply()
        {
            ApplyGraphics();
            if (looks == null || looks.day.Length <= (int)weather) { Debug.LogWarning("Weather and graphics: Looks is empty. Use Assets/World/Weather.asset"); return; }
            WeatherLook day = looks.day[(int)weather];
            bool overcast = day.rain > 0f || day.snowfall > 0f;
            Look = Mix(day, phase == DayPhase.Day ? day : phase == DayPhase.Sunset ? looks.sunset : looks.night, overcast);
            cold = day.snowfall > 0f;
            Color dim = !overcast || phase == DayPhase.Day ? Color.white : phase == DayPhase.Sunset ? new Color(0.62f, 0.55f, 0.52f) : new Color(0.13f, 0.15f, 0.19f);
            lighting.Apply(Look, dim, NightLights, sun);
            lighting.Move(Wind * MetresPerSecond);
            ShowGround();
        }

        // In the evening and at night the sky comes from the time of day, but rain and snow stay. A closed cover of clouds hides the evening sky.
        private static WeatherLook Mix(WeatherLook day, WeatherLook time, bool overcast)
        {
            if (day == time || overcast) return day;
            WeatherLook look = new WeatherLook();
            look.name = day.name; look.skyPicture = time.skyPicture; look.skyTint = time.skyTint; look.horizon = time.horizon; look.horizonSun = time.horizonSun; look.top = time.top; look.ground = time.ground;
            look.sun = time.sun; look.sunHeight = time.sunHeight; look.light = time.light; look.lightBelow = time.lightBelow;
            look.haze = Mathf.Max(day.haze, time.haze); look.skyHaze = time.skyHaze; look.cloudShadows = day.cloudShadows * 0.6f;
            look.rain = day.rain; look.wet = day.wet; look.snowfall = day.snowfall; look.snow = day.snow; look.wind = day.wind;
            return look;
        }

        private void ApplyGraphics()
        {
            bool low = graphicsPreset == MobileGraphicsPreset.Low, high = graphicsPreset == MobileGraphicsPreset.High;
            // Only the aircraft uses the shadows of Unity, for its shade on itself; the world has its own, cheaper shadows.
            if (sun != null) sun.shadows = low ? LightShadows.None : LightShadows.Hard;
            if (sun != null) sun.shadowCustomResolution = high ? 2048 : 1024;
            QualitySettings.shadowDistance = low ? 0f : high ? 40f : 20f;
            QualitySettings.lodBias = low ? 0.55f : high ? 1f : 0.8f;
            QualitySettings.antiAliasing = low ? 0 : 2;
            Application.targetFrameRate = 30;
        }

        private void OnDestroy()
        {
            Wind = Vector3.zero;
            cold = false;
            lighting.Release();
        }
    }
}
