using UnityEngine;

namespace UAVSimulator.InputSystem
{
    public struct SimulatorChannels
    {
        public float roll, pitch, throttle, yaw;
        public float arm, mode, camera, auxiliary;

        public float Get(int channel)
        {
            switch (channel) {
                case 0: return roll; case 1: return pitch; case 2: return throttle;
                case 3: return yaw; case 4: return arm; case 5: return mode;
                case 6: return camera; case 7: return auxiliary;
                default: return 0f;
            }
        }

        public void Set(int channel, float value)
        {
            switch (channel) {
                case 0: roll = value; break; case 1: pitch = value; break;
                case 2: throttle = value; break; case 3: yaw = value; break;
                case 4: arm = value; break; case 5: mode = value; break;
                case 6: camera = value; break; case 7: auxiliary = value; break;
            }
        }
    }

    public interface IInputProvider
    {
        SimulatorChannels Read();
        // Called on restart. A real controller cannot be moved from here, so it does nothing there.
        void ResetThrottle();
    }
}
