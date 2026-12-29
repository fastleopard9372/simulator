using UnityEngine;
using UAVSimulator.FlightPhysics;

namespace UAVSimulator.AnimationSystem
{
    public sealed class PrototypePropeller : MonoBehaviour
    {
        public SimulationAircraft aircraft;
        public Vector3 localAxis = Vector3.up;
        public float degreesPerSecond = 1200f;
        public float direction = 1f;

        private void Update()
        {
            if (aircraft == null) return;
            transform.Rotate(localAxis, aircraft.Motor01 * degreesPerSecond * direction * Time.deltaTime,
                Space.Self);
        }
    }
}
