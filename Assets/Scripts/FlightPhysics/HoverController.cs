using UnityEngine;
using UAVSimulator.Aircraft;
using UAVSimulator.InputSystem;

namespace UAVSimulator.FlightPhysics
{
    // The flight controller of a real drone. It turns stick positions into lean and lift.
    // With the sticks released it brakes, stays in its place and keeps its height, also in wind.
    public sealed class HoverController
    {
        public float Lift { get; private set; }             // wanted from the propellers, in newtons
        public Vector3 Turn { get; private set; }           // wanted turning acceleration around the aircraft's own axes
        public Vector3 Push { get; private set; }           // wanted sideways acceleration in world directions
        private Vector3 place;
        private float height;
        private bool holdsPlace, holdsHeight;

        public void Reset() { holdsPlace = holdsHeight = false; Push = Vector3.zero; }

        // Small dead zone in the middle and gentle steering around it.
        public static float Stick(float value)
        {
            float size = Mathf.Clamp01((Mathf.Abs(value) - 0.05f) / 0.95f);
            return Mathf.Sign(value) * size * (0.65f + 0.35f * size * size);
        }

        // Height: the throttle stick sets the climbing speed and its middle keeps the height.
        // otherLift is what a wing already carries, in newtons.
        public void HoldHeight(Rigidbody body, FlightProfile p, float throttle, float otherLift, float groundDistance)
        {
            float stick = Stick(throttle * 2f - 1f), climb;
            if (stick != 0f) {
                holdsHeight = false;
                // Slows down before touching the ground, as real drones do.
                climb = stick > 0f ? stick * p.climbSpeed : stick * Mathf.Min(p.sinkSpeed, 0.6f + groundDistance * 0.7f);
            } else {
                if (!holdsHeight) { height = body.position.y + body.velocity.y * 0.5f; holdsHeight = true; }
                climb = Mathf.Clamp((height - body.position.y) * 1.4f, -1.5f, 1.5f);
            }
            float up = Mathf.Clamp((climb - body.velocity.y) * 3f, -5f, 4.5f) - Physics.gravity.y;
            Lift = Mathf.Max(0f, up * p.mass - otherLift);
        }

        // Place and speed. holdPlace: the sticks set the speed (GPS). Otherwise they set the lean, and the drone drifts.
        public void Move(Rigidbody body, FlightProfile p, Vector2 sticks, bool holdPlace, float maxSpeed, float maxTilt, Vector3 airDrag)
        {
            Quaternion heading = Quaternion.LookRotation(Flat(body.transform.forward), Vector3.up);
            Vector3 stick = heading * new Vector3(Stick(sticks.x), 0f, Stick(sticks.y));
            Vector3 speed = Vector3.ProjectOnPlane(body.velocity, Vector3.up), push;
            float limit = -Physics.gravity.y * Mathf.Tan(maxTilt * Mathf.Deg2Rad);
            if (!holdPlace) {
                holdsPlace = false;
                push = stick * limit;
            } else {
                Vector3 wanted = stick * maxSpeed;
                if (stick != Vector3.zero) holdsPlace = false;
                else {
                    if (!holdsPlace && speed.magnitude < 0.6f) { place = body.position + speed * 0.5f; holdsPlace = true; }
                    if (holdsPlace) wanted = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(place - body.position, Vector3.up) * 0.8f, 2f);
                }
                push = (wanted - speed) * 2f - Vector3.ProjectOnPlane(airDrag, Vector3.up) * 0.9f / p.mass;       // leans into the wind
            }
            // The lean changes smoothly, because a real aircraft has weight.
            Push = Vector3.MoveTowards(Push, Vector3.ClampMagnitude(push, limit), Time.fixedDeltaTime * 20f);
        }

        // Leans the aircraft until its lift also gives this sideways push.
        public void Steer(Rigidbody body, FlightProfile p, Vector3 push, float yaw, float wind)
        {
            Transform craft = body.transform;
            Vector3 up = (push - Physics.gravity).normalized;
            Vector3 lean = craft.InverseTransformDirection(Vector3.Cross(craft.up, up));
            Vector3 turning = craft.InverseTransformDirection(body.angularVelocity);
            float stiffness = p.stabilityTorque * 14f, damping = 1.8f * Mathf.Sqrt(stiffness), time = Time.time;
            // Small corrections that never stop, stronger in wind.
            float wobble = 1.5f + wind * 0.5f;
            Turn = new Vector3(
                (lean.x * stiffness - turning.x * damping) * p.pitchTorque / 3f + (Mathf.PerlinNoise(time * 2.3f, 1f) - 0.5f) * wobble,
                (Stick(yaw) * p.turnRate * Mathf.Deg2Rad - turning.y) * p.yawTorque * 2f,
                (lean.z * stiffness - turning.z * damping) * p.rollTorque / 3f + (Mathf.PerlinNoise(2f, time * 2.1f) - 0.5f) * wobble);
        }

        // Without any help: the sticks set how fast the drone rolls over, and it stays the way it is left.
        public void SteerManually(Rigidbody body, FlightProfile p, SimulatorChannels c)
        {
            Reset();
            Vector3 turning = body.transform.InverseTransformDirection(body.angularVelocity);
            Vector3 wanted = new Vector3(Stick(c.pitch) * p.pitchTorque * 1.3f, Stick(c.yaw) * p.turnRate * 1.3f * Mathf.Deg2Rad,
                -Stick(c.roll) * p.rollTorque * 1.3f);
            Turn = Vector3.Scale(wanted - turning, new Vector3(12f, p.yawTorque * 2.5f, 12f));
        }

        private static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude < 0.0001f ? Vector3.forward : direction.normalized;
        }
    }
}
