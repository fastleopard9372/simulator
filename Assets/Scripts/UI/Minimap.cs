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
        [Tooltip("Smallest distance between two thin grid lines, in metres. Smaller numbers give more lines.")]
        public float gridSpacing = 10f;
        public Color gridColor = new Color(1f, 1f, 1f, 0.26f), mainGridColor = new Color(1f, 1f, 1f, 0.8f);
        public float gridWidth = 1f, mainGridWidth = 1.6f;
        public RawImage picture;
        public UiLines grid;
        public RectTransform aircraftIcon, padIcon;
        public Text[] latitudeLabels = new Text[0], longitudeLabels = new Text[0];
        public Text padDistance, gridSize;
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

        // Thin lines, and a main line with its coordinate at every fifth or tenth of them.
        private void DrawGrid(Vector3 position, float size, float scale)
        {
            float half = size * 0.5f, reach = metresAcross * 0.5f;
            grid.Clear();
            double step = GeoReference.GridStep(gridSpacing / geo.MetresPerLatitude);
            int every = MainLine(step, geo.MetresPerLatitude * scale), decimals = Decimals(step * every), used = 0;
            if (gridSize != null) gridSize.text = "Grid " + (step * geo.MetresPerLatitude).ToString("F0") + " m";
            for (double line = Math.Ceiling(geo.Latitude(position.z - reach) / step); ; line++) {
                double value = line * step;
                float y = (geo.North(value) - position.z) * scale;
                if (y > half || value > 90.0) break;
                bool main = line % every == 0.0;
                AddLine(new Vector2(-half, y), new Vector2(half, y), main);
                if (main && used < latitudeLabels.Length && y > -half + 26f && y < half - 42f)
                    Place(latitudeLabels[used++], new Vector2(-half + 3f, y + 1f), value, decimals);
            }
            for (; used < latitudeLabels.Length; used++) latitudeLabels[used].enabled = false;

            step = GeoReference.GridStep(gridSpacing / geo.MetresPerLongitude);
            every = MainLine(step, geo.MetresPerLongitude * scale); decimals = Decimals(step * every); used = 0;
            for (double line = Math.Ceiling(geo.Longitude(position.x - reach) / step); ; line++) {
                float x = (geo.East(line * step) - position.x) * scale;
                if (x > half) break;
                bool main = line % every == 0.0;
                AddLine(new Vector2(x, -half), new Vector2(x, half), main);
                if (main && used < longitudeLabels.Length && x > -half + 4f && x < half - 62f)
                    Place(longitudeLabels[used++], new Vector2(x + 3f, -half + 2f), GeoReference.Wrap(line * step), decimals);
            }
            for (; used < longitudeLabels.Length; used++) longitudeLabels[used].enabled = false;
        }

        // Main lines are far enough apart for the numbers between them.
        private static int MainLine(double step, double pixelsPerDegree)
        {
            int every = 5;
            while (every * step * pixelsPerDegree < 64.0 && every < 40) every *= 2;
            return every;
        }

        private void AddLine(Vector2 from, Vector2 to, bool main)
        {
            grid.Add(from, to, main ? mainGridWidth : gridWidth, main ? mainGridColor : gridColor);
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
