using UnityEngine;
using UAVSimulator.Core;

namespace UAVSimulator.EnvironmentSystem
{
    // Weather, time of day and wind. The settings file gives the first values; the menus change them until the program ends.
    public static class StartConditions
    {
        public static WeatherKind Weather { get; private set; }
        public static DayPhase Time { get; private set; }
        public static float Wind { get; private set; }          // metres per second; negative = the usual wind of the weather
        private static string readWeather, readTime, readWind;

        // Takes over what is new in the settings file. Returns true when something has changed.
        public static bool ReadSettings()
        {
            bool changed = false;
            if (readWeather != SimulatorConfig.Text("WEATHER")) {
                readWeather = SimulatorConfig.Text("WEATHER");
                Weather = SimulatorConfig.Choice("WEATHER", WeatherKind.Clear);
                changed = true;
            }
            if (readTime != SimulatorConfig.Text("TIME")) {
                readTime = SimulatorConfig.Text("TIME");
                Time = SimulatorConfig.Choice("TIME", DayPhase.Day);
                changed = true;
            }
            if (readWind != SimulatorConfig.Text("WIND")) {
                readWind = SimulatorConfig.Text("WIND");
                Wind = Mathf.Min(12f, SimulatorConfig.Number("WIND", -1f));
                changed = true;
            }
            return changed;
        }

        public static void ApplyTo(EnvironmentWeather scene, bool atOnce)
        {
            scene.phase = Time;
            scene.SetWeather(Weather);
            if (Wind >= 0f) scene.SetWind(Wind);
            if (atOnce) scene.Settle();
        }

        // After a change in a menu. A new weather brings its usual wind; everything else keeps the wind of the scene.
        public static void Remember(EnvironmentWeather scene, bool keepWind)
        {
            Weather = scene.weather; Time = scene.phase;
            if (keepWind) Wind = scene.WindMetres; else Wind = -1f;
        }
    }
}
