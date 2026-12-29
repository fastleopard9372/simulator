using UnityEngine;
using UAVSimulator.InputSystem;
using UAVSimulator.Aircraft;

namespace UAVSimulator.FlightPhysics
{
    public sealed class MultirotorSimulation : SimulationAircraft
    {
        protected override void ApplyFlight(SimulatorChannels c, bool armed)
        {
            body.AddRelativeForce(Vector3.up * Motor01 * profile.maxThrust, ForceMode.Force);
            Vector3 localVelocity = transform.InverseTransformDirection(body.velocity);
            body.AddRelativeForce(-localVelocity * profile.dragCoefficient, ForceMode.Force);
            float roll = c.roll;
            float pitch = c.pitch;
            if (Mode == TrainingFlightMode.Training) {
                roll *= 0.55f; pitch *= 0.55f;
            }
            if (Mode == TrainingFlightMode.Manual) {
                body.AddRelativeTorque(new Vector3(-pitch * profile.pitchTorque, c.yaw * profile.yawTorque,
                    -roll * profile.rollTorque), ForceMode.Force);
            } else {
                Vector3 localUp = transform.InverseTransformDirection(Vector3.up);
                body.AddRelativeTorque(new Vector3(
                    -pitch * profile.pitchTorque + localUp.z * profile.stabilityTorque,
                    c.yaw * profile.yawTorque,
                    -roll * profile.rollTorque - localUp.x * profile.stabilityTorque), ForceMode.Force);
                body.AddTorque(-body.angularVelocity * profile.stabilityTorque * 0.35f, ForceMode.Force);
            }
            if (Mode == TrainingFlightMode.Training && Mathf.Abs(roll) < 0.05f && Mathf.Abs(pitch) < 0.05f)
                body.AddForce(-new Vector3(body.velocity.x, 0f, body.velocity.z) * 0.7f, ForceMode.Force);
        }
    }
}
