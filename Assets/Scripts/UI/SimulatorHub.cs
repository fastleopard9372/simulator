using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UAVSimulator.Training;

namespace UAVSimulator.UI
{
    public sealed class SimulatorHub : MonoBehaviour
    {
        public Text selection;
        private int aircraftIndex, environmentIndex, exerciseIndex;
        private static readonly string[] AircraftNames = { "D01 Camera Drone", "D02 FPV Racer", "D03 Inspection Drone", "D04 Training Drone", "A01 Survey Aircraft", "A02 Research Aircraft", "A03 Flying Wing", "A04 VTOL Aircraft" };
        private static readonly string[] EnvironmentNames = { "Modern City", "Civilian Airport", "Countryside", "Training Center" };
        private static readonly string[] Scenes = { "ModernCity", "CivilianAirport", "Countryside", "TrainingCenter" };
        private void Start() { SimulatorSettings.ApplyGraphics(); Refresh(); }
        private void Refresh()
        {
            if (selection != null) selection.text = AircraftNames[aircraftIndex] + "\n" + EnvironmentNames[environmentIndex] +
                "\nExercise: " + (Exercise)exerciseIndex + "\nGraphics: " + SimulatorSettings.GraphicsName +
                "  Volume: " + SimulatorSettings.Volume.ToString("F1") +
                "  FOV: " + SimulatorSettings.FieldOfView.ToString("F0") +
                "  Follow: " + SimulatorSettings.FollowDistance.ToString("F0") +
                "  Shake: " + (SimulatorSettings.Shake ? "On" : "Off");
        }
        public void NextAircraft() { aircraftIndex = (aircraftIndex + 1) % 8; Refresh(); }
        public void NextEnvironment() { environmentIndex = (environmentIndex + 1) % 4; Refresh(); }
        public void NextExercise() { exerciseIndex = (exerciseIndex + 1) % 9; Refresh(); }
        public void NextGraphics() { SimulatorSettings.SetGraphics((SimulatorSettings.Graphics + 1) % 3); Refresh(); }
        public void MoreVolume() { SimulatorSettings.SetVolume(SimulatorSettings.Volume + 0.1f); Refresh(); }
        public void LessVolume() { SimulatorSettings.SetVolume(SimulatorSettings.Volume - 0.1f); Refresh(); }
        public void MoreFov() { SimulatorSettings.SetFieldOfView(SimulatorSettings.FieldOfView + 5f); Refresh(); }
        public void LessFov() { SimulatorSettings.SetFieldOfView(SimulatorSettings.FieldOfView - 5f); Refresh(); }
        public void MoreFollow() { SimulatorSettings.SetFollowDistance(SimulatorSettings.FollowDistance + 1f); Refresh(); }
        public void LessFollow() { SimulatorSettings.SetFollowDistance(SimulatorSettings.FollowDistance - 1f); Refresh(); }
        public void ToggleShake() { SimulatorSettings.SetShake(!SimulatorSettings.Shake); Refresh(); }
        public void ControllerLab() { if (Application.CanStreamedLevelBeLoaded("ControllerLab")) SceneManager.LoadSceneAsync("ControllerLab", LoadSceneMode.Single); else selection.text = "Generate Controller Lab first."; }
        public void TouchTest() { if (Application.CanStreamedLevelBeLoaded("TouchTest")) SceneManager.LoadSceneAsync("TouchTest", LoadSceneMode.Single); else selection.text = "Generate Touch Test first."; }
        public void Launch()
        {
            if ((exerciseIndex == (int)Exercise.Checkpoints || exerciseIndex == (int)Exercise.FpvPractice) && environmentIndex != 3) {
                selection.text = "Checkpoint exercises require Training Center."; return;
            }
            if ((exerciseIndex == (int)Exercise.RunwayTakeoff || exerciseIndex == (int)Exercise.RunwayLanding) &&
                (environmentIndex != 1 || aircraftIndex < 4)) {
                selection.text = "Runway exercises require Airport and a fixed-wing aircraft."; return;
            }
            if (!Application.CanStreamedLevelBeLoaded(Scenes[environmentIndex])) {
                selection.text = "Generate environments and add scenes to Build Settings first."; return;
            }
            GameObject objectSession = new GameObject("Simulator session");
            SimulatorSession session = objectSession.AddComponent<SimulatorSession>();
            session.aircraftIndex = aircraftIndex; session.exercise = (Exercise)exerciseIndex;
            DontDestroyOnLoad(objectSession);
            SceneManager.LoadSceneAsync(Scenes[environmentIndex], LoadSceneMode.Single);
        }
    }
}
