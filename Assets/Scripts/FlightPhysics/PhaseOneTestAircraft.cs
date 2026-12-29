using UnityEngine;
using UAVSimulator.InputSystem;

namespace UAVSimulator.FlightPhysics
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PhaseOneTestAircraft : MonoBehaviour
    {
        public ControllerInputManager inputManager;
        public float liftForce = 16f;
        public float horizontalForce = 5f;
        public float yawTorque = 3f;
        private Rigidbody body;
        private Vector3 initialPosition;
        private Quaternion initialRotation;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            initialPosition = transform.position;
            initialRotation = transform.rotation;
        }

        private void FixedUpdate()
        {
            if (inputManager == null) return;
            SimulatorChannels c = inputManager.Channels;
            body.AddForce(Vector3.up * c.throttle * liftForce, ForceMode.Force);
            body.AddRelativeForce(new Vector3(c.roll, 0f, c.pitch) * horizontalForce, ForceMode.Force);
            body.AddRelativeTorque(Vector3.up * c.yaw * yawTorque, ForceMode.Force);
            if (c.auxiliary > 0.5f) ResetAircraft();
        }

        public void ResetAircraft()
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = initialPosition;
            body.rotation = initialRotation;
        }
    }
}
