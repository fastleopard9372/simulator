using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

namespace UAVSimulator.EnvironmentSystem
{
    public sealed class EnvironmentSceneSelector : MonoBehaviour
    {
        public EnvironmentWeather weather;
        public Text status;
        private static readonly string[] SceneNames = {
            "ModernCity", "CivilianAirport", "Countryside", "TrainingCenter"
        };

        public void SelectCity() { Load(0); }
        public void SelectAirport() { Load(1); }
        public void SelectCountryside() { Load(2); }
        public void SelectTraining() { Load(3); }
        private void Load(int index) { StartCoroutine(LoadRoutine(index)); }
        private IEnumerator LoadRoutine(int index)
        {
            if (status != null) status.text = "Loading " + SceneNames[index] + "...";
            AsyncOperation operation = SceneManager.LoadSceneAsync(SceneNames[index], LoadSceneMode.Single);
            yield return operation;
        }
        public void NextWeather() { weather.NextPhase(); Refresh(); }
        public void NextGraphics() { weather.NextGraphicsPreset(); Refresh(); }
        public void MoreWind() { weather.IncreaseWind(); Refresh(); }
        public void LessWind() { weather.DecreaseWind(); Refresh(); }
        private void Start() { Refresh(); }
        private void Refresh()
        {
            if (weather != null && status != null)
                status.text = "Weather: " + weather.phase + " | Graphics: " + weather.graphicsPreset +
                    " | Wind: " + weather.windStrength.ToString("F1");
        }
    }
}
