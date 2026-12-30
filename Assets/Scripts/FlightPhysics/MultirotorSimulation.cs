using UnityEngine;
using UAVSimulator.InputSystem;
using UAVSimulator.Aircraft;

namespace UAVSimulator.FlightPhysics
{
    // Drone. Mode 1 holds place and height with GPS, mode 2 only levels itself and drifts, mode 3 has no help.
    public sealed class MultirotorSimulation : SimulationAircraft
    {
        private const float Idle = 0.12f;           // motor power while standing on the ground
        private const float SpinUpSeconds = 0.6f;
        private readonly HoverController pilot = new HoverController();
        private float runningSeconds;
        private Vector3 effort;

        public override bool HoldsHeight { get { return Mode != TrainingFlightMode.Manual; } }
        public override float LiftPower { get { return Motor01; } }
        public override string ModeName {
            get { return Mode == TrainingFlightMode.Training ? "GPS HOLD" : Mode == TrainingFlightMode.Stabilized ? "STABILIZED" : "MANUAL"; }
        }

        // Rear motors work harder to lean forward, left motors to lean right.
        public override float PropellerPower(Vector3 place, bool upright)
        {
            if (Motor01 <= 0f) return 0f;
            float extra = (-place.z * effort.x + place.x * effort.z) * 0.012f;
            return Mathf.Clamp(Motor01 + extra, 0.05f, 1f);
        }

        protected override void StopMotors() { base.StopMotors(); runningSeconds = 0f; effort = Vector3.zero; pilot.Reset(); }

        protected override void Fly(SimulatorChannels c, bool armed, Vector3 air)
        {
            Vector3 drag = -air * (0.12f + 0.055f * air.magnitude) * profile.dragCoefficient;
            body.AddForce(drag, ForceMode.Force);

            bool running = MotorsOn(c, armed);
            runningSeconds = running ? runningSeconds + Time.fixedDeltaTime : 0f;
            float power;
            if (Mode == TrainingFlightMode.Manual) {
                pilot.SteerManually(body, profile, c);
                power = c.throttle;
            } else {
                bool gps = Mode == TrainingFlightMode.Training;
                pilot.HoldHeight(body, profile, c.throttle, 0f, GroundDistance);
                pilot.Move(body, profile, new Vector2(c.roll, c.pitch), gps, profile.maxSpeed, gps ? profile.maxTilt : profile.maxTilt * 1.15f, drag);
                pilot.Steer(body, profile, pilot.Push, c.yaw, (body.velocity - air).magnitude);
                // Leaning takes lift away, so the motors add it again.
                power = pilot.Lift / Mathf.Max(0.5f, transform.up.y) / profile.maxThrust;
            }
            bool waits = Grounded && (runningSeconds < SpinUpSeconds || c.throttle < (HoldsHeight ? 0.55f : 0.05f));
            if (waits) pilot.Reset();
            Motor01 = Follow(Motor01, !running ? 0f : waits ? Idle : Mathf.Max(0.06f, power));

            float cushion = 1f + 0.12f * Mathf.Exp(-GroundDistance / 0.8f);        // air pressed against the ground carries a little
            body.AddRelativeForce(Vector3.up * Motor01 * profile.maxThrust * cushion, ForceMode.Force);
            effort = waits ? Vector3.zero : Vector3.ClampMagnitude(pilot.Turn, 45f) * Mathf.Clamp01(Motor01 / 0.2f);
            body.AddRelativeTorque(effort, ForceMode.Acceleration);
        }
    }
}
