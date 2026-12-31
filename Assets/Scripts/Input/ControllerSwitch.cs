using System;
using UAVSimulator.Core;

namespace UAVSimulator.InputSystem
{
    // RC is the real remote control of the finished product. Keyboard and Touch are only for testing.
    public enum ControllerType { Rc, Keyboard, Touch }

    // Connects the controller that is chosen with CONTROLLER in the settings file. Nothing else can fly the aircraft.
    public sealed class ControllerSwitch : IDisposable
    {
        public static ControllerType Wanted { get { return SimulatorConfig.Choice("CONTROLLER", ControllerType.Rc); } }

        public ControllerType Selected { get; private set; }
        public RcLink Rc { get; private set; }
        private readonly ControllerInputManager input;
        private readonly TouchInputProvider touch;

        public ControllerSwitch(ControllerInputManager input, VirtualStick left, VirtualStick right)
        {
            this.input = input;
            CalibrationProfile calibration = new CalibrationProfile();
            calibration.Load();
            touch = new TouchInputProvider(left, right, calibration);
        }

        public bool UsesTouch { get { return Selected == ControllerType.Touch; } }
        public bool TouchArmed { get { return touch.armed; } }
        public void ToggleTouchArm() { touch.armed = !touch.armed; }

        public void Select(ControllerType type)
        {
            Selected = type;
            if (type == ControllerType.Rc) {
                Rc = RcLink.Open();
                input.SetProvider(Rc.Provider);
                return;
            }
            RcLink.Close(); Rc = null;
            if (type == ControllerType.Touch) input.SetProvider(touch); else input.UseKeyboard();
        }

        // How to raise the throttle with the active controller. A sentence that can be continued.
        public string ThrottleHelp {
            get {
                if (Selected == ControllerType.Keyboard) return input.WasdIsLeftStick ? "Hold W" : "Hold UP ARROW";
                if (Selected == ControllerType.Rc) return (input.Channels.arm > 0.5f ? "Push" : "Switch ARM on and push") + " the throttle stick up";
                return (touch.armed ? "Push the " : "Press ARM, then push the ") + (touch.Layout == 2 ? "left" : "right") + " stick up";
            }
        }

        // Stick layout 1 or 2. Changing it returns the throttle stick to its lowest position.
        public void SetTouchLayout(int layout) { if (touch.Layout != layout) touch.SetLayout(layout); }

        // The connection to the remote control stays open for the menu and the next flight.
        public void Dispose() { Rc = null; }
    }
}
