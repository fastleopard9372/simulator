using UnityEngine;

namespace UAVSimulator.InputSystem
{
    // Moves two pretend sticks with the keyboard. W A S D are the left stick and the arrow keys the right one,
    // like the hands on a remote control. Like real sticks they need a moment to reach the end
    // and spring back when the key is released.
    public sealed class KeyboardInputProvider : IInputProvider
    {
        private const float PushSeconds = 0.35f;        // from the middle to the end
        private const float ReturnSeconds = 0.15f;      // back to the middle
        private const float ThrottlePerSecond = 0.5f;   // speed of the engine lever

        private float roll, pitch, yaw, throttle, mode;
        private bool centred;

        public SimulatorChannels Read()
        {
            Vector2 left = new Vector2(Keys(KeyCode.A, KeyCode.D), Keys(KeyCode.S, KeyCode.W));
            Vector2 right = new Vector2(Keys(KeyCode.LeftArrow, KeyCode.RightArrow), Keys(KeyCode.DownArrow, KeyCode.UpArrow));
            left.x = Mathf.Clamp(left.x + Keys(KeyCode.Q, KeyCode.E), -1f, 1f);

            roll = Move(roll, right.x);
            pitch = Move(pitch, right.y);
            yaw = Move(yaw, left.x);
            if (centred) throttle = Move(throttle * 2f - 1f, left.y) * 0.5f + 0.5f;
            else throttle = Mathf.Clamp01(throttle + left.y * Time.deltaTime * ThrottlePerSecond);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha1)) mode = 0f;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha2)) mode = 0.6f;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha3)) mode = 1f;

            SimulatorChannels value = new SimulatorChannels();
            value.roll = roll; value.pitch = pitch; value.yaw = yaw; value.throttle = throttle;
            value.arm = 1f;
            value.mode = mode;
            float look = Time.deltaTime * ControllerInputManager.LookSpeed;
            value.lookRight = Keys(KeyCode.F, KeyCode.H) * look;
            value.lookDown = Keys(KeyCode.T, KeyCode.G) * look;
            value.lookAhead = UnityEngine.Input.GetKeyDown(KeyCode.V);
            value.auxiliary = UnityEngine.Input.GetKey(KeyCode.R) ? 1f : 0f;
            return value;
        }

        public void SetThrottleCentred(bool value) { centred = value; }
        public void Restart() { mode = 0f; throttle = centred ? 0.5f : 0f; }
        public void NextMode() { mode = mode < 0.4f ? 0.6f : mode < 0.8f ? 1f : 0f; }

        private static float Move(float stick, float target)
        {
            bool outwards = target != 0f && target * stick >= 0f;
            return Mathf.MoveTowards(stick, target, Time.deltaTime / (outwards ? PushSeconds : ReturnSeconds));
        }

        private static float Keys(KeyCode negative, KeyCode positive)
        {
            return (UnityEngine.Input.GetKey(positive) ? 1f : 0f) -
                (UnityEngine.Input.GetKey(negative) ? 1f : 0f);
        }
    }
}
