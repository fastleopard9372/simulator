using System;
using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.Core;

namespace UAVSimulator.UI
{
    // North-up map that follows the aircraft and shows a latitude and longitude grid.
    public sealed class Minimap : MonoBehaviour
    {
        [Tooltip("Metres from one side of the map to the other.")]
        public float metresAcross = 220f;
        [Tooltip("Smallest distance between two grid lines, in metres.")]
        public float gridSpacing = 50f;
        public Color gridColor = new Color(1f, 1f, 1f, 0.6f);
        public float gridWidth = 1.5f;
        public RawImage picture;
        public UiLines grid;
        public RectTransform aircraftIcon, padIcon;
        public Text[] latitudeLabels = new Text[0], longitudeLabels = new Text[0];
        public Text padDistance;
        private GeoReference geo;
        private Rect area;
        private Vector3 pad;
        private float nextText;

        public void Set(Texture2D map, Rect worldArea, GeoReference reference, Vector3 launchPad)
        {
            picture.texture = map; area = worldArea; geo = reference; pad = launchPad;
        }

        public void Show(Vector3 position, float heading)
        {
            if (geo == null) return;
            float size = picture.rectTransform.rect.width, scale = size / metresAcross;
            float wide = metresAcross / area.width;
            picture.uvRect = new Rect((position.x - area.xMin) / area.width - wide * 0.5f,
                (position.z - area.yMin) / area.height - wide * 0.5f, wide, wide);
            aircraftIcon.localRotation = Quaternion.Euler(0f, 0f, -heading);

            Vector2 toPad = new Vector2(pad.x - position.x, pad.z - position.z);
            // Stays on the edge of the map, pointing the way home, when the pad is out of view.
            float limit = size * 0.5f - 12f, far = Mathf.Max(Mathf.Abs(toPad.x), Mathf.Abs(toPad.y)) * scale;
            Vector2 icon = toPad * scale * (far > limit ? limit / far : 1f);
            icon.y = Mathf.Max(icon.y, 28f - size * 0.5f);          // above the longitude numbers
            padIcon.anchoredPosition = icon;
            if (Time.unscaledTime >= nextText) {
                nextText = Time.unscaledTime + 0.2f;
                padDistance.text = toPad.magnitude.ToString("F0") + " m";
            }
            DrawGrid(position, size, scale);
        }

        private void DrawGrid(Vector3 position, float size, float scale)
        {
            float half = size * 0.5f, reach = metresAcross * 0.5f;
            grid.Clear();
            double step = GeoReference.GridStep(gridSpacing / geo.MetresPerLatitude);
            int decimals = Decimals(step), used = 0;
            for (double line = Math.Ceiling(geo.Latitude(position.z - reach) / step); ; line++) {
                double value = line * step;
                float y = (geo.North(value) - position.z) * scale;
                if (y > half || value > 90.0) break;
                grid.Add(new Vector2(-half, y), new Vector2(half, y), gridWidth, gridColor);
                if (used < latitudeLabels.Length && y > -half + 26f && y < half - 42f)
                    Place(latitudeLabels[used++], new Vector2(-half + 3f, y + 1f), value, decimals);
            }
            for (; used < latitudeLabels.Length; used++) latitudeLabels[used].enabled = false;

            step = GeoReference.GridStep(gridSpacing * 1.4f / geo.MetresPerLongitude);      // wider, so the numbers fit side by side
            decimals = Decimals(step); used = 0;
            for (double line = Math.Ceiling(geo.Longitude(position.x - reach) / step); ; line++) {
                float x = (geo.East(line * step) - position.x) * scale;
                if (x > half) break;
                grid.Add(new Vector2(x, -half), new Vector2(x, half), gridWidth, gridColor);
                if (used < longitudeLabels.Length && x > -half + 4f && x < half - 62f)
                    Place(longitudeLabels[used++], new Vector2(x + 3f, -half + 2f), GeoReference.Wrap(line * step), decimals);
            }
            for (; used < longitudeLabels.Length; used++) longitudeLabels[used].enabled = false;
        }

        private static int Decimals(double step) { return Mathf.Clamp(-(int)Math.Floor(Math.Log10(step) + 1e-6), 0, 8); }

        private static void Place(Text label, Vector2 at, double value, int decimals)
        {
            string text = GeoReference.Format(value, decimals);
            if (label.text != text) label.text = text;
            label.rectTransform.anchoredPosition = at;
            label.enabled = true;
        }
    }
}
