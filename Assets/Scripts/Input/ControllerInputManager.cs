using UnityEngine;
using UAVSimulator.Bluetooth;

namespace UAVSimulator.InputSystem
{
    public sealed class ControllerInputManager : MonoBehaviour
    {
        public SimulatorChannels Channels { get; private set; }
        public bool SignalLost { get; private set; }
        public bool AwaitingSafeResume { get; private set; }
        public string ProviderName { get; private set; }
        public BluetoothInputProvider BluetoothProvider { get; private set; }
        private IInputProvider provider;
        private float previousTimeScale = 1f;
        private bool throttleHeld, throttleCentred;

        // Set by the aircraft: true while the middle of the throttle stick means "keep the height".
        public bool ThrottleCentred {
            get { return throttleCentred; }
            set { throttleCentred = value; provider.SetThrottleCentred(value); }
        }
        // Which keys move the left stick: W A S D or the arrow keys. The others move the right stick.
        public bool WasdIsLeftStick { get; private set; }
        // Where the throttle stick rests, with a little room for a stick that does not return exactly.
        private float ThrottleRest { get { return throttleCentred ? 0.56f : 0.06f; } }

        private void Awake()
        {
            provider = new KeyboardInputProvider();
            ProviderName = "Keyboard";
        }

        private void Update()
        {
            SimulatorChannels value = provider.Read();
            // After a restart the motors wait until the throttle stick has been back in its resting place.
            if (value.throttle < ThrottleRest) throttleHeld = false;
            if (throttleHeld) value.throttle = throttleCentred ? 0.5f : 0f;
            Channels = value;
            if (BluetoothProvider != null && provider == BluetoothProvider) {
                if (!BluetoothProvider.HasSignal) {
                    SignalLost = true;
                    AwaitingSafeResume = true;
                    if (Time.timeScale != 0f) {
                        previousTimeScale = Time.timeScale;
                        Time.timeScale = 0f;
                    }
                } else if (AwaitingSafeResume) {
                    Channels = new SimulatorChannels();
                }
            }
        }

        public void SetProvider(IInputProvider nextProvider)
        {
            if (nextProvider == null) return;
            if (Time.timeScale == 0f && AwaitingSafeResume) Time.timeScale = previousTimeScale;
            provider = nextProvider;
            provider.SetThrottleCentred(throttleCentred);
            BluetoothProvider = nextProvider as BluetoothInputProvider;
            ProviderName = BluetoothProvider != null ? "Bluetooth" :
                nextProvider is TouchInputProvider ? "Touch" : "Keyboard";
            SignalLost = false;
            AwaitingSafeResume = false;
        }

        public void Restart()
        {
            provider.Restart();
            throttleHeld = true;
        }

        public void NextMode() { provider.NextMode(); }

        public void UseKeyboard()
        {
            KeyboardInputProvider keyboard = new KeyboardInputProvider();
            keyboard.wasdIsLeftStick = WasdIsLeftStick;
            SetProvider(keyboard);
        }

        public void SetKeyboardLayout(bool wasdIsLeftStick)
        {
            WasdIsLeftStick = wasdIsLeftStick;
            KeyboardInputProvider keyboard = provider as KeyboardInputProvider;
            if (keyboard != null) keyboard.wasdIsLeftStick = wasdIsLeftStick;
        }

        public void UseBluetooth(BluetoothSppClient client, CalibrationProfile calibration)
        {
            SetProvider(new BluetoothInputProvider(client, calibration));
        }

        public bool TryResume()
        {
            if (!AwaitingSafeResume || BluetoothProvider == null || !BluetoothProvider.HasSignal) return false;
            SimulatorChannels safeCheck = BluetoothProvider.calibration.Apply(BluetoothProvider.raw, 0f);
            if (safeCheck.throttle > ThrottleRest || safeCheck.arm > 0.5f) return false;
            SignalLost = false;
            AwaitingSafeResume = false;
            Time.timeScale = previousTimeScale;
            return true;
        }

        private void OnDestroy()
        {
            if (AwaitingSafeResume && Time.timeScale == 0f) Time.timeScale = previousTimeScale;
        }
    }
}
