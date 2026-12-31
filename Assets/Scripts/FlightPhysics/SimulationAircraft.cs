using UnityEngine;
using UAVSimulator.InputSystem;
using UAVSimulator.Aircraft;
using UAVSimulator.EnvironmentSystem;

namespace UAVSimulator.FlightPhysics
{
    // What all aircraft share: battery, motors, wind, ground contact, crash and restart.
    // MultirotorSimulation, FixedWingSimulation and VtolSimulation add the flying.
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
        // Fell into a river or a lake.
        public bool InWater { get; private set; }
        // Metres between the lowest point of the aircraft and whatever is below it.
        public float GroundDistance { get; private set; }
        public Vector3 GroundPoint { get; private set; }
        public bool Grounded { get { return GroundDistance < 0.07f; } }
        // Speed of the last touch, along the surface normal, and how many touches there were. For sound and dust.
        public float LastImpact { get; private set; }
        public int Impacts { get; private set; }

        // Shown on the flight screen.
        public abstract string ModeName { get; }
        // False for aircraft that take off straight up.
        public virtual bool NeedsRunway { get { return false; } }
        // True while the middle of the throttle stick means "keep the height".
        public virtual bool HoldsHeight { get { return false; } }
        // Power from 0 to 1 of the propellers that lift, and of the one that pulls or pushes forward.
        public virtual float LiftPower { get { return 0f; } }
        public virtual float EnginePower { get { return 0f; } }
        // Power of the propeller at this place on the aircraft. upright: it lifts.
        public virtual float PropellerPower(Vector3 place, bool upright) { return upright ? LiftPower : EnginePower; }
        // Position of elevator (x), rudder (y) and ailerons (z), -1 to 1.
        public virtual Vector3 Surfaces {
            get { SimulatorChannels c = inputManager == null ? new SimulatorChannels() : inputManager.Channels; return new Vector3(c.pitch, c.yaw, c.roll); }
        }

