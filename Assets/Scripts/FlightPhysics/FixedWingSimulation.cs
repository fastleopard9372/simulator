using UnityEngine;
using UAVSimulator.InputSystem;
using UAVSimulator.Aircraft;

namespace UAVSimulator.FlightPhysics
{
    // Aeroplane. Mode 1 keeps the height and flies clean turns, mode 2 only levels the wings, mode 3 has no help.
    public sealed class FixedWingSimulation : SimulationAircraft
    {
        private readonly WingFlight wing = new WingFlight();

        public override bool NeedsRunway { get { return true; } }
        public override float EnginePower { get { return Motor01; } }
        public override Vector3 Surfaces { get { return wing.Surfaces; } }
        public override string ModeName {
            get { return Mode == TrainingFlightMode.Training ? "ASSISTED" : Mode == TrainingFlightMode.Stabilized ? "STABILIZED" : "MANUAL"; }
        }

        protected override void Fly(SimulatorChannels c, bool armed, Vector3 air)
        {
            Motor01 = Follow(Motor01, armed ? c.throttle : 0f);
            body.AddRelativeForce(Vector3.forward * Motor01 * profile.maxThrust, ForceMode.Force);
            wing.AddForces(body, profile, air);
            wing.Steer(body, profile, c, Mode, Grounded, GroundDistance);
            body.AddRelativeTorque(wing.Turn, ForceMode.Acceleration);
        }
    }
}
