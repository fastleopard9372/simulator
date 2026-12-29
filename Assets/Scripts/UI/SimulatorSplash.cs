using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace UAVSimulator.UI
{
    public sealed class SimulatorSplash : MonoBehaviour
    {
        public float duration = 1.4f;
        private IEnumerator Start()
        {
            Canvas canvas = GetComponent<Canvas>();
            GameObject overlay = new GameObject("Splash screen");
            overlay.transform.SetParent(canvas.transform, false);
            RectTransform rect = overlay.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            Image background = overlay.AddComponent<Image>();
            background.color = new Color(0.015f, 0.055f, 0.1f, 1f);
            SimulatorUiFactory.Label(overlay.transform, "CIVILIAN UAV SIMULATOR", new Vector2(0f, 25f), new Vector2(900f, 70f), 35);
            SimulatorUiFactory.Label(overlay.transform, "Virtual flight training", new Vector2(0f, -35f), new Vector2(700f, 45f), 22);
            yield return new WaitForSecondsRealtime(duration);
            Destroy(overlay);
        }
    }
}
