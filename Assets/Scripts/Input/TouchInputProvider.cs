using UnityEngine;

namespace UAVSimulator.InputSystem
{
    public sealed class TouchInputProvider : IInputProvider
    {
        private readonly VirtualStick left;
        private readonly VirtualStick right;
        private readonly CalibrationProfile calibration;
        public bool armed;
        public int Layout { get { return calibration.layout; } }

        public TouchInputProvider(VirtualStick left, VirtualStick right, CalibrationProfile calibration)
        {
            this.left = left;
            this.right = right;
            this.calibration = calibration;
            SetLayout(calibration.layout);
        }
        public void SetLayout(int mode)
        {
            calibration.layout = mode == 1 ? 1 : 2;
            left.SetThrottle(calibration.layout == 2);
            right.SetThrottle(calibration.layout == 1);
        }
        public void ResetThrottle() { SetLayout(calibration.layout); }

        public SimulatorChannels Read()
        {
            SimulatorChannels c = new SimulatorChannels();
            c.roll = right.Value.x;
            c.yaw = left.Value.x;
            c.pitch = calibration.layout == 1 ? left.Value.y : right.Value.y;
            c.throttle = Mathf.Clamp01((calibration.layout == 1 ? right.Value.y : left.Value.y) * 0.5f + 0.5f);
            c.arm = armed ? 1f : 0f;
            return c;
        }
    }
}
