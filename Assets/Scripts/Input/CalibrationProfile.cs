using UnityEngine;
using UAVSimulator.Core;

namespace UAVSimulator.InputSystem
{
    public sealed class CalibrationProfile
    {
        private const string Prefix = "UAV.Calibration.v1.";
        public readonly int[] minimum = new int[8];
        public readonly int[] center = new int[8];
        public readonly int[] maximum = new int[8];
        public readonly int[] sourceChannel = new int[8];
        public readonly bool[] reversed = new bool[8];
        public float deadZone = 0.04f;
        public float sensitivity = 1f;
        public float smoothing = 0.12f;
        public int layout = 2;
        private readonly float[] filtered = new float[8];
        private bool initialized;
        private static int savedLayout;

        // STICK_MODE in the settings file: 1 or 2. 0 = it is chosen in the settings page.
        public static int FixedLayout { get { int mode = Mathf.RoundToInt(SimulatorConfig.Number("STICK_MODE", 0f)); return mode == 1 || mode == 2 ? mode : 0; } }

        // The stick layout alone. The flight screen asks for it in every frame, so it is read from the storage only once.
        public static int SavedLayout {
            get {
                int wanted = FixedLayout;
                if (wanted != 0) return wanted;
                if (savedLayout == 0) savedLayout = PlayerPrefs.GetInt(Prefix + "layout", 2) == 1 ? 1 : 2;
                return savedLayout;
            }
        }

        public CalibrationProfile()
        {
            for (int i = 0; i < 8; i++) {
                minimum[i] = 0; center[i] = 500; maximum[i] = 1000; sourceChannel[i] = i;
            }
        }

        public void Load()
        {
            for (int i = 0; i < 8; i++) {
                minimum[i] = PlayerPrefs.GetInt(Prefix + "min" + i, 0);
                center[i] = PlayerPrefs.GetInt(Prefix + "center" + i, 500);
                maximum[i] = PlayerPrefs.GetInt(Prefix + "max" + i, 1000);
                sourceChannel[i] = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "map" + i, i), 0, 7);
                reversed[i] = PlayerPrefs.GetInt(Prefix + "reverse" + i, 0) == 1;
            }
            deadZone = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "deadZone", 0.04f), 0f, 0.3f);
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "sensitivity", 1f), 0.2f, 2f);
            smoothing = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "smoothing", 0.12f));
            savedLayout = 0;
            layout = SavedLayout;
            initialized = false;
        }

        public void Save()
        {
            for (int i = 0; i < 8; i++) {
                PlayerPrefs.SetInt(Prefix + "min" + i, minimum[i]);
                PlayerPrefs.SetInt(Prefix + "center" + i, center[i]);
                PlayerPrefs.SetInt(Prefix + "max" + i, maximum[i]);
                PlayerPrefs.SetInt(Prefix + "map" + i, sourceChannel[i]);
                PlayerPrefs.SetInt(Prefix + "reverse" + i, reversed[i] ? 1 : 0);
            }
            PlayerPrefs.SetFloat(Prefix + "deadZone", deadZone);
            PlayerPrefs.SetFloat(Prefix + "sensitivity", sensitivity);
            PlayerPrefs.SetFloat(Prefix + "smoothing", smoothing);
            PlayerPrefs.SetInt(Prefix + "layout", layout);
            savedLayout = 0;
            PlayerPrefs.Save();
        }

        public void ResetSmoothing() { initialized = false; }

        public SimulatorChannels Apply(int[] raw, float deltaTime)
        {
            SimulatorChannels channels = new SimulatorChannels();
            if (raw == null || raw.Length < 8) return channels;
            for (int i = 0; i < 8; i++) {
                float value;
                if (!Position(raw, i, out value)) continue;
                // Only sticks are smoothed. A short press of a button would get lost.
                if (!initialized || i >= 4 || smoothing <= 0f) filtered[i] = value;
                else filtered[i] = Mathf.Lerp(filtered[i], value, 1f - Mathf.Exp(-deltaTime / smoothing));
                channels.Set(i, filtered[i]);
            }
            initialized = true;
            return channels;
        }

        // Where the sticks and switches are now, without smoothing.
        public SimulatorChannels Check(int[] raw)
        {
            SimulatorChannels channels = new SimulatorChannels();
            if (raw == null || raw.Length < 8) return channels;
            for (int i = 0; i < 8; i++) { float value; if (Position(raw, i, out value)) channels.Set(i, value); }
            return channels;
        }

        // Returns false when this channel is not measured correctly.
        private bool Position(int[] raw, int i, out float value)
        {
            value = 0f;
            int source = sourceChannel[i], low = minimum[i], mid = center[i], high = maximum[i];
            // The throttle and the switches run from 0 to 1, the other sticks from -1 to 1.
            bool lever = i == 2 || i >= 4;
            if (lever && (mid <= low || mid >= high)) mid = (low + high) / 2;       // their centre need not be measured
            if (source < 0 || source > 7 || low < 0 || high > 1000 || low >= mid || mid >= high) return false;
            value = (raw[source] - mid) / (float)(raw[source] >= mid ? high - mid : mid - low);
            if (reversed[i]) value = -value;
            if (lever) { value = Mathf.Clamp01(value * 0.5f + 0.5f); return true; }
            float magnitude = Mathf.Abs(value);
            value = magnitude <= deadZone ? 0f : Mathf.Sign(value) * (magnitude - deadZone) / (1f - deadZone);
            value = Mathf.Clamp(value * sensitivity, -1f, 1f);
            return true;
        }
    }
}
