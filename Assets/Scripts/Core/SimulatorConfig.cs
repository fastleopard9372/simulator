using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace UAVSimulator.Core
{
    // Reads the settings file Assets/StreamingAssets/simulator.env: one KEY=VALUE in each line.
    // A phone uses a file with the same name in the data folder of the app instead, when there is one.
    public static class SimulatorConfig
    {
        public const string FileName = "simulator.env";
        private static readonly Dictionary<string, string> values = new Dictionary<string, string>();
        private static bool loaded;
        private static DateTime changed;
        private static float nextLook;

        // Counts the changes of the file, so everybody can see whether something is new.
        public static int Version { get; private set; }
        // What is wrong with the file, in words for the user. Empty while everything is fine.
        public static string Problem { get; private set; }

        private static string OwnPath { get { return Path.Combine(Application.persistentDataPath, FileName); } }
        private static string DeliveredPath { get { return Path.Combine(Application.streamingAssetsPath, FileName); } }

        public static void Load()
        {
            string text = null;
            try {
                bool own = Application.isMobilePlatform && File.Exists(OwnPath);
                string path = own ? OwnPath : DeliveredPath;
                changed = path.Contains("://") ? DateTime.MinValue : File.GetLastWriteTimeUtc(path);
                text = path.Contains("://") ? ReadFromApp(path) : File.ReadAllText(path);
            } catch (Exception e) { Debug.LogWarning("Settings file: " + e.Message); }
            Read(text);
        }

        // Takes over the settings from a text. Also used by the tests.
        public static void Read(string text)
        {
            loaded = true;
            Version++;
            values.Clear();
            Problem = text == null ? "The file " + FileName + " is missing. The remote control is used." : "";
            foreach (string row in (text ?? "").Split('\n')) {
                string line = row.Trim().TrimStart('\uFEFF');
                int split = line.IndexOf('=');
                if (line.StartsWith("#") || split <= 0) continue;
                string value = line.Substring(split + 1);
                int note = value.IndexOf(" #", StringComparison.Ordinal);
                if (note >= 0) value = value.Substring(0, note);
                values[line.Substring(0, split).Trim().ToUpperInvariant()] = value.Trim().Trim('"');
            }
        }

        // Files inside an Android app can only be read this way.
        private static string ReadFromApp(string path)
        {
            using (WWW file = new WWW(path)) {
                while (!file.isDone) { }
                return string.IsNullOrEmpty(file.error) ? file.text : null;
            }
        }

        // Looks once a second whether somebody has saved the file. Returns true when it was read again.
        public static bool LookForChanges()
        {
            if (!loaded) { Load(); return true; }
            if (Time.realtimeSinceStartup < nextLook) return false;
            nextLook = Time.realtimeSinceStartup + 1f;
            try {
                string path = Application.isMobilePlatform ? OwnPath : DeliveredPath;
                if (!File.Exists(path) || File.GetLastWriteTimeUtc(path) == changed) return false;
            } catch (Exception) { return false; }
            Load();
            return true;
        }

        // ---- values ----

        public static string Text(string key)
        {
            if (!loaded) Load();
            string value;
            return values.TryGetValue(key, out value) ? value : "";
        }

        public static bool On(string key)
        {
            string value = Text(key).ToUpperInvariant();
            return value != "OFF" && value != "0" && value != "NO" && value != "FALSE";
        }

        // Returns "missing" for AUTO, for an empty value and for anything that is not a number.
        public static float Number(string key, float missing)
        {
            float value;
            return float.TryParse(Text(key).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : missing;
        }

        // One of the names of an enum. A wrong word is reported once and gives the usual value.
        public static T Choice<T>(string key, T usual)
        {
            string value = Text(key);
            if (value.Length == 0) return usual;
            foreach (string name in Enum.GetNames(typeof(T)))
                if (string.Equals(name, value, StringComparison.OrdinalIgnoreCase)) return (T)Enum.Parse(typeof(T), name);
            Problem = FileName + ": " + key + "=" + value + " is not possible. " + usual.ToString().ToUpperInvariant() + " is used.";
            return usual;
        }

        // A list with commas, for example CAMERA_VIEWS=ONBOARD, GROUND. Returns for each name whether it is in the list.
        // The beginning of a name is enough. An empty list, ALL, or a list without any known name means all of them.
        public static bool[] Listed(string key, string[] names)
        {
            bool[] wanted = new bool[names.Length];
            bool any = false, all = false;
            foreach (string part in Text(key).Split(',', ';')) {
                string word = Letters(part);
                if (word.Length == 0) continue;
                if (word == "ALL") { all = true; continue; }
                bool known = false;
                for (int i = 0; i < names.Length; i++)
                    if (Letters(names[i]).StartsWith(word, StringComparison.Ordinal)) { wanted[i] = known = any = true; }
                if (!known) Problem = FileName + ": " + key + " has no " + part.Trim() + ".";
            }
            if (all || !any) for (int i = 0; i < wanted.Length; i++) wanted[i] = true;
            return wanted;
        }

        // "Camera Drone", CAMERA_DRONE and cameradrone are the same.
        private static string Letters(string text)
        {
            System.Text.StringBuilder letters = new System.Text.StringBuilder();
            foreach (char c in text) if (char.IsLetterOrDigit(c)) letters.Append(char.ToUpperInvariant(c));
            return letters.ToString();
        }
    }
}
