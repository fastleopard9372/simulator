using System.Collections.Generic;
using UnityEngine;
using UAVSimulator.FlightPhysics;
using UAVSimulator.CameraSystem;

namespace UAVSimulator.Training
{
    public enum Exercise { BasicTakeoff, Hover, Landing, Checkpoints, ObstacleAvoidance, FpvPractice, RunwayTakeoff, RunwayLanding, FreeFlight }

    // Every exercise starts on the launch pad with the motors off.
    public sealed class TrainingDirector : MonoBehaviour
    {
        private const float TakeoffHeight = 5f;
        private const float HoverSeconds = 8f;
        private const float FlightDistance = 100f;
        private const float LandingRadius = 12f;        // metres from the launch pad
        private const float RunwayHalfWidth = 14f;      // metres from the runway centre line

        public SimulationAircraft aircraft;
        public PrototypeCameraRig cameraRig;
        public Exercise exercise;
        public int Checkpoints { get; private set; }
        public int Crashes { get; private set; }
        public float FlightSeconds { get; private set; }
        public float LandingError { get; private set; }
        public bool Completed { get; private set; }
        public string Guidance { get; private set; }
        public float Progress01 { get; private set; }
        public bool HasFlown { get; private set; }      // has been more than 2 m above the pad
        private bool countedCrash;
        private float steadyTime;
        private Vector3 start;
        private int nextCheckpoint;
        private readonly List<Transform> checkpoints = new List<Transform>();

        public static string Title(Exercise exercise)
        {
            switch (exercise) {
                case Exercise.BasicTakeoff: return "Basic takeoff";
                case Exercise.ObstacleAvoidance: return "Obstacle avoidance";
                case Exercise.FpvPractice: return "FPV practice";
                case Exercise.RunwayTakeoff: return "Runway takeoff";
                case Exercise.RunwayLanding: return "Runway landing";
                case Exercise.FreeFlight: return "Free flight";
                default: return exercise.ToString();
            }
        }

        public static string Task(Exercise exercise)
        {
            switch (exercise) {
                case Exercise.BasicTakeoff:
                case Exercise.RunwayTakeoff: return "Climb 5 m above the launch pad";
                case Exercise.Hover: return "Stay between 2 and 8 m, almost still, for 8 seconds";
                case Exercise.Landing: return "Take off, then land gently near the launch pad";
                case Exercise.RunwayLanding: return "Take off, then land and stop on the runway";
                case Exercise.ObstacleAvoidance: return "Fly 100 m from the launch pad without a crash";
                case Exercise.Checkpoints: return "Fly through the checkpoints";
                case Exercise.FpvPractice: return "Fly the checkpoints with the camera of the aircraft";
                default: return "Fly anywhere you like";
            }
        }

        // Easy exercises first.
        public static readonly Exercise[] MenuOrder = {
            Exercise.BasicTakeoff, Exercise.RunwayTakeoff, Exercise.Hover, Exercise.Landing, Exercise.RunwayLanding,
            Exercise.ObstacleAvoidance, Exercise.Checkpoints, Exercise.FpvPractice, Exercise.FreeFlight
        };

        // True when the exercise can be finished with this kind of aircraft at this kind of place.
        public static bool IsAvailable(Exercise exercise, bool fixedWing, bool runway)
        {
            switch (exercise) {
                case Exercise.Hover:
                case Exercise.Landing: return !fixedWing;                       // aeroplanes cannot stop in the air or on a pad
                case Exercise.BasicTakeoff: return !(fixedWing && runway);      // "Runway takeoff" replaces it there
                case Exercise.RunwayTakeoff:
                case Exercise.RunwayLanding: return fixedWing && runway;
                case Exercise.Checkpoints:
                case Exercise.FpvPractice: return false;                        // no scene has "Training checkpoint" objects yet
                default: return true;
            }
        }

