using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace UAVSimulator.EnvironmentSystem
{
    // Falling rain and snow around the camera, and drops on the lens of the camera of the aircraft.
    // Looks: the materials Rain, Snow and LensDrops in Assets/Resources/Effects.
    public sealed class WeatherEffects : MonoBehaviour
    {
        private const int Drops = 1500, LensDrops = 60;
        private static readonly Vector3 Near = new Vector3(20f, 14f, 20f), Far = new Vector3(66f, 40f, 66f);      // the box around the camera in which they fall
        private const float RainSpeed = 8.5f, SnowSpeed = 1.3f;

        [HideInInspector] public bool lens;                 // the camera is outside and gets wet
        private EnvironmentWeather weather;
        private Mesh falling, onLens;
        private Layer rainNear, rainFar, snowNear, snowFar;
        private Material lensLook;
        private Vector3 lastPlace, speed;
        private float lensTime, dry = 1f;

        // One box of drops.
        private sealed class Layer
        {
            public Material look;
            public Vector3 box, moved;
        }

        public static WeatherEffects AddTo(GameObject camera, EnvironmentWeather weather)
        {
            WeatherEffects effects = camera.AddComponent<WeatherEffects>();
            effects.weather = weather;
            effects.rainNear = NewLayer("Rain", Near, 1f, 1f); effects.rainFar = NewLayer("Rain", Far, 1.7f, 0.5f);
            effects.snowNear = NewLayer("Snow", Near, 1f, 1f); effects.snowFar = NewLayer("Snow", Far, 1.8f, 0.8f);
            Material drops = Resources.Load<Material>("Effects/LensDrops");
            if (drops != null) effects.lensLook = new Material(drops);
            effects.falling = Cloud(Drops); effects.onLens = Cloud(LensDrops);
            effects.lastPlace = camera.transform.position;
            return effects;
        }

        private static Layer NewLayer(string name, Vector3 box, float size, float strength)
        {
            Material look = Resources.Load<Material>("Effects/" + name);
            if (look == null) { Debug.LogWarning("Missing Assets/Resources/Effects/" + name + ".mat"); return null; }
            Layer layer = new Layer();
            layer.look = new Material(look); layer.box = box;
            layer.look.SetVector("_Box", box);
            layer.look.SetFloat("_Width", look.GetFloat("_Width") * size);
            layer.look.SetFloat("_Strength", look.GetFloat("_Strength") * strength);
            return layer;
        }

        // Squares with a random place from 0 to 1. The vertex program moves them.
        private static Mesh Cloud(int count)
        {
            List<Vector3> places = new List<Vector3>(count * 4); List<Vector2> corners = new List<Vector2>(count * 4), numbers = new List<Vector2>(count * 4);
            int[] triangles = new int[count * 6];
            System.Random random = new System.Random(5);
            for (int i = 0; i < count; i++) {
                Vector3 place = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                Vector2 number = new Vector2((i + 0.5f) / count, (float)random.NextDouble());
                for (int k = 0; k < 4; k++) { places.Add(place); numbers.Add(number); corners.Add(new Vector2(k < 2 ? -1f : 1f, k == 1 || k == 2 ? 1f : -1f)); }
                int p = i * 4, t = i * 6;
                triangles[t] = p; triangles[t + 1] = p + 1; triangles[t + 2] = p + 2; triangles[t + 3] = p; triangles[t + 4] = p + 2; triangles[t + 5] = p + 3;
            }
            Mesh mesh = new Mesh();
            mesh.name = "Drops";
            mesh.SetVertices(places); mesh.SetUVs(0, corners); mesh.SetUVs(1, numbers);
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200f);        // always around the camera
            mesh.UploadMeshData(true);
            return mesh;
        }

        private void LateUpdate()
        {
            if (weather == null) return;
            Vector3 place = transform.position;
            if (Time.deltaTime > 0f) {
                Vector3 now = (place - lastPlace) / Time.deltaTime;
                speed = now.magnitude > 120f ? Vector3.zero : Vector3.Lerp(speed, now, 0.3f);       // not when the camera changes its place
            }
            lastPlace = place;
            Vector3 wind = EnvironmentWeather.Wind * EnvironmentWeather.MetresPerSecond;
            bool all = weather.graphicsPreset != MobileGraphicsPreset.Low;
            Show(rainNear, weather.Rain, wind + Vector3.down * RainSpeed);
            Show(snowNear, weather.Snowfall, wind * 0.8f + Vector3.down * SnowSpeed);
            if (all) {
                Show(rainFar, weather.Rain, wind + Vector3.down * RainSpeed);
                Show(snowFar, weather.Snowfall, wind * 0.8f + Vector3.down * SnowSpeed);
            }
            ShowLens(Mathf.Max(weather.Rain, weather.Snowfall * 0.35f));
        }

        private void Show(Layer layer, float amount, Vector3 falling)
        {
            if (layer == null || amount <= 0.01f) return;
            // The way since the start, kept small so that it stays exact.
            layer.moved += falling * Time.deltaTime;
            for (int i = 0; i < 3; i++) layer.moved[i] = Mathf.Repeat(layer.moved[i], layer.box[i]);
            layer.look.SetVector("_Moved", layer.moved);
            layer.look.SetVector("_Speed", falling - speed);
            layer.look.SetFloat("_Amount", amount);
            Graphics.DrawMesh(this.falling, Matrix4x4.TRS(transform.position, Quaternion.identity, Vector3.one), layer.look, 0, null, 0, null, ShadowCastingMode.Off, false);
        }

        // The air stream takes the drops away: outwards from the middle during a fast flight, slowly down otherwise.
        private void ShowLens(float amount)
        {
            dry = Mathf.MoveTowards(dry, amount > 0.05f ? 1f - amount : 1f, Time.deltaTime * 0.2f);
            if (lensLook == null || !lens || dry > 0.98f) return;
            float ahead = Mathf.Clamp(Vector3.Dot(speed, transform.forward) / 14f, -0.4f, 1.6f);
            lensTime += Time.deltaTime * (0.10f + 0.10f * Mathf.Abs(ahead));
            lensLook.SetVector("_Stream", new Vector4(lensTime, ahead, 1f - dry, (float)Screen.width / Mathf.Max(1, Screen.height)));
            Graphics.DrawMesh(onLens, Matrix4x4.TRS(transform.position, Quaternion.identity, Vector3.one), lensLook, 0, null, 0, null, ShadowCastingMode.Off, false);
        }

        private void OnDestroy()
        {
            foreach (Layer layer in new Layer[] { rainNear, rainFar, snowNear, snowFar }) if (layer != null) Destroy(layer.look);
            Destroy(falling); Destroy(onLens);
            if (lensLook != null) Destroy(lensLook);
        }
    }
}
