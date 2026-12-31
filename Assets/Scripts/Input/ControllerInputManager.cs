using UnityEngine;

namespace UAVSimulator.InputSystem
{
    // Gives the stick positions of the chosen controller to the aircraft, the camera and the screen.
    public sealed class ControllerInputManager : MonoBehaviour
    {
        private const float LongPress = 0.3f;           // seconds; then the CAMERA button is used for tilting
        private const float TiltPerSecond = 0.8f;
        private const float SteadySignal = 1f;          // seconds until a flight goes on by itself

        public SimulatorChannels Channels { get; private set; }
        public bool SignalLost { get; private set; }
        // The simulation has to stand still until the remote control is ready.
        public bool AwaitingSafeResume { get; private set; }
        public string ProviderName { get; private set; }
        public BluetoothInputProvider BluetoothProvider { get; private set; }
        // True in one frame after a short press of the CAMERA button.
        public bool CameraPressed { get; private set; }
        // Set by the aircraft.
        public bool InFlight { get; set; }
        private IInputProvider provider;
        private bool throttleHeld, throttleCentred, lostInFlight, tilted;
        private float cameraHeld, cameraTilt, steadySeconds;

        // Set by the aircraft: true while the middle of the throttle stick means "keep the height".
        public bool ThrottleCentred {
            get { return throttleCentred; }
            set { throttleCentred = value; provider.SetThrottleCentred(value); }
        }
        // Which keys move the left stick: W A S D or the arrow keys. The others move the right stick.
        public bool WasdIsLeftStick { get; private set; }
        public bool UsesKeyboard { get { return provider is KeyboardInputProvider; } }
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
            if (BluetoothProvider != null) UseCameraButton(ref value);
            else CameraPressed = UsesKeyboard && UnityEngine.Input.GetKeyDown(KeyCode.C);
            Channels = value;
            if (BluetoothProvider != null) WatchSignal();
        }

        // A short press changes the view. While the button is held, the right stick tilts the camera instead of moving the aircraft.
        private void UseCameraButton(ref SimulatorChannels value)
        {
            CameraPressed = false;
            if (value.camera > 0.7f) {
                cameraHeld += Time.unscaledDeltaTime;
                if (cameraHeld < LongPress) { value.cameraTilt = cameraTilt; return; }
                tilted = true;
                cameraTilt = Mathf.Clamp(cameraTilt - value.pitch * Time.unscaledDeltaTime * TiltPerSecond, -1f, 1f);
                value.pitch = value.roll = 0f;
            } else {
                CameraPressed = cameraHeld > 0f && !tilted;
                cameraHeld = 0f; tilted = false;
            }
            value.cameraTilt = cameraTilt;
        }

        // ---- signal of the remote control ----

        private void WatchSignal()
        {
            SignalLost = !BluetoothProvider.HasSignal;
            if (SignalLost) {
                if (!AwaitingSafeResume) lostInFlight = InFlight;
                AwaitingSafeResume = true;
                steadySeconds = 0f;
            } else if (AwaitingSafeResume) {
                steadySeconds += Time.unscaledDeltaTime;
                if (SafeToResume && (!lostInFlight || steadySeconds > SteadySignal)) AwaitingSafeResume = false;
                else Channels = new SimulatorChannels();
            }
        }

        public bool ArmIsOn { get { return BluetoothProvider != null && BluetoothProvider.HasSignal && Checked().arm > 0.5f; } }
        public bool ThrottleIsHigh { get { return BluetoothProvider != null && BluetoothProvider.HasSignal && Checked().throttle > ThrottleRest; } }

        // On the ground ARM must be off and the throttle at rest, as on a real transmitter. A flight simply goes on.
        private bool SafeToResume { get { return BluetoothProvider.HasSignal && (lostInFlight || !ArmIsOn && !ThrottleIsHigh); } }

        private SimulatorChannels Checked() { return BluetoothProvider.calibration.Check(BluetoothProvider.raw); }

        // For the RESUME button. The flight also goes on by itself.
        public bool TryResume()
        {
            if (!AwaitingSafeResume || BluetoothProvider == null || !SafeToResume) return false;
            SignalLost = AwaitingSafeResume = false;
            return true;
        }

        // ---- choice of the controller ----

        public void SetProvider(IInputProvider nextProvider)
        {
            if (nextProvider == null) return;
            provider = nextProvider;
            provider.SetThrottleCentred(throttleCentred);
            BluetoothProvider = nextProvider as BluetoothInputProvider;
            ProviderName = BluetoothProvider != null ? "RC" :
                nextProvider is TouchInputProvider ? "Touch" : "Keyboard";
            cameraHeld = cameraTilt = 0f;
            CameraPressed = tilted = false;
            SignalLost = AwaitingSafeResume = BluetoothProvider != null;        // the check of the switches comes first
            lostInFlight = InFlight;
            Channels = new SimulatorChannels();
        }

        public void Restart()
        {
            provider.Restart();
            throttleHeld = true;
            cameraTilt = 0f;
            lostInFlight = InFlight = false;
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
    }
}
