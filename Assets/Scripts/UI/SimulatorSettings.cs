using UnityEngine;

namespace UAVSimulator.UI
{
    public static class SimulatorSettings
    {
        public static int Graphics { get { return PlayerPrefs.GetInt("sim.graphics", 1); } }
        public static string GraphicsName { get { return Graphics == 0 ? "Low (640 x 360)" : Graphics == 1 ? "Medium (960 x 540)" : "High (1280 x 720)"; } }
        public static float Volume { get { return PlayerPrefs.GetFloat("sim.volume", 0.6f); } }
        public static float FieldOfView { get { return PlayerPrefs.GetFloat("sim.fov", 65f); } }
        public static float FollowDistance { get { return PlayerPrefs.GetFloat("sim.follow", 8f); } }
        public static bool Shake { get { return PlayerPrefs.GetInt("sim.shake", 0) != 0; } }

        public static void SetGraphics(int value) { PlayerPrefs.SetInt("sim.graphics", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); ApplyGraphics(); }
        public static void ApplyGraphics()
        {
            int preset = Mathf.Clamp(Graphics, 0, 2);
            QualitySettings.masterTextureLimit = preset == 0 ? 2 : preset == 1 ? 1 : 0;
            QualitySettings.anisotropicFiltering = preset == 2 ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            if (!Application.isEditor) {
                int width = preset == 0 ? 640 : preset == 1 ? 960 : 1280;
                int height = preset == 0 ? 360 : preset == 1 ? 540 : 720;
                Screen.SetResolution(width, height, true);
            }
        }
        public static void SetVolume(float value) { PlayerPrefs.SetFloat("sim.volume", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        public static void SetFieldOfView(float value) { PlayerPrefs.SetFloat("sim.fov", Mathf.Clamp(value, 35f, 95f)); PlayerPrefs.Save(); }
        public static void SetFollowDistance(float value) { PlayerPrefs.SetFloat("sim.follow", Mathf.Clamp(value, 3f, 20f)); PlayerPrefs.Save(); }
        public static void SetShake(bool value) { PlayerPrefs.SetInt("sim.shake", value ? 1 : 0); PlayerPrefs.Save(); }
    }
}
