using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

namespace UAVSimulator.EnvironmentSystem
{
    // Small panel for looking at the scenes in the editor. The flight hides it.
    public sealed class EnvironmentSceneSelector : MonoBehaviour
    {
        public EnvironmentWeather weather;
        public Text status;
        private static readonly string[] SceneNames = {
            "ModernCity", "CivilianAirport"
        };

        public void SelectCity() { Load(0); }
        public void SelectAirport() { Load(1); }
        private void Load(int index) { StartCoroutine(LoadRoutine(index)); }
        private IEnumerator LoadRoutine(int index)
        {
            if (status != null) status.text = "Loading " + SceneNames[index] + "...";
            AsyncOperation operation = SceneManager.LoadSceneAsync(SceneNames[index], LoadSceneMode.Single);
            yield return operation;
        }
        public void NextWeather() { weather.ChangeWeather(1); Refresh(); }
        public void NextTime() { weather.NextPhase(); Refresh(); }
        public void NextGraphics() { weather.NextGraphicsPreset(); Refresh(); }
        public void MoreWind() { weather.IncreaseWind(); Refresh(); }
        public void LessWind() { weather.DecreaseWind(); Refresh(); }
        private void Start() { Refresh(); }
        private void Refresh()
        {
            if (weather != null && status != null)
                status.text = "Weather: " + weather.weather + " | Time: " + weather.phase + " | Graphics: " + weather.graphicsPreset +
                    " | Wind: " + weather.WindMetres.ToString("F0") + " m/s";
        }
    }
}
