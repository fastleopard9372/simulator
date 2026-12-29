using UnityEngine;

namespace UAVSimulator.UI
{
    public static class SimulatorSettings
    {
        public static int Graphics { get { return PlayerPrefs.GetInt("sim.graphics", 0); } }
        public static float Volume { get { return PlayerPrefs.GetFloat("sim.volume", 0.6f); } }
        public static float FieldOfView { get { return PlayerPrefs.GetFloat("sim.fov", 65f); } }
        public static float FollowDistance { get { return PlayerPrefs.GetFloat("sim.follow", 8f); } }
        public static bool Shake { get { return PlayerPrefs.GetInt("sim.shake", 0) != 0; } }

        public static void SetGraphics(int value) { PlayerPrefs.SetInt("sim.graphics", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        public static void SetVolume(float value) { PlayerPrefs.SetFloat("sim.volume", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        public static void SetFieldOfView(float value) { PlayerPrefs.SetFloat("sim.fov", Mathf.Clamp(value, 35f, 95f)); PlayerPrefs.Save(); }
        public static void SetFollowDistance(float value) { PlayerPrefs.SetFloat("sim.follow", Mathf.Clamp(value, 3f, 20f)); PlayerPrefs.Save(); }
        public static void SetShake(bool value) { PlayerPrefs.SetInt("sim.shake", value ? 1 : 0); PlayerPrefs.Save(); }
    }
}