        public void Begin(Exercise next)
        {
            exercise = next;
            FlightSeconds = 0f; Checkpoints = 0; Crashes = 0; LandingError = -1f; Progress01 = 0f;
            Completed = false; HasFlown = false; countedCrash = false; steadyTime = 0f; nextCheckpoint = 0;
            start = aircraft == null ? Vector3.zero : aircraft.StartPosition;
            checkpoints.Clear();
            foreach (Transform item in FindObjectsOfType<Transform>()) if (item.name == "Training checkpoint") checkpoints.Add(item);
            checkpoints.Sort(delegate(Transform a, Transform b) { return a.position.z.CompareTo(b.position.z); });
            Guidance = Task(next);
        }

        private void Update()
        {
            if (aircraft == null || Time.timeScale == 0f) return;
            if (aircraft.Height > 2f) HasFlown = true;
            if (Completed) return;
            if (aircraft.Motor01 > 0f || HasFlown) FlightSeconds += Time.deltaTime;
            if (aircraft.Crashed && !countedCrash) { Crashes++; countedCrash = true; Save(); }
            if (!aircraft.Crashed) countedCrash = false;
            Vector3 position = aircraft.transform.position;
            float height = aircraft.Height, speed = aircraft.Airspeed;
            if (exercise == Exercise.BasicTakeoff || exercise == Exercise.RunwayTakeoff) {
                Progress01 = Mathf.Clamp01(height / TakeoffHeight);
                if (height > TakeoffHeight) Complete();
            } else if (exercise == Exercise.Hover) {
                bool steady = height >= 2f && height <= 8f && speed < 1.5f;
                steadyTime = steady ? steadyTime + Time.deltaTime : 0f;
                Progress01 = Mathf.Clamp01(steadyTime / HoverSeconds);
                if (steadyTime >= HoverSeconds) Complete();
            } else if (exercise == Exercise.Landing || exercise == Exercise.RunwayLanding) {
                Guidance = HasFlown ? (exercise == Exercise.Landing ? "Land gently near the launch pad" : "Land and stop on the runway") : Task(exercise);
                Progress01 = HasFlown ? 0.5f : 0f;
                if (HasFlown && !aircraft.Crashed && height < 0.5f && speed < 1f) {
                    Vector2 offset = new Vector2(position.x - start.x, position.z - start.z);
                    bool runway = exercise == Exercise.RunwayLanding;
                    LandingError = runway ? Mathf.Abs(offset.x) : offset.magnitude;
                    if (LandingError < (runway ? RunwayHalfWidth : LandingRadius)) Complete();
                }
            } else if (exercise == Exercise.Checkpoints || exercise == Exercise.FpvPractice) {
                bool viewReady = exercise != Exercise.FpvPractice || cameraRig != null && cameraRig.IsCarried;
                if (viewReady && nextCheckpoint < checkpoints.Count &&
                    Vector3.Distance(position, checkpoints[nextCheckpoint].position) < 4f) {
                    nextCheckpoint++; Checkpoints++; Save();
                }
                if (checkpoints.Count > 0) Progress01 = nextCheckpoint / (float)checkpoints.Count;
                if (checkpoints.Count > 0 && nextCheckpoint >= checkpoints.Count) Complete();
            } else if (exercise == Exercise.ObstacleAvoidance) {
                float distance = HasFlown ? Vector3.Distance(position, start) : 0f;
                Progress01 = Mathf.Clamp01(distance / FlightDistance);
                if (Crashes == 0 && distance >= FlightDistance) Complete();
            }
        }

        private void Complete() { Completed = true; Progress01 = 1f; Guidance = "Exercise complete"; Save(); }

        public void Save()
        {
            string key = "sim.training." + exercise + ".";
            PlayerPrefs.SetInt(key + "completed", Completed ? 1 : PlayerPrefs.GetInt(key + "completed", 0));
            PlayerPrefs.SetFloat(key + "seconds", FlightSeconds);
            PlayerPrefs.SetInt(key + "checkpoints", Checkpoints);
            PlayerPrefs.SetInt(key + "crashes", Crashes);
            PlayerPrefs.SetFloat(key + "landingError", LandingError);
            PlayerPrefs.Save();
        }
        private void OnDisable() { if (aircraft != null) Save(); }
    }
}
