using UnityEngine;

namespace UAVSimulator.Aircraft
{
    public enum TrainingFlightMode { Training, Stabilized, Manual }

    [CreateAssetMenu(menuName = "UAV Simulator/Flight Profile")]
    public sealed class FlightProfile : ScriptableObject
    {
        public string aircraftName = "Training aircraft";
        public float mass = 1.5f;
        public float batterySeconds = 600f;
        public float crashSpeed = 8f;
        public float windStrength = 0.4f;
        public float motorResponse = 2f;
        public float maxThrust = 24f;
        public float pitchTorque = 5f;
        public float rollTorque = 5f;
        public float yawTorque = 3f;
        public float stabilityTorque = 5f;
        public float liftCoefficient = 0.08f;
        public float stallSpeed = 7f;
        public float maxLift = 30f;
        [Tooltip("Aeroplanes: how strongly lift falls while climbing and grows while sinking. 0 switches it off.")]
        public float wingAngleEffect = 6f;
        public float dragCoefficient = 0.016f;

        // Worked out from the numbers above for the menu and the takeoff hint.
        public float HoverThrottle { get { return mass * 9.81f / Mathf.Max(0.1f, maxThrust); } }
        public float TakeoffSpeed { get { return Mathf.Sqrt(mass * 9.81f / Mathf.Max(0.001f, liftCoefficient)); } }
    }
}
