using UnityEngine;
using UAVSimulator.Aircraft;
using UAVSimulator.InputSystem;

namespace UAVSimulator.FlightPhysics
{
    // Wing, tail and wheels of an aeroplane, with the help a real autopilot gives in modes 1 and 2.
    public sealed class WingFlight
    {
        private const float StallAngle = 0.28f;             // radians between wing and air flow
        private const float LevelThrottle = 0.5f;           // keeps the height in mode 1; more climbs, less sinks

        public float Lift { get; private set; }             // newtons
        public float Speed { get; private set; }            // forward speed through the air, m/s
        public bool Stalled { get; private set; }
        public Vector3 Turn { get; private set; }           // wanted turning acceleration around the aircraft's own axes
        public Vector3 Surfaces { get; private set; }       // elevator, rudder and ailerons, -1 to 1
        private float attack, slip, flaps;

        // Lift, drag and side force. air is the movement through the air in world directions.
        public void AddForces(Rigidbody body, FlightProfile p, Vector3 air)
        {
            Transform craft = body.transform;
            Vector3 flow = craft.InverseTransformDirection(air);
            float speed = air.magnitude;
            Speed = Mathf.Max(0f, flow.z);
            attack = Mathf.Atan2(-flow.y, Mathf.Max(3f, Speed));
            slip = Mathf.Atan2(flow.x, Mathf.Max(3f, Speed));

            // Flaps come out by themselves at low speed, so the aeroplane flies level when slow and when fast.
            flaps = 1f - Mathf.InverseLerp(p.TakeoffSpeed * 1.05f, p.TakeoffSpeed * 1.6f, Speed);
            // Lift grows with the angle between wing and air flow and breaks down when it gets too large.
            float wing = Mathf.Clamp(Mathf.Lerp(0.45f, 1f, flaps) + p.wingAngleEffect * attack, -0.6f, 1.9f);
            Stalled = attack > StallAngle && speed > 3f;
            if (Stalled) wing *= Mathf.Lerp(1f, 0.4f, (attack - StallAngle) / 0.25f);
            float slow = Mathf.Clamp01((Speed - p.stallSpeed * 0.5f) / Mathf.Max(1f, p.stallSpeed * 0.5f));
            Lift = Mathf.Min(p.maxLift, Speed * Speed * p.liftCoefficient * wing) * slow;

            Vector3 up = speed > 1f ? Vector3.Cross(air, craft.right).normalized : craft.up;
            float drag = p.dragCoefficient * speed * (0.8f + 0.2f * wing * wing + (Stalled ? 1f : 0f));
            body.AddForce(up * Lift - air * drag - craft.right * slip * Speed * Speed * p.liftCoefficient * 0.8f, ForceMode.Force);
        }

