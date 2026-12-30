using UnityEngine;
using UAVSimulator.InputSystem;
using UAVSimulator.Aircraft;
using UAVSimulator.EnvironmentSystem;

namespace UAVSimulator.FlightPhysics
{
    [RequireComponent(typeof(Rigidbody))]
    public abstract class SimulationAircraft : MonoBehaviour
    {
        public ControllerInputManager inputManager;
        public FlightProfile profile;
        public bool Crashed { get; private set; }
        public float Battery01 { get; private set; }
        public float Motor01 { get; protected set; }
        public TrainingFlightMode Mode { get; private set; }
        // Lying still on its side or upside down, so it cannot take off again.
        public bool TippedOver { get; private set; }
        // Below the ground, which happens after flying past the edge of the scene.
        public bool OutsideScene { get { return body.position.y < startPosition.y - 5f; } }
        protected Rigidbody body;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private float tippedSeconds;

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody>();
            startPosition = body.position;
            startRotation = body.rotation;
            body.mass = profile == null ? 1.5f : Mathf.Max(0.1f, profile.mass);
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Battery01 = 1f;
        }

        protected virtual void FixedUpdate()
        {
            CheckTippedOver();
            if (inputManager == null || profile == null) return;
            SimulatorChannels c = inputManager.Channels;
            if (c.auxiliary > 0.5f) { ResetAircraft(); return; }
            Mode = c.mode > 0.8f ? TrainingFlightMode.Manual :
                c.mode > 0.4f ? TrainingFlightMode.Stabilized : TrainingFlightMode.Training;
            bool armed = inputManager.ProviderName == "Keyboard" || c.arm > 0.5f;
            float targetMotor = armed && !Crashed && Battery01 > 0f ? Mathf.Clamp01(c.throttle) : 0f;
            Motor01 = Mathf.MoveTowards(Motor01, targetMotor,
                Time.fixedDeltaTime * Mathf.Max(0.1f, profile.motorResponse));
            if (Motor01 > 0f) Battery01 = Mathf.Max(0f, Battery01 -
                Time.fixedDeltaTime * (0.25f + Motor01 * 0.75f) / Mathf.Max(1f, profile.batterySeconds));
            if (Crashed || Battery01 <= 0f) return;
            ApplyFlight(c, armed);
            float wind = profile.windStrength;
            Vector3 disturbance = new Vector3(
                Mathf.PerlinNoise(Time.time * 0.18f, 0f) * 2f - 1f, 0f,
                Mathf.PerlinNoise(0f, Time.time * 0.15f) * 2f - 1f);
            body.AddForce((disturbance + EnvironmentWeather.Wind) * wind, ForceMode.Force);
        }

        private void CheckTippedOver()
        {
            bool tipped = transform.up.y < 0.5f && body.velocity.sqrMagnitude < 0.25f;
            tippedSeconds = tipped ? tippedSeconds + Time.fixedDeltaTime : 0f;
            TippedOver = tippedSeconds > 1.5f;
        }

        protected abstract void ApplyFlight(SimulatorChannels channels, bool armed);

        protected virtual void OnCollisionEnter(Collision collision)
        {
            float impactSpeed = 0f;
            ContactPoint[] contacts = collision.contacts;
            for (int i = 0; i < contacts.Length; i++)
                impactSpeed = Mathf.Max(impactSpeed,
                    Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contacts[i].normal)));
            if (profile != null && impactSpeed > profile.crashSpeed) {
                Crashed = true;
                Motor01 = 0f;
            }
        }

        public void ResetAircraft()
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = startPosition;
            body.rotation = startRotation;
            transform.position = startPosition;      // the camera and the map see the new place at once
            transform.rotation = startRotation;
            body.Sleep();
            Battery01 = 1f;
            Motor01 = 0f;
            Crashed = false;
            TippedOver = false;
            tippedSeconds = 0f;
        }

        public float Altitude { get { return Mathf.Max(0f, body.position.y); } }
        public float Airspeed { get { return body.velocity.magnitude; } }
        // Height above the launch pad.
        public float Height { get { return Mathf.Max(0f, body.position.y - startPosition.y); } }
        public Vector3 StartPosition { get { return startPosition; } }
    }
}
