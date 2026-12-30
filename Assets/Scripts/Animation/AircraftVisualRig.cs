using UnityEngine;
using UAVSimulator.FlightPhysics;
using UAVSimulator.InputSystem;

namespace UAVSimulator.AnimationSystem
{
    public sealed class AircraftVisualRig : MonoBehaviour
    {
        public SimulationAircraft aircraft;
        public ControllerInputManager inputManager;
        [Tooltip("Propeller speed shown without a pilot, 0 to 1. Used in the menu.")]
        public float idleMotor;

        private void Awake()
        {
            if (aircraft == null) aircraft = GetComponent<SimulationAircraft>();
            if (inputManager == null) inputManager = FindObjectOfType<ControllerInputManager>();
            if (aircraft != null && aircraft.inputManager == null) aircraft.inputManager = inputManager;
        }

        public SimulatorChannels Channels {
            get { return inputManager == null ? new SimulatorChannels() : inputManager.Channels; }
        }
        public float Motor { get { return aircraft == null ? idleMotor : Mathf.Max(idleMotor, aircraft.Motor01); } }
        public float Battery { get { return aircraft == null ? 1f : aircraft.Battery01; } }
    }
}
