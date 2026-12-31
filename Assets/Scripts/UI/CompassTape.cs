using UnityEngine;
using UnityEngine.UI;

namespace UAVSimulator.UI
{
    // Sliding compass strip: marks every 15 degrees and eight direction letters.
    public sealed class CompassTape : MonoBehaviour
    {
        public UiLines marks;
        [Tooltip("N, NE, E, SE, S, SW, W, NW in this order.")]
        public Text[] letters = new Text[8];
        public Text headingValue;
        public float pixelsPerDegree = 2.7f;
        private float shown = -1f;
        private int shownNumber = -1;

        private void OnEnable() { shown = -1f; }

        public void Show(float heading)
        {
            heading = Mathf.Repeat(heading, 360f);
            if (Mathf.Abs(heading - shown) < 0.05f) return;
            shown = heading;
            float edge = marks.rectTransform.rect.width * 0.5f;
            marks.Clear();
            for (int angle = 0; angle < 360; angle += 15) {
                float x = Mathf.DeltaAngle(heading, angle) * pixelsPerDegree;
                if (Mathf.Abs(x) > edge) continue;
                float strength = 1f - Mathf.Abs(x) / edge;
                float length = angle % 45 == 0 ? 9f : 5f;
                marks.Add(new Vector2(x, 0f), new Vector2(x, -length), 2f, new Color(1f, 1f, 1f, strength));
            }
            for (int i = 0; i < letters.Length; i++) {
                float x = Mathf.DeltaAngle(heading, i * 45f) * pixelsPerDegree;
                float strength = Mathf.Clamp01(1.25f - Mathf.Abs(x) / edge * 1.25f);
                letters[i].rectTransform.anchoredPosition = new Vector2(x, letters[i].rectTransform.anchoredPosition.y);
                letters[i].canvasRenderer.SetAlpha(strength);        // cheaper than a new colour, which builds the text again
            }
            int number = Mathf.RoundToInt(heading) % 360;
            if (number != shownNumber) { shownNumber = number; headingValue.text = number.ToString("000"); }
        }
    }
}
