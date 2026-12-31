using System.Collections.Generic;
using UnityEngine;
using UAVSimulator.Bluetooth;
using UAVSimulator.Core;

namespace UAVSimulator.InputSystem
{
    // Keeps the connection to the real remote control, in the menu as well as during the flight.
    // It connects by itself: RC_DEVICE, RC_PORT and RC_BAUD in the settings file choose the device.
    public sealed class RcLink : MonoBehaviour
    {
        public const string AnyPort = "*";
        private const float Patience = 9f;              // seconds without a signal before the next device is tried
        private static readonly string[] UsualNames = { "HC-05", "HC-06", "HC05", "HC06", "UAV", "RC", "BT" };
        private static RcLink instance;

        public BluetoothInputProvider Provider { get; private set; }
        public CalibrationProfile Calibration { get; private set; }
        private IRcClient client;
        private readonly List<string> addresses = new List<string>();
        private readonly List<string> names = new List<string>();
        private int device = -1, countedPackets, version;
        private string settings;
        private bool chosen;                            // by the user or in the settings file, so no other device is tried
        private float tryUntil, nextList, countFrom;

        public static RcLink Open()
        {
            if (instance != null) return instance;
            GameObject holder = new GameObject("Remote control");
            DontDestroyOnLoad(holder);
            instance = holder.AddComponent<RcLink>();
            return instance;
        }

        public static void Close() { if (instance != null) Destroy(instance.gameObject); instance = null; }

        private void Awake()
        {
            Calibration = new CalibrationProfile();
            Calibration.Load();
            Provider = new BluetoothInputProvider(Calibration);
            StartClient();
        }

        private static string Wanted { get { return SimulatorConfig.Text("RC_DEVICE") + "|" + SimulatorConfig.Text("RC_PORT") + "|" + SimulatorConfig.Text("RC_BAUD"); } }

        // Also after a change in the settings file.
        private void StartClient()
        {
            settings = Wanted; version = SimulatorConfig.Version;
            if (client != null) client.Dispose();
            client = RcClient.Create((int)SimulatorConfig.Number("RC_BAUD", 9600f));
            Provider.Use(client);
            device = -1; chosen = false; nextList = tryUntil = 0f;
        }

        private void OnDestroy() { if (client != null) client.Dispose(); }

        public bool HasSignal { get { return Provider.HasSignal; } }
        public int PacketsPerSecond { get; private set; }

        // 0 to 4 for the signal bars on the screens. Good programs send 17 to 50 packets each second.
        public int Bars {
            get {
                int packets = HasSignal ? PacketsPerSecond : 0;
                return packets == 0 ? 0 : packets < 6 ? 1 : packets < 10 ? 2 : packets < 14 ? 3 : 4;
            }
        }

        // One or two short sentences for the user.
        public string State {
            get {
                if (HasSignal) return "Connected: " + (client.Connection.Length > 0 ? client.Connection : Name);
                if (!client.Available) return "A remote control needs Windows or Android.";
                if (!client.Enabled) return "Bluetooth is switched off. Switch it on in the Android settings.";
                if (addresses.Count == 0) return "No paired remote control. Pair it in the Android settings.";
                string error = client.Error;
                return "Searching: " + Name + (error.Length > 0 ? ". " + error : "");
            }
        }

        // ---- list of devices ----

        public string Name { get { return device < 0 || device >= names.Count ? "remote control" : names[device]; } }
        public int DeviceCount { get { return names.Count; } }
        public string DeviceName(int index) { return names[index]; }
        public int Device { get { return device; } }

        public void ReadDevices()
        {
            string before = device >= 0 && device < addresses.Count ? addresses[device] : "";
            addresses.Clear(); names.Clear();
            foreach (string line in client.PairedDevices().Split('\n')) {
                int split = line.IndexOf('|');
                if (split <= 0) continue;
                addresses.Add(line.Substring(0, split));
                names.Add(line.Substring(split + 1));
            }
            device = addresses.IndexOf(before);
        }

        public void Choose(int index)
        {
            if (index < 0 || index >= addresses.Count) return;
            chosen = true;
            Use(index);
        }

        private void Use(int index)
        {
            device = index;
            tryUntil = Time.realtimeSinceStartup + Patience;
            client.Connect(addresses[index]);
        }

        // ---- connecting by itself ----

        private void Update()
        {
            if (version != SimulatorConfig.Version) { version = SimulatorConfig.Version; if (settings != Wanted) StartClient(); }
            Provider.Poll();
            float now = Time.realtimeSinceStartup;
            if (now - countFrom >= 1f) {
                PacketsPerSecond = Mathf.RoundToInt((Provider.Packets - countedPackets) / (now - countFrom));
                countedPackets = Provider.Packets; countFrom = now;
            }
            if (HasSignal) { tryUntil = now + Patience; return; }
            if (!client.Available || now < nextList) return;
            nextList = now + 1f;
            if (device < 0) {
                ReadDevices();
                if (addresses.Count > 0) Use(FirstDevice());
            } else if (now > tryUntil && addresses[device] != AnyPort) {
                if (chosen) Use(device); else Use((device + 1) % addresses.Count);
            }
        }

        // The device from the settings file, otherwise the first one with the name of a usual module.
        private int FirstDevice()
        {
            string wanted = SimulatorConfig.Text(Application.isMobilePlatform ? "RC_DEVICE" : "RC_PORT").Trim();
            if (wanted.Length > 0) {
                chosen = true;
                for (int i = 0; i < names.Count; i++)
                    if (Same(names[i], wanted) || Same(addresses[i], wanted)) return i;
                if (!Application.isMobilePlatform) { addresses.Add(wanted); names.Add(wanted); return addresses.Count - 1; }
                chosen = false;
            }
            foreach (string usual in UsualNames)
                for (int i = 0; i < names.Count; i++) if (names[i].ToUpperInvariant().Contains(usual)) return i;
            return 0;
        }

        private static bool Same(string a, string b) { return string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase); }
    }
}
