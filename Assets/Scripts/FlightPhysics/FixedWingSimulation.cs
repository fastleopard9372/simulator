using UnityEngine;
using UAVSimulator.InputSystem;
using UAVSimulator.Aircraft;

namespace UAVSimulator.FlightPhysics
{
    public sealed class FixedWingSimulation : SimulationAircraft
    {
        protected override void ApplyFlight(SimulatorChannels c, bool armed)
        {
            body.AddRelativeForce(Vector3.forward * Motor01 * profile.maxThrust, ForceMode.Force);
            Vector3 air = transform.InverseTransformDirection(body.velocity);
            float forwardSpeed = Mathf.Max(0f, air.z);
            float stallFactor = Mathf.Clamp01((forwardSpeed - profile.stallSpeed * 0.5f) /
                Mathf.Max(1f, profile.stallSpeed * 0.5f));
            // Climbing lowers the angle at which air meets the wing and sinking raises it. This gives a steady
            // climb at full throttle instead of shooting upwards, and a softer descent.
            float wing = Mathf.Clamp(1f - profile.wingAngleEffect * air.y / Mathf.Max(1f, forwardSpeed), 0f, 1.4f);
            float lift = Mathf.Min(profile.maxLift, forwardSpeed * forwardSpeed * profile.liftCoefficient * wing) * stallFactor;
            body.AddRelativeForce(Vector3.up * lift, ForceMode.Force);
            body.AddRelativeForce(new Vector3(-air.x * profile.dragCoefficient * 4f,
                -air.y * profile.dragCoefficient * 2f,
                -air.z * Mathf.Abs(air.z) * profile.dragCoefficient), ForceMode.Force);
            float authority = Mathf.Clamp01(forwardSpeed / Mathf.Max(1f, profile.stallSpeed));
            float roll = c.roll;
            float pitch = c.pitch;
            if (Mode == TrainingFlightMode.Training) {
                roll *= 0.6f; pitch *= 0.6f;
            }
            body.AddRelativeTorque(new Vector3(-pitch * profile.pitchTorque,
                c.yaw * profile.yawTorque, -roll * profile.rollTorque) * authority, ForceMode.Force);
            if (Mode != TrainingFlightMode.Manual) {
                Vector3 localUp = transform.InverseTransformDirection(Vector3.up);
                body.AddRelativeTorque(new Vector3(0f, 0f, -localUp.x * profile.stabilityTorque), ForceMode.Force);
                body.AddTorque(-body.angularVelocity * profile.stabilityTorque * 0.2f, ForceMode.Force);
            }
        }
    }
}
