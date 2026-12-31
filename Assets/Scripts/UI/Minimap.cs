using System;
using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.Core;
using UAVSimulator.WorldSystem;

namespace UAVSimulator.UI
{
    // North-up map that follows the aircraft and shows a latitude and longitude grid.
    public sealed class Minimap : MonoBehaviour
    {
        private const float WholeWorld = 6000f;             // wider maps use one picture of the whole world
        private const float Spare = 1.7f;                   // the painted picture is larger than the map, so it is not painted in every frame

        [Tooltip("Sizes of the map in metres from one side to the other. Touching the map changes the size.")]
        public float[] sizes = { 250f, 800f, 2500f, 9000f };
        [Tooltip("Smallest number of thin grid lines across the map.")]
        public float gridLines = 14f;
        public Color gridColor = new Color(1f, 1f, 1f, 0.26f), mainGridColor = new Color(1f, 1f, 1f, 0.8f);
        public float gridWidth = 1f, mainGridWidth = 1.6f;
        public RawImage picture;
        public UiLines grid;
        public RectTransform aircraftIcon, padIcon;
        public Text[] latitudeLabels = new Text[0], longitudeLabels = new Text[0];
        public Text padDistance, gridSize;
        private GeoReference geo;
        private WorldStreamer world;
        private WorldPicture near, whole;
        private Vector3 pad;
        private float nextText;
        private int size;
        private bool chosen;                                // until the map is touched its size follows the height

        public void Set(WorldStreamer streamer, GeoReference reference, Vector3 launchPad)
        {
            world = streamer; geo = reference; pad = launchPad;
            picture.enabled = world != null;
        }

        public void NextSize() { chosen = true; size = (size + 1) % sizes.Length; }

        private void ChooseSize(float height)
        {
            if (chosen) return;
            int wanted = height < 45f ? 0 : height < 130f ? 1 : 2;
            // A little more room before it goes back, so it does not jump at the limit.
            if (wanted < size && height > (size == 1 ? 35f : 110f)) return;
            size = Mathf.Min(wanted, sizes.Length - 1);
        }

        public void Show(Vector3 position, float heading, float height)
        {
            if (geo == null) return;
            ChooseSize(height);
            float across = sizes[size], pixels = picture.rectTransform.rect.width, scale = pixels / across;
            if (world != null) ShowPicture(position, across);
            aircraftIcon.localRotation = Quaternion.Euler(0f, 0f, -heading);

            Vector2 toPad = new Vector2(pad.x - position.x, pad.z - position.z);
            // Stays on the edge of the map, pointing the way home, when the pad is out of view.
            float limit = pixels * 0.5f - 12f, far = Mathf.Max(Mathf.Abs(toPad.x), Mathf.Abs(toPad.y)) * scale;
            Vector2 icon = toPad * scale * (far > limit ? limit / far : 1f);
            icon.y = Mathf.Max(icon.y, 28f - pixels * 0.5f);          // above the longitude numbers
            padIcon.anchoredPosition = icon;
            if (Time.unscaledTime >= nextText) {
                nextText = Time.unscaledTime + 0.2f;
                padDistance.text = Distance(toPad.magnitude);
            }
            DrawGrid(position, pixels, scale, across);
        }

        private static string Distance(float metres) { return metres < 1000f ? metres.ToString("F0") + " m" : (metres * 0.001f).ToString("F1") + " km"; }

        // Paints a new picture only when the aircraft comes near the edge of the old one.
        private void ShowPicture(Vector3 position, float across)
        {
            WorldPicture shown;
            if (across >= WholeWorld) {
                if (whole == null) whole = new WorldPicture(world, SimulatorSettings.Graphics == 0 ? 1024 : 2048);
                shown = whole;
                if (shown.Lost || shown.Area.width == 0f)
                    shown.Paint(new Vector3(WorldData.West + WorldData.Size * 0.5f - world.origin.x, 0f, WorldData.South + WorldData.Size * 0.5f - world.origin.y), WorldData.Size);
            } else {
                if (near == null) near = new WorldPicture(world, 512);
                shown = near;
                Rect a = near.Area; float room = across * 0.52f;
                bool inside = position.x - room > a.xMin && position.x + room < a.xMax && position.z - room > a.yMin && position.z + room < a.yMax;
                if (near.Lost || !inside || Mathf.Abs(a.width - across * Spare) > 1f) near.Paint(position, across * Spare);
            }
            Rect area = shown.Area; float wide = across / area.width;
            picture.texture = shown.Texture;
            picture.uvRect = new Rect((position.x - area.xMin) / area.width - wide * 0.5f, (position.z - area.yMin) / area.height - wide * 0.5f, wide, wide);
        }

        private void OnDestroy()
        {
            if (near != null) near.Release();
            if (whole != null) whole.Release();
        }

        // Thin lines, and a main line with its coordinate at every fifth or tenth of them.
        private void DrawGrid(Vector3 position, float pixels, float scale, float across)
        {
            float half = pixels * 0.5f, reach = across * 0.5f, spacing = across / (gridLines * 1.6f);
            grid.Clear();
            double step = GeoReference.GridStep(spacing / geo.MetresPerLatitude);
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

            step = GeoReference.GridStep(spacing / geo.MetresPerLongitude);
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
