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
        private bool throttleHeld;

        private void Awake()
        {
            provider = new KeyboardInputProvider();
            ProviderName = "Keyboard";
        }

        private void Update()
        {
            SimulatorChannels value = provider.Read();
            // After a restart the motors wait until the throttle stick has been lowered once.
            if (value.throttle < 0.05f) throttleHeld = false;
            if (throttleHeld) value.throttle = 0f;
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
            BluetoothProvider = nextProvider as BluetoothInputProvider;
            ProviderName = BluetoothProvider != null ? "Bluetooth" :
                nextProvider is TouchInputProvider ? "Touch" : "Keyboard";
            SignalLost = false;
            AwaitingSafeResume = false;
        }

        public void ResetThrottle()
        {
            provider.ResetThrottle();
            throttleHeld = true;
        }

        public void UseKeyboard() { SetProvider(new KeyboardInputProvider()); }

        public void UseBluetooth(BluetoothSppClient client, CalibrationProfile calibration)
        {
            SetProvider(new BluetoothInputProvider(client, calibration));
        }

        public bool TryResume()
        {
            if (!AwaitingSafeResume || BluetoothProvider == null || !BluetoothProvider.HasSignal) return false;
            SimulatorChannels safeCheck = BluetoothProvider.calibration.Apply(BluetoothProvider.raw, 0f);
            if (safeCheck.throttle > 0.05f || safeCheck.arm > 0.5f) return false;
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
