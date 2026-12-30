using UnityEngine;

namespace UAVSimulator.InputSystem
{
    // Moves two pretend sticks with the keyboard. Like real ones they need a moment to reach the end
    // and spring back when the key is released.
    public sealed class KeyboardInputProvider : IInputProvider
    {
        private const float PushSeconds = 0.35f;        // from the middle to the end
        private const float ReturnSeconds = 0.15f;      // back to the middle
        private const float ThrottlePerSecond = 0.5f;   // speed of the engine lever
        private const float TiltPerSecond = 0.7f;       // speed of the camera wheel

        // false: arrow keys are the left stick and W A S D the right stick. true: the other way round, as the hands on a transmitter.
        public bool wasdIsLeftStick;
        private float roll, pitch, yaw, throttle, mode, cameraTilt;
        private bool centred;

        public SimulatorChannels Read()
        {
            Vector2 letters = new Vector2(Keys(KeyCode.A, KeyCode.D), Keys(KeyCode.S, KeyCode.W));
            Vector2 arrows = new Vector2(Keys(KeyCode.LeftArrow, KeyCode.RightArrow), Keys(KeyCode.DownArrow, KeyCode.UpArrow));
            Vector2 left = wasdIsLeftStick ? letters : arrows, right = wasdIsLeftStick ? arrows : letters;
            left.x = Mathf.Clamp(left.x + Keys(KeyCode.Q, KeyCode.E), -1f, 1f);

            roll = Move(roll, right.x);
            pitch = Move(pitch, right.y);
            yaw = Move(yaw, left.x);
            if (centred) throttle = Move(throttle * 2f - 1f, left.y) * 0.5f + 0.5f;
            else throttle = Mathf.Clamp01(throttle + left.y * Time.deltaTime * ThrottlePerSecond);
            cameraTilt = Mathf.Clamp(cameraTilt + Keys(KeyCode.T, KeyCode.G) * Time.deltaTime * TiltPerSecond, -1f, 1f);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha1)) mode = 0f;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha2)) mode = 0.6f;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha3)) mode = 1f;

            SimulatorChannels value = new SimulatorChannels();
            value.roll = roll; value.pitch = pitch; value.yaw = yaw; value.throttle = throttle;
            value.arm = 1f;
            value.mode = mode;
            value.cameraTilt = cameraTilt;
            value.auxiliary = UnityEngine.Input.GetKey(KeyCode.R) ? 1f : 0f;
            return value;
        }

        public void SetThrottleCentred(bool value) { centred = value; }
        public void Restart() { mode = cameraTilt = 0f; throttle = centred ? 0.5f : 0f; }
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
