using System;
using System.Collections.Generic;
using UnityEngine;
using UAVSimulator.Bluetooth;

namespace UAVSimulator.InputSystem
{
    public enum ControllerType { Keyboard, Touch, Bluetooth }

    // Chooses which controller flies the aircraft and keeps the list of paired Bluetooth controllers.
    public sealed class ControllerSwitch : IDisposable
    {
        public ControllerType Selected { get; private set; }
        private readonly ControllerInputManager input;
        private readonly TouchInputProvider touch;
        private readonly BluetoothSppClient client = new BluetoothSppClient();
        private readonly List<string> addresses = new List<string>();
        private readonly List<string> names = new List<string>();
        private int device;

        public ControllerSwitch(ControllerInputManager input, VirtualStick left, VirtualStick right)
        {
            this.input = input;
            touch = new TouchInputProvider(left, right, LoadCalibration());
        }

        public bool UsesTouch { get { return input.ProviderName == "Touch"; } }
        public bool TouchArmed { get { return touch.armed; } }
        public void ToggleTouchArm() { touch.armed = !touch.armed; }

        public string Name {
            get { return Selected == ControllerType.Keyboard ? "Keyboard" : Selected == ControllerType.Touch ? "Touch sticks" : "RC controller"; }
        }

        // How to raise the throttle with the active controller. A sentence that can be continued.
        public string ThrottleHelp {
            get {
                if (input.ProviderName == "Keyboard") return input.WasdIsLeftStick ? "Hold W" : "Hold UP ARROW";
                if (input.ProviderName == "Bluetooth") return "Switch ARM on and push the throttle stick up";
                return (touch.armed ? "Push the " : "Press ARM, then push the ") + (touch.Layout == 2 ? "left" : "right") + " stick up";
            }
        }

        public void Step(int step)
        {
            int count = 3, next = (int)Selected;
            do next = (next + step + count) % count;
            while (Application.isMobilePlatform && next == (int)ControllerType.Keyboard);
            Select((ControllerType)next);
        }

        public void Select(ControllerType type)
        {
            Selected = type;
            // The previous controller keeps working until Connect is pressed.
            if (type == ControllerType.Bluetooth) { ReadPairedDevices(); return; }
            client.Disconnect();
            if (type == ControllerType.Touch) input.SetProvider(touch); else input.UseKeyboard();
        }

        // Stick layout 1 or 2. Changing it returns the throttle stick to its lowest position.
        public void SetTouchLayout(int layout) { if (touch.Layout != layout) touch.SetLayout(layout); }

        // ---- Bluetooth. Pairing is done in the Android settings. ----

        public string Device {
            get {
                if (!client.Available) return "Bluetooth works only on Android";
                if (!client.Enabled) return "Bluetooth is switched off";
                if (addresses.Count == 0) return "No paired controller";
                return names[device] + (client.Connected ? "  (connected)" : "");
            }
        }

        public void StepDevice(int step)
        {
            if (addresses.Count > 0) device = (device + step + addresses.Count) % addresses.Count;
        }

        public bool Connect()
        {
            if (addresses.Count == 0) return false;
            client.Connect(addresses[device]);
            input.UseBluetooth(client, LoadCalibration());
            return true;
        }

        // The Android plugin returns one "address|name" line for each paired device.
        private void ReadPairedDevices()
        {
            addresses.Clear(); names.Clear(); device = 0;
            foreach (string line in client.PairedDevices().Split('\n')) {
                int split = line.IndexOf('|');
                if (split <= 0) continue;
                addresses.Add(line.Substring(0, split));
                names.Add(line.Substring(split + 1));
            }
        }

        private static CalibrationProfile LoadCalibration()
        {
            CalibrationProfile calibration = new CalibrationProfile();
            calibration.Load();
            return calibration;
        }

        public void Dispose() { client.Dispose(); }
    }
}
