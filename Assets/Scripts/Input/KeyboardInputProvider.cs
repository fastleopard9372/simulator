using UnityEngine;

namespace UAVSimulator.InputSystem
{
    public sealed class KeyboardInputProvider : IInputProvider
    {
        private float throttle;
        private float mode;

        public SimulatorChannels Read()
        {
            SimulatorChannels value = new SimulatorChannels();
            value.roll = Axis(KeyCode.A, KeyCode.D);
            value.pitch = Axis(KeyCode.S, KeyCode.W);
            value.yaw = Axis(KeyCode.Q, KeyCode.E);
            throttle = Mathf.Clamp01(throttle + Axis(KeyCode.DownArrow, KeyCode.UpArrow) * Time.deltaTime * 0.5f);
            value.throttle = throttle;
            value.arm = UnityEngine.Input.GetKey(KeyCode.Space) ? 1f : 0f;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha1)) mode = 0f;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha2)) mode = 0.6f;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha3)) mode = 1f;
            value.mode = mode;
            value.camera = Axis(KeyCode.LeftArrow, KeyCode.RightArrow);
            value.auxiliary = UnityEngine.Input.GetKey(KeyCode.R) ? 1f : 0f;
            return value;
        }

        public void ResetThrottle() { throttle = 0f; }

        private static float Axis(KeyCode negative, KeyCode positive)
        {
            return (UnityEngine.Input.GetKey(positive) ? 1f : 0f) -
                (UnityEngine.Input.GetKey(negative) ? 1f : 0f);
        }
    }
}
