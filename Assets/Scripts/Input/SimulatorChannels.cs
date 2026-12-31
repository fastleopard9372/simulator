using UnityEngine;

namespace UAVSimulator.InputSystem
{
    // Stick positions as on a real transmitter. Sticks run from -1 to 1, the throttle and the switches from 0 to 1.
    // pitch 1 = stick pushed forward (nose down), roll 1 = right, yaw 1 = turn right.
    public struct SimulatorChannels
    {
        public float roll, pitch, throttle, yaw;
        public float arm, mode, camera, auxiliary;      // the last two are the camera and the restart button
        public float lookRight, lookDown;               // turns the camera of the aircraft, in degrees for this frame
        public bool lookAhead;                          // turns it back to the front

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

        // The three functions below do nothing on a real controller, because it cannot be moved from here.

        // centred: the middle of the throttle stick means "keep the height", and the stick springs back to it.
        // Not centred: the stick stays where it was left, like an engine lever.
        void SetThrottleCentred(bool centred);
        void Restart();             // throttle and flight mode back to the start position
        void NextMode();
    }
}
