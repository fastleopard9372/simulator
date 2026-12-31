using UnityEngine;
using UAVSimulator.FlightPhysics;
using UAVSimulator.InputSystem;

namespace UAVSimulator.AnimationSystem
{
    // Tells the moving parts of an aircraft what the flight simulation is doing.
    public sealed class AircraftVisualRig : MonoBehaviour
    {
        public SimulationAircraft aircraft;
        public ControllerInputManager inputManager;
        [Tooltip("Propeller power shown without a pilot, 0 to 1. Used in the menu.")]
        public float idleMotor;

        private Transform eye;

        private void Awake()
        {
            if (aircraft == null) aircraft = GetComponent<SimulationAircraft>();
            if (inputManager == null) inputManager = FindObjectOfType<ControllerInputManager>();
            if (aircraft != null && aircraft.inputManager == null) aircraft.inputManager = inputManager;
        }

        private bool Flying { get { return aircraft != null && aircraft.enabled; } }
        public SimulatorChannels Channels {
            get { return inputManager == null ? new SimulatorChannels() : inputManager.Channels; }
        }
        // Where the camera under the aircraft looks, in degrees to the right and down.
        public Vector2 CameraLook { get { return inputManager == null ? Vector2.zero : inputManager.CameraLook; } }
        public float Motor { get { return Flying ? aircraft.Motor01 : idleMotor; } }
        public float Battery { get { return Flying ? aircraft.Battery01 : 1f; } }
        // The camera that looks at the aircraft, for the lights and the propeller discs.
        public Transform Eye {
            get {
                if (eye == null && Camera.main != null) eye = Camera.main.transform;
                return eye;
            }
        }
        // Elevator, rudder and ailerons, -1 to 1.
        public Vector3 Surfaces { get { return Flying ? aircraft.Surfaces : Vector3.zero; } }
        // place: position of the propeller on the aircraft. upright: it lifts instead of pulling or pushing.
        public float PropellerPower(Vector3 place, bool upright) { return Flying ? aircraft.PropellerPower(place, upright) : idleMotor; }
    }
}
