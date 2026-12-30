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

        [Header("Limits with the stick at its end")]
        [Tooltip("Drones: fastest flight with GPS hold, in m/s.")]
        public float maxSpeed = 10f;
        [Tooltip("Drones: strongest lean, in degrees.")]
        public float maxTilt = 28f;
        [Tooltip("Metres per second.")]
        public float climbSpeed = 4f;
        [Tooltip("Metres per second.")]
        public float sinkSpeed = 3f;
        [Tooltip("Drones: turning on the spot, in degrees per second.")]
        public float turnRate = 90f;
        [Tooltip("Aeroplanes: strongest bank in a turn, in degrees.")]
        public float maxBank = 45f;
        [Tooltip("VTOL: power of the lift propellers together, in newtons. 0 means twice the weight.")]
        public float liftThrust = 0f;

        // Worked out from the numbers above for the menu and the takeoff hint.
        public float Weight { get { return mass * 9.81f; } }
        public float TakeoffSpeed { get { return Mathf.Sqrt(Weight / Mathf.Max(0.001f, liftCoefficient)); } }
        public float LiftThrust { get { return liftThrust > 0f ? liftThrust : Weight * 2f; } }
    }
}