        public void Steer(Rigidbody body, FlightProfile p, SimulatorChannels c, TrainingFlightMode mode, bool grounded, float groundDistance)
        {
            Transform craft = body.transform;
            Vector3 turning = craft.InverseTransformDirection(body.angularVelocity);
            float gravity = -Physics.gravity.y, speed = Mathf.Max(4f, Speed);
            float nose = Mathf.Asin(Mathf.Clamp(craft.forward.y, -1f, 1f)), bank = Mathf.Atan2(-craft.right.y, craft.up.y);
            float pitch = HoverController.Stick(c.pitch), roll = HoverController.Stick(c.roll), yaw = HoverController.Stick(c.yaw);
            Vector3 sticks = new Vector3(pitch, yaw, roll);
            if (grounded) { Roll(body, p, c, yaw, turning); Surfaces = sticks; return; }

            // Angle to the air flow that carries the weight at this speed.
            float carrying = p.Weight / Mathf.Max(1f, Speed * Speed * p.liftCoefficient * Mathf.Max(0.4f, Mathf.Cos(bank)));
            float carryAngle = Mathf.Clamp((carrying - Mathf.Lerp(0.45f, 1f, flaps)) / Mathf.Max(1f, p.wingAngleEffect), -0.12f, 0.2f);
            Vector3 wanted;                                 // turning speed; nose down, right and left wing down count as positive
            if (mode == TrainingFlightMode.Manual) {
                wanted = new Vector3(pitch * 1.5f, yaw * 0.6f, -roll * 2.4f);
            } else {
                float climbAngle;
                if (mode == TrainingFlightMode.Training) {
                    // The stick sets climbing or sinking. In the middle the aeroplane keeps its height.
                    float power = (c.throttle - LevelThrottle) / LevelThrottle;
                    float climb = -pitch * p.climbSpeed * 1.5f + power * p.climbSpeed * 0.75f;
                    climb = Mathf.Max(climb, -0.5f - groundDistance * 0.6f);                       // rounds out before touching down
                    climbAngle = Mathf.Asin(Mathf.Clamp(climb / speed, -0.5f, 0.5f)) + Mathf.Clamp((climb - body.velocity.y) * 0.03f, -0.15f, 0.15f);
                } else climbAngle = -pitch * 0.55f;
                float slowest = p.TakeoffSpeed * 0.75f;
                float wantedNose = Mathf.Clamp(climbAngle + carryAngle, -0.5f, 0.5f);
                // Too slow: the nose goes down to get speed back.
                wantedNose = Mathf.Lerp(-0.15f, wantedNose, Mathf.InverseLerp(slowest, slowest * 1.15f, Speed));
                float limit = p.maxBank * (mode == TrainingFlightMode.Training ? 1f : 1.3f) * Mathf.Deg2Rad;
                float turn = gravity * Mathf.Sin(bank) / speed;                                      // a banked aeroplane flies a curve
                wanted = new Vector3(-(wantedNose - nose) * 2.5f - turn * Mathf.Tan(Mathf.Clamp(bank, -1.1f, 1.1f)), turn + yaw * 0.3f,
                    Mathf.Clamp(-(roll * limit - bank) * 2.6f, -1.6f, 1.6f));
            }

            // Control surfaces work only in moving air.
            float strength = Mathf.Clamp(Speed * Speed / (p.TakeoffSpeed * p.TakeoffSpeed), 0f, 1.3f);
            Vector3 effort = wanted - turning;
            Vector3 push = Vector3.Scale(effort, new Vector3(p.pitchTorque * 3f, p.yawTorque * 3f, p.rollTorque * 3.2f));
            // The tail turns the nose into the air flow.
            push.x += (attack - carryAngle) * 7f;
            push.y += slip * 9f;
            float time = Time.time;
            push += new Vector3(Mathf.PerlinNoise(time * 1.1f, 5f) - 0.5f, 0f, Mathf.PerlinNoise(4f, time * 0.9f) - 0.5f) * (0.8f + (body.velocity.magnitude < 1f ? 0f : 0.4f));
            if (Stalled) push += new Vector3(2.5f, 0f, (Mathf.PerlinNoise(time * 0.7f, 9f) - 0.5f) * 8f);
            Turn = push * strength;
            Vector3 moving = new Vector3(effort.x, effort.y, -effort.z) * 0.8f;                      // what the autopilot does with the surfaces
            Surfaces = Vector3.ClampMagnitude(Vector3.Lerp(sticks, moving, mode == TrainingFlightMode.Manual ? 0.15f : 0.45f), 1f);
        }

        // On the wheels: no sliding sideways, steering with the nose wheel, brakes with the throttle closed.
        private void Roll(Rigidbody body, FlightProfile p, SimulatorChannels c, float yaw, Vector3 turning)
        {
            Vector3 speed = body.transform.InverseTransformDirection(body.velocity);
            float brake = c.throttle < 0.04f ? Mathf.Clamp(speed.z * 3f, -2.2f, 2.2f) : 0f;
            body.AddRelativeForce(new Vector3(-speed.x * 5f, 0f, -brake), ForceMode.Acceleration);
            float steer = yaw * Mathf.Clamp(speed.z * 0.3f, -0.8f, 0.8f) * Mathf.Clamp01(1.4f - speed.z / p.TakeoffSpeed);
            Turn = new Vector3(-turning.x * 2f, (steer - turning.y) * 6f, -turning.z * 2f);
        }
    }
}
