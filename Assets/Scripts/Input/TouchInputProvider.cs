using UnityEngine;

namespace UAVSimulator.InputSystem
{
    public sealed class TouchInputProvider : IInputProvider
    {
        private readonly VirtualStick left;
        private readonly VirtualStick right;
        private readonly LookArea look;
        private readonly CalibrationProfile calibration;
        private bool centred;
        private float mode;
        public bool armed;
        public int Layout { get { return calibration.layout; } }

        public TouchInputProvider(VirtualStick left, VirtualStick right, CalibrationProfile calibration)
        {
            this.left = left;
            this.right = right;
            look = LookArea.Behind(left.transform.parent);
            this.calibration = calibration;
            SetLayout(calibration.layout);
        }

        // 2: throttle on the left stick. 1: throttle on the right stick.
        public void SetLayout(int layout)
        {
            calibration.layout = layout == 1 ? 1 : 2;
            left.SetThrottle(calibration.layout == 2, centred);
            right.SetThrottle(calibration.layout == 1, centred);
        }

        public void SetThrottleCentred(bool value)
        {
            if (centred == value) return;
            centred = value;
            left.SetCentred(value);
            right.SetCentred(value);
        }

        public void Restart() { mode = 0f; SetLayout(calibration.layout); }
        public void NextMode() { mode = mode < 0.4f ? 0.6f : mode < 0.8f ? 1f : 0f; }

        public SimulatorChannels Read()
        {
            SimulatorChannels c = new SimulatorChannels();
            c.roll = right.Value.x;
            c.yaw = left.Value.x;
            c.pitch = calibration.layout == 1 ? left.Value.y : right.Value.y;
            c.throttle = Mathf.Clamp01((calibration.layout == 1 ? right.Value.y : left.Value.y) * 0.5f + 0.5f);
            c.arm = armed ? 1f : 0f;
            c.mode = mode;
            look.Take(ref c);
            return c;
        }
    }
}
