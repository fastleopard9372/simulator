using UnityEngine;
using UAVSimulator.InputSystem;
using UAVSimulator.Aircraft;

namespace UAVSimulator.FlightPhysics
{
    // Takes off and lands like a drone and flies fast like an aeroplane.
    // Mode 1 hovers with the four lift propellers. Mode 2 speeds up with the rear propeller until the wing carries
    // the weight and the lift propellers stop; the autopilot then helps as in mode 1 of an aeroplane.
    // Mode 3 is forward flight without that help.
    public sealed class VtolSimulation : SimulationAircraft
    {
        private const float Idle = 0.12f;
        private const float SpinUpSeconds = 0.8f;
        private const float HoverTilt = 11f;                // degrees; the rear propeller does most of the pushing
        private readonly HoverController pilot = new HoverController();
        private readonly WingFlight wing = new WingFlight();
        private float liftPower, enginePower, runningSeconds;
        private Vector3 effort;

        public override bool HoldsHeight { get { return Mode == TrainingFlightMode.Training; } }
        public override float LiftPower { get { return liftPower; } }
        public override float EnginePower { get { return enginePower; } }
        public override Vector3 Surfaces { get { return wing.Surfaces; } }
        // 0 = the lift propellers carry and steer, 1 = the wing does.
        public float WingShare { get; private set; }

        public override string ModeName {
            get {
                if (HoldsHeight) return WingShare > 0.3f ? "SLOWING DOWN" : "HOVER";
                if (WingShare < 0.9f && !Grounded) return "SPEEDING UP";
                return Mode == TrainingFlightMode.Stabilized ? "FORWARD FLIGHT" : "MANUAL";
            }
        }

        public override float PropellerPower(Vector3 place, bool upright)
        {
            if (!upright) return enginePower;
            if (liftPower <= 0f) return 0f;
            return Mathf.Clamp(liftPower + (-place.z * effort.x + place.x * effort.z) * 0.012f, 0.05f, 1f);
        }

        protected override void StopMotors()
        {
            base.StopMotors();
            liftPower = enginePower = runningSeconds = 0f; effort = Vector3.zero; pilot.Reset();
        }

        protected override void Fly(SimulatorChannels c, bool armed, Vector3 air)
        {
            bool hover = HoldsHeight, running = MotorsOn(c, armed);
            wing.AddForces(body, profile, air);
            WingShare = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.95f, wing.Speed / profile.TakeoffSpeed));
            Vector3 drag = -air * (0.2f + 0.04f * air.magnitude) * (1f - WingShare);
            body.AddForce(drag, ForceMode.Force);

            // --- lift propellers ---
            Vector3 ahead = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            pilot.HoldHeight(body, profile, hover ? c.throttle : 0.5f, wing.Lift * transform.up.y, GroundDistance);
            pilot.Move(body, profile, hover ? new Vector2(c.roll, c.pitch) : Vector2.zero, hover && WingShare < 0.05f, profile.maxSpeed, 18f, drag);
            float forward = hover ? Mathf.Max(0f, Vector3.Dot(pilot.Push, ahead)) : 0f;
            Vector3 lean = hover && WingShare < 0.05f ? Vector3.ClampMagnitude(pilot.Push - ahead * forward, -Physics.gravity.y * Mathf.Tan(HoverTilt * Mathf.Deg2Rad)) : Vector3.zero;
            pilot.Steer(body, profile, lean, c.yaw, (body.velocity - air).magnitude);
            runningSeconds = running ? runningSeconds + Time.fixedDeltaTime : 0f;
            bool waits = hover && Grounded && (runningSeconds < SpinUpSeconds || c.throttle < 0.55f);
            if (waits || !hover && WingShare > 0.9f) pilot.Reset();      // it keeps the height where the wing hands over
            float lift = pilot.Lift / Mathf.Max(0.5f, transform.up.y) / profile.LiftThrust * (hover ? 1f : 1f - WingShare);
            liftPower = Follow(liftPower, !running ? 0f : waits ? Idle : lift);

            // --- rear propeller ---
            float engine = 0f;
            if (running && !waits) {
                if (hover) engine = WingShare > 0.05f ? 0f : forward * profile.mass / profile.maxThrust;
                else engine = Mathf.Max(c.throttle, WingShare < 0.98f ? 0.85f : 0f);        // full speed until the wing carries
            }
            enginePower = Follow(enginePower, engine);
            Motor01 = Mathf.Max(liftPower, enginePower);
            body.AddRelativeForce(new Vector3(0f, liftPower * profile.LiftThrust, enginePower * profile.maxThrust), ForceMode.Force);

            // --- steering ---
            SimulatorChannels steering = c;
            if (hover) steering.pitch = steering.roll = 0f;                                 // the sticks mean "move" here
            bool rolling = Grounded && liftPower < 0.3f;
            wing.Steer(body, profile, steering, Mode == TrainingFlightMode.Manual ? Mode : TrainingFlightMode.Training, rolling, GroundDistance);
            effort = waits || !running ? Vector3.zero : Vector3.ClampMagnitude(pilot.Turn, 30f) * Mathf.Clamp01(liftPower / 0.2f) * (1f - WingShare);
            body.AddRelativeTorque(effort + wing.Turn * (rolling ? 1f : WingShare), ForceMode.Acceleration);
        }
    }
}
