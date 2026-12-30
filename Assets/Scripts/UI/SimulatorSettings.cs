using UnityEngine;
using UAVSimulator.Core;
using UAVSimulator.InputSystem;

namespace UAVSimulator.UI
{
    // Player settings and the last menu choices. They are stored on the device and need no internet.
    public static class SimulatorSettings
    {
        // ---- graphics, sound and camera ----
        public static int Graphics { get { return PlayerPrefs.GetInt("sim.graphics", 1); } }
        public static string GraphicsName { get { return Graphics == 0 ? "Low" : Graphics == 1 ? "Medium" : "High"; } }
        public static float Volume { get { return PlayerPrefs.GetFloat("sim.volume", 0.6f); } }
        public static float FieldOfView { get { return PlayerPrefs.GetFloat("sim.fov", 65f); } }
        public static float FollowDistance { get { return PlayerPrefs.GetFloat("sim.distance", 6f); } }
        public static bool Shake { get { return PlayerPrefs.GetInt("sim.vibration", 1) != 0; } }
        public static bool ShowMap { get { return PlayerPrefs.GetInt("sim.map", 1) != 0; } }

        public static void SetGraphics(int value) { PlayerPrefs.SetInt("sim.graphics", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); ApplyGraphics(); }
        public static void ApplyGraphics()
        {
            int preset = Mathf.Clamp(Graphics, 0, 2);
            QualitySettings.masterTextureLimit = preset == 0 ? 1 : 0;
            QualitySettings.anisotropicFiltering = preset == 0 ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
            if (!Application.isEditor) {
                int width = preset == 0 ? 640 : preset == 1 ? 960 : 1280;
                int height = preset == 0 ? 360 : preset == 1 ? 540 : 720;
                Screen.SetResolution(width, height, true);
            }
        }
        public static void SetVolume(float value) { PlayerPrefs.SetFloat("sim.volume", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        public static void SetFieldOfView(float value) { PlayerPrefs.SetFloat("sim.fov", Mathf.Clamp(value, 35f, 95f)); PlayerPrefs.Save(); }
        public static void SetFollowDistance(float value) { PlayerPrefs.SetFloat("sim.distance", Mathf.Clamp(value, 3f, 20f)); PlayerPrefs.Save(); }
        public static void SetShake(bool value) { PlayerPrefs.SetInt("sim.vibration", value ? 1 : 0); PlayerPrefs.Save(); }
        public static void SetShowMap(bool value) { PlayerPrefs.SetInt("sim.map", value ? 1 : 0); PlayerPrefs.Save(); }

        // ---- controller ----
        public static ControllerType Controller {
            get { return (ControllerType)PlayerPrefs.GetInt("sim.controller", (int)(Application.isMobilePlatform ? ControllerType.Touch : ControllerType.Keyboard)); }
        }
        public static void SetController(ControllerType value) { PlayerPrefs.SetInt("sim.controller", (int)value); PlayerPrefs.Save(); }

        // Keyboard: W A S D are the left stick and the arrow keys the right one, like the hands on a remote control.
        // Switched off, it is the other way round and W A S D move the aircraft.
        public static bool WasdIsLeftStick { get { return PlayerPrefs.GetInt("sim.wasdLeft", 1) != 0; } }
        public static void SetWasdIsLeftStick(bool value) { PlayerPrefs.SetInt("sim.wasdLeft", value ? 1 : 0); PlayerPrefs.Save(); }

        // Stick layout: 2 has the throttle on the left stick, 1 has it on the right. Saved with the calibration.
        public static int StickLayout {
            get { CalibrationProfile calibration = new CalibrationProfile(); calibration.Load(); return calibration.layout; }
        }
        public static void SetStickLayout(int value)
        {
            CalibrationProfile calibration = new CalibrationProfile();
            calibration.Load(); calibration.layout = value; calibration.Save();
        }

        // ---- last choices in the menu ----
        public static int LastAircraft { get { return PlayerPrefs.GetInt("sim.lastAircraft", 0); } }
        public static int LastLocation { get { return PlayerPrefs.GetInt("sim.lastLocation", 0); } }
        public static int LastExercise { get { return PlayerPrefs.GetInt("sim.lastExercise", 0); } }
        public static void SetLastChoice(int aircraft, int location, int exercise)
        {
            PlayerPrefs.SetInt("sim.lastAircraft", aircraft); PlayerPrefs.SetInt("sim.lastLocation", location);
            PlayerPrefs.SetInt("sim.lastExercise", exercise); PlayerPrefs.Save();
        }

        // Coordinates of the launch pad in degrees. Text keeps every digit; a float would not.
        public static string Latitude { get { return PlayerPrefs.GetString("sim.latitude", "0"); } }
        public static string Longitude { get { return PlayerPrefs.GetString("sim.longitude", "0"); } }
        public static void SetCoordinates(double latitude, double longitude)
        {
            PlayerPrefs.SetString("sim.latitude", GeoReference.Format(latitude, 6).TrimEnd('0').TrimEnd('.'));
            PlayerPrefs.SetString("sim.longitude", GeoReference.Format(longitude, 6).TrimEnd('0').TrimEnd('.'));
            PlayerPrefs.Save();
        }
    }
}