        private const int WaterLayer = 4;               // "Water" in the list of layers of Unity
        protected Rigidbody body;
        private BoxCollider shape;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private float tippedSeconds, landedSeconds;
        private bool motorsOn, wasArmed;

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody>();
            shape = GetComponent<BoxCollider>();
            startPosition = body.position;
            startRotation = body.rotation;
            body.mass = profile == null ? 1.5f : Mathf.Max(0.1f, profile.mass);
            body.maxAngularVelocity = 12f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Battery01 = 1f;
        }

        protected virtual void FixedUpdate()
        {
            MeasureGround();
            CheckTippedOver();
            if (inputManager == null || profile == null) return;
            SimulatorChannels c = inputManager.Channels;
            if (c.auxiliary > 0.5f) { ResetAircraft(); return; }
            Mode = c.mode > 0.8f ? TrainingFlightMode.Manual :
                c.mode > 0.4f ? TrainingFlightMode.Stabilized : TrainingFlightMode.Training;
            inputManager.ThrottleCentred = HoldsHeight;
            inputManager.InFlight = !Grounded && !Crashed;
            if (Motor01 > 0f) Battery01 = Mathf.Max(0f, Battery01 - EnvironmentWeather.BatteryUse *
                Time.fixedDeltaTime * (0.25f + Motor01 * 0.75f) / Mathf.Max(1f, profile.batterySeconds));
            if (Crashed) { StopMotors(); return; }
            bool armed = inputManager.UsesKeyboard || c.arm > 0.5f;
            if (Battery01 <= 0f) { armed = false; c.throttle = 0f; }           // an aeroplane can still glide
            Fly(c, armed, body.velocity - WindSpeed());
        }

        // air: movement through the air in world directions, so it includes the wind.
        protected abstract void Fly(SimulatorChannels c, bool armed, Vector3 air);

        protected virtual void StopMotors() { Motor01 = 0f; motorsOn = false; }

        // Motors need time to change their speed.
        protected float Follow(float power, float target)
        {
            return Mathf.MoveTowards(power, Mathf.Clamp01(target), Time.fixedDeltaTime * Mathf.Max(0.1f, profile.motorResponse));
        }

        // Switches the motors of hovering aircraft like a real drone does: they start when the throttle is raised
        // or ARM is switched on, and stop after landing while the throttle stick is held down.
        protected bool MotorsOn(SimulatorChannels c, bool armed)
        {
            bool keyboard = inputManager.UsesKeyboard, flying = motorsOn && !Grounded;
            if (armed && (c.throttle > (HoldsHeight ? 0.6f : 0.05f) || !wasArmed && !keyboard)) motorsOn = true;
            // While the drone holds its height, switching ARM off in the air does not drop it.
            if (!armed && !(flying && HoldsHeight) || Battery01 <= 0f) motorsOn = false;
            wasArmed = armed;
            bool landed = Grounded && c.throttle < (HoldsHeight ? 0.25f : 0.02f);
            landedSeconds = landed ? landedSeconds + Time.fixedDeltaTime : 0f;
            if (landedSeconds > 0.7f) motorsOn = false;
            return motorsOn;
        }

        // Steady wind from the weather plus gusts, in m/s. It is weaker close to the ground. Wind 0 has no gusts.
        private Vector3 WindSpeed()
        {
            float time = Time.time, steady = EnvironmentWeather.Wind.magnitude;
            Vector3 gust = new Vector3(Mathf.PerlinNoise(time * 0.35f, 0.3f) - 0.5f, (Mathf.PerlinNoise(time * 0.5f, 7.1f) - 0.5f) * 0.4f,
                Mathf.PerlinNoise(3.7f, time * 0.31f) - 0.5f) * (1f + steady * 2.5f) * Mathf.Clamp01(steady * 5f);
            return (EnvironmentWeather.Wind * EnvironmentWeather.MetresPerSecond + gust) * profile.windStrength * 2.5f * Mathf.Clamp01(0.2f + GroundDistance / 8f);
        }

        private void MeasureGround()
        {
            RaycastHit hit;
            float lowest = shape == null ? 0f : body.position.y - shape.bounds.min.y;
            bool found = Physics.Raycast(body.position, Vector3.down, out hit, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            GroundDistance = found ? Mathf.Max(0f, hit.distance - lowest) : 200f;
            GroundPoint = found ? hit.point : body.position + Vector3.down * 200f;
        }

        private void CheckTippedOver()
        {
            bool tipped = transform.up.y < 0.5f && body.velocity.sqrMagnitude < 0.25f;
            tippedSeconds = tipped ? tippedSeconds + Time.fixedDeltaTime : 0f;
            TippedOver = tippedSeconds > 1.5f;
        }

        protected virtual void OnCollisionEnter(Collision collision)
        {
            float impactSpeed = 0f;
            ContactPoint[] contacts = collision.contacts;
            for (int i = 0; i < contacts.Length; i++)
                impactSpeed = Mathf.Max(impactSpeed,
                    Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contacts[i].normal)));
            LastImpact = impactSpeed;
            Impacts++;
            InWater |= collision.gameObject.layer == WaterLayer;
            if (profile != null && impactSpeed > profile.crashSpeed || InWater) {
                Crashed = true;
                StopMotors();
            }
        }

        public virtual void ResetAircraft()
        {
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = startPosition;
            body.rotation = startRotation;
            transform.position = startPosition;      // the camera and the map see the new place at once
            transform.rotation = startRotation;
            body.Sleep();
            Battery01 = 1f;
            StopMotors();
            Crashed = InWater = false;
            TippedOver = false;
            tippedSeconds = 0f;
            Impacts = 0;
            LastImpact = 0f;
        }

        public float Altitude { get { return body.position.y; } }
        public float Airspeed { get { return body.velocity.magnitude; } }
        // Height above the launch pad, as on a real remote control. Negative in a valley below it.
        public float Height { get { return body.position.y - startPosition.y; } }
        public Vector3 StartPosition { get { return startPosition; } }
    }
}
