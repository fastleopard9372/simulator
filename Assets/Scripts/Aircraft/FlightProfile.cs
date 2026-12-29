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
        public float dragCoefficient = 0.016f;
    }
}
