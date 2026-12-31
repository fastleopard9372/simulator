using System;
using UnityEngine;

namespace UAVSimulator.EnvironmentSystem
{
    // Colours, light and strength of every kind of weather. Change them in Assets/World/Weather.asset
    public sealed class WeatherLooks : ScriptableObject
    {
        [Tooltip("In the order Clear, Cloudy, Windy, Rain, Wet, Snow. For the daytime.")]
        public WeatherLook[] day = new WeatherLook[0];
        public WeatherLook sunset = new WeatherLook();
        public WeatherLook night = new WeatherLook();
    }

    [Serializable]
    public sealed class WeatherLook
    {
        public string name;
        [Tooltip("Name of a picture in Assets/Resources/Sky, without .jpg. It is round and shows the whole sky: the middle is straight up, the edge is the horizon, north is at the top. Only the one in use is in the memory.")]
        public string skyPicture;
        public Color skyTint = Color.white;
        [Tooltip("Colour of the haze and of the sky just above the horizon, away from the sun and below the sun.")]
        public Color horizon = Color.white;
        public Color horizonSun = Color.white;
        [Tooltip("Average colour of the upper sky, for windows, water and aircraft.")]
        public Color top = Color.white;
        [Tooltip("Colour of the land in windows and on the lower side of the aircraft.")]
        public Color ground = Color.grey;
        public Color sun = Color.white;
        [Range(3f, 80f)] public float sunHeight = 40f;
        [Tooltip("Light from the sky on faces that look up, and light from the ground on faces that look down.")]
        public Color light = Color.grey;
        public Color lightBelow = Color.grey;
        [Tooltip("Strength of the haze. With 1 half of the colour is lost after 7 km, with 10 after 700 m.")]
        public float haze = 1f;
        [Tooltip("How high the haze reaches in the sky. 0.05 = only at the horizon, 0.5 = half of the sky.")]
        [Range(0.02f, 1f)] public float skyHaze = 0.08f;
        [Tooltip("Shadows of the clouds that move over the land.")]
        [Range(0f, 1f)] public float cloudShadows;
        [Range(0f, 1f)] public float rain, wet, snowfall, snow;
        [Tooltip("Usual wind in metres per second.")]
        public float wind = 2f;
    }
}
