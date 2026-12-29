using UnityEngine;
using UAVSimulator.FlightPhysics;
using UAVSimulator.CameraSystem;

namespace UAVSimulator.Training
{
    public enum Exercise { BasicTakeoff, Hover, Landing, Checkpoints, ObstacleAvoidance, FpvPractice, RunwayTakeoff, RunwayLanding, FreeFlight }

    public sealed class TrainingDirector : MonoBehaviour
    {
        public SimulationAircraft aircraft;
        public PrototypeCameraRig cameraRig;
        public Exercise exercise;
        public int Checkpoints { get; private set; }
        public int Crashes { get; private set; }
        public float FlightSeconds { get; private set; }
        public float LandingError { get; private set; }
        public bool Completed { get; private set; }
        public string Guidance { get; private set; }
        private bool countedCrash;
        private float steadyTime;
        private Vector3 start;
        private float lastAltitude;
        private int nextCheckpoint;
        private Transform[] checkpoints;

        public void Begin(Exercise next)
        {
            exercise = next;
            FlightSeconds = 0f; Checkpoints = 0; Crashes = 0; LandingError = -1f;
            Completed = false; countedCrash = false; steadyTime = 0f; nextCheckpoint = 0;
            start = aircraft == null ? Vector3.zero : aircraft.transform.position;
            GameObject[] found = GameObject.FindGameObjectsWithTag("Untagged");
            System.Collections.Generic.List<Transform> list = new System.Collections.Generic.List<Transform>();
            for (int i = 0; i < found.Length; i++)
                if (found[i].name == "Training checkpoint") list.Add(found[i].transform);
            list.Sort(delegate(Transform a, Transform b) { return a.position.z.CompareTo(b.position.z); });
            checkpoints = list.ToArray();
            Guidance = "Exercise: " + next;
        }

        private void Update()
        {
            if (aircraft == null || Completed || Time.timeScale == 0f) return;
            FlightSeconds += Time.deltaTime;
            if (aircraft.Crashed && !countedCrash) { Crashes++; countedCrash = true; Save(); }
            if (!aircraft.Crashed) countedCrash = false;
            Vector3 position = aircraft.transform.position;
            float altitude = aircraft.Altitude;
            float speed = aircraft.GetComponent<Rigidbody>().velocity.magnitude;
            if (exercise == Exercise.BasicTakeoff || exercise == Exercise.RunwayTakeoff) {
                Guidance = "Take off and climb 5 m above start";
                if (altitude > start.y + 5f && (exercise != Exercise.RunwayTakeoff || aircraft is FixedWingSimulation)) Complete();
            } else if (exercise == Exercise.Hover) {
                Guidance = "Hold 2-8 m altitude and less than 1.5 m/s for 8 s";
                steadyTime = altitude >= 2f && altitude <= 8f && speed < 1.5f ? steadyTime + Time.deltaTime : 0f;
                if (steadyTime >= 8f) Complete();
            } else if (exercise == Exercise.Landing || exercise == Exercise.RunwayLanding) {
                Guidance = "Land gently near the starting point";
                if (lastAltitude > 1.5f && altitude < 0.8f && speed < 2.5f) {
                    LandingError = Vector2.Distance(new Vector2(position.x, position.z), new Vector2(start.x, start.z));
                    if (LandingError < 12f && (exercise != Exercise.RunwayLanding || aircraft is FixedWingSimulation)) Complete();
                }
            } else if (exercise == Exercise.Checkpoints || exercise == Exercise.FpvPractice) {
                Guidance = exercise == Exercise.FpvPractice ? "Use FPV camera and fly checkpoints" : "Fly through checkpoints";
                if ((exercise != Exercise.FpvPractice || (cameraRig != null && cameraRig.ModeIndex == 0)) &&
                    checkpoints != null && nextCheckpoint < checkpoints.Length &&
                    Vector3.Distance(position, checkpoints[nextCheckpoint].position) < 4f) {
                    nextCheckpoint++; Checkpoints++; Save();
                }
                if (checkpoints != null && checkpoints.Length > 0 && nextCheckpoint >= checkpoints.Length) Complete();
            } else if (exercise == Exercise.ObstacleAvoidance) {
                Guidance = "Fly 100 m without crashing";
                if (Crashes == 0 && Vector3.Distance(position, start) >= 100f) Complete();
            } else Guidance = "Free flight";
            lastAltitude = altitude;
        }

        private void Complete() { Completed = true; Guidance = "Exercise complete"; Save(); }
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
