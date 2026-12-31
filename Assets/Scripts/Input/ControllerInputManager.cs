using UnityEngine;
using UAVSimulator.Core;

namespace UAVSimulator.InputSystem
{
    // Gives the stick positions of the chosen controller to the aircraft, the camera and the screen.
    public sealed class ControllerInputManager : MonoBehaviour
    {
        private const float LongPress = 0.3f;           // seconds; then the CAMERA button is used for turning the camera
        public const float LookSpeed = 60f;             // degrees per second with the stick at its end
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
        // Set by the camera: where the camera under the aircraft looks, in degrees to the right and down from its usual direction.
        public Vector2 CameraLook { get; set; }
        private IInputProvider provider;
        private bool throttleHeld, throttleCentred, lostInFlight, turned;
        private float cameraHeld, steadySeconds;

        // Set by the aircraft: true while the middle of the throttle stick means "keep the height".
        public bool ThrottleCentred {
            get { return throttleCentred; }
            set { throttleCentred = value; provider.SetThrottleCentred(value); }
        }
        public bool UsesKeyboard { get { return provider is KeyboardInputProvider; } }
        // Where the throttle stick rests, with a little room for a stick that does not return exactly.
        private float ThrottleRest { get { return throttleCentred ? 0.56f : 0.06f; } }

        // FLIGHT_MODE in the settings file: 1, 2 or 3 = always this mode. 0 = the pilot chooses it with the controller.
        public static int FixedMode { get { int mode = Mathf.RoundToInt(SimulatorConfig.Number("FLIGHT_MODE", 0f)); return mode >= 1 && mode <= 3 ? mode : 0; } }

        private void Awake()
        {
            provider = new KeyboardInputProvider();
            ProviderName = "Keyboard";
        }

        private void Update()
        {
            SimulatorChannels value = provider.Read();
            if (FixedMode > 0) value.mode = (FixedMode - 1) * 0.5f;
            // After a restart the motors wait until the throttle stick has been back in its resting place.
            if (value.throttle < ThrottleRest) throttleHeld = false;
            if (throttleHeld) value.throttle = throttleCentred ? 0.5f : 0f;
            if (BluetoothProvider != null) UseCameraButton(ref value);
            else CameraPressed = UsesKeyboard && UnityEngine.Input.GetKeyDown(KeyCode.C);
            Channels = value;
            if (BluetoothProvider != null) WatchSignal();
        }

        // A short press changes the view. While the button is held, the right stick turns the camera instead of moving the aircraft.
        private void UseCameraButton(ref SimulatorChannels value)
        {
            CameraPressed = false;
            if (value.camera > 0.7f) {
                cameraHeld += Time.unscaledDeltaTime;
                if (cameraHeld < LongPress) return;
                turned = true;
                value.lookRight = value.roll * Time.deltaTime * LookSpeed;
                value.lookDown = -value.pitch * Time.deltaTime * LookSpeed;
                value.pitch = value.roll = 0f;
            } else {
                CameraPressed = cameraHeld > 0f && !turned;
                cameraHeld = 0f; turned = false;
            }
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
            cameraHeld = 0f;
            CameraPressed = turned = false;
            SignalLost = AwaitingSafeResume = BluetoothProvider != null;        // the check of the switches comes first
            lostInFlight = InFlight;
            Channels = new SimulatorChannels();
        }

        public void Restart()
        {
            provider.Restart();
            throttleHeld = true;
            lostInFlight = InFlight = false;
        }

        public void NextMode() { provider.NextMode(); }

        public void UseKeyboard() { SetProvider(new KeyboardInputProvider()); }
    }
}
