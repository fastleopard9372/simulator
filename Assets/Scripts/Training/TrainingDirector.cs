using System.Collections.Generic;
using UnityEngine;
using UAVSimulator.FlightPhysics;

namespace UAVSimulator.Training
{
    // The names are the words for TRAINING in the settings file.
    public enum Exercise { Takeoff, Hover, Landing, Distance, Checkpoints, Free }

    // The exercise of a flight. It starts on the launch pad with the motors off.
    public sealed class TrainingDirector : MonoBehaviour
    {
        private const float TakeoffHeight = 5f;
        private const float HoverSeconds = 8f;
        private const float FlightDistance = 100f;
        private const float LandingRadius = 12f;        // metres from the launch pad
        private const float RunwayHalfWidth = 14f;      // metres from the runway centre line

        public SimulationAircraft aircraft;
        public Exercise Selected { get; private set; }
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

        public string Title { get { return Selected == Exercise.Free ? "Free flight" : Selected.ToString(); } }

        private string Task {
            get {
                switch (Selected) {
                    case Exercise.Takeoff: return "Climb 5 m above the " + (aircraft.NeedsRunway ? "runway" : "launch pad");
                    case Exercise.Hover: return "Stay between 2 and 8 m, almost still, for 8 seconds";
                    case Exercise.Landing: return aircraft.NeedsRunway ? "Take off, then land and stop on the runway" : "Take off, then land gently near the launch pad";
                    case Exercise.Distance: return "Fly 100 m away without a crash";
                    case Exercise.Checkpoints: return "Fly through the checkpoints";
                    default: return "Fly anywhere you like";
                }
            }
        }

        // An aeroplane cannot stop in the air, and checkpoints have to stand in the scene.
        private bool IsPossible(Exercise wanted)
        {
            return wanted == Exercise.Hover ? !aircraft.NeedsRunway : wanted != Exercise.Checkpoints || checkpoints.Count > 0;
        }

        // An exercise that is not possible becomes a takeoff.
        public void Begin(Exercise wanted)
        {
            FlightSeconds = 0f; Checkpoints = 0; Crashes = 0; LandingError = -1f; Progress01 = 0f;
            Completed = false; HasFlown = false; countedCrash = false; steadyTime = 0f; nextCheckpoint = 0;
            start = aircraft.StartPosition;
            checkpoints.Clear();
            foreach (Transform item in FindObjectsOfType<Transform>()) if (item.name == "Training checkpoint") checkpoints.Add(item);
            checkpoints.Sort(delegate(Transform a, Transform b) { return a.position.z.CompareTo(b.position.z); });
            Selected = IsPossible(wanted) ? wanted : Exercise.Takeoff;
            Guidance = Task;
        }

        private void Update()
        {
            if (aircraft == null || Time.timeScale == 0f) return;
            if (aircraft.Crashed) { Fail(); return; }
            if (aircraft.Height > 2f) HasFlown = true;
            if (Completed) return;
            if (aircraft.Motor01 > 0f || HasFlown) FlightSeconds += Time.deltaTime;
            Vector3 position = aircraft.transform.position;
            float height = aircraft.Height, speed = aircraft.Airspeed;
            if (Selected == Exercise.Takeoff) {
                Progress01 = Mathf.Clamp01(height / TakeoffHeight);
                if (height > TakeoffHeight) Complete();
            } else if (Selected == Exercise.Hover) {
                bool steady = height >= 2f && height <= 8f && speed < 1.5f;
                steadyTime = steady ? steadyTime + Time.deltaTime : 0f;
                Progress01 = Mathf.Clamp01(steadyTime / HoverSeconds);
                if (steadyTime >= HoverSeconds) Complete();
            } else if (Selected == Exercise.Landing) {
                bool runway = aircraft.NeedsRunway;
                Guidance = !HasFlown ? Task : runway ? "Land and stop on the runway" : "Land gently near the launch pad";
                Progress01 = HasFlown ? 0.5f : 0f;
                if (HasFlown && height < 0.5f && speed < 1f) {
                    Vector2 offset = new Vector2(position.x - start.x, position.z - start.z);
                    LandingError = runway ? Mathf.Abs(offset.x) : offset.magnitude;
                    if (LandingError < (runway ? RunwayHalfWidth : LandingRadius)) Complete();
                }
            } else if (Selected == Exercise.Checkpoints) {
                if (Vector3.Distance(position, checkpoints[nextCheckpoint].position) < 4f) { nextCheckpoint++; Checkpoints++; Save(); }
                Progress01 = nextCheckpoint / (float)checkpoints.Count;
                if (nextCheckpoint >= checkpoints.Count) Complete();
            } else if (Selected == Exercise.Distance) {
                float distance = HasFlown ? Vector3.Distance(position, start) : 0f;
                Progress01 = Mathf.Clamp01(distance / FlightDistance);
                if (Crashes == 0 && distance >= FlightDistance) Complete();
            }
        }

        // A crash ends every exercise, also one that was complete already. Restarting begins it again.
        private void Fail()
        {
            if (countedCrash) return;
            countedCrash = true; Crashes++;
            Completed = false; Progress01 = 0f; Guidance = "Failed: crashed";
            Save();
        }

        private void Complete() { Completed = true; Progress01 = 1f; Guidance = "Exercise complete"; Save(); }

        public void Save()
        {
            string key = "sim.training." + Selected + ".";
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
