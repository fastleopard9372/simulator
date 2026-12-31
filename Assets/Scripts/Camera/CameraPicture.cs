using UnityEngine;

namespace UAVSimulator.CameraSystem
{
    // The picture of a real camera on the aircraft: lens, exposure, noise, motion, glare of the sun and the video link to the pilot.
    // The looks are the materials OnboardPicture and FpvPicture in Assets/Resources/Effects.
    // The values depend on each other as in a real camera: less light means a longer shutter time and a higher ISO,
    // and these bring more motion blur and more noise.
    public sealed class CameraPicture : MonoBehaviour
    {
        private const float DayShutter = 1f / 1000f, LongestShutter = 1f / 50f, ShortestShutter = 1f / 4000f;
        private const float ReadTime = 1f / 60f;            // seconds in which the sensor is read from the top to the bottom
        private const float Adapt = 2.5f;                   // speed of the automatic exposure
        private const int MostIso = 6400;
        private static readonly int[] Shutters = { 50, 60, 100, 125, 200, 250, 400, 500, 800, 1000, 1600, 2000, 3200, 4000 };

        [HideInInspector] public bool detail = true;        // fringes, noise and motion blur; not with Low graphics

        // What the camera has chosen, for the flight screen.
        public int Iso { get; private set; }
        public int Shutter { get; private set; }            // 500 means 1/500 s
        // Quality of the video link, 0 to 1.
        public float Signal { get; private set; }

        private Material onboard, fpv, look;
        private Texture2D noise;
        private Camera view;
        private Quaternion before;
        private float exposure = 1f, light = 1f, sunSeen, nextRandom, held;
        private bool fresh = true;

        private void Awake()
        {
            view = GetComponent<Camera>();
            onboard = Copy("OnboardPicture"); fpv = Copy("FpvPicture");
            noise = Noise();
            foreach (Material m in new Material[] { onboard, fpv }) if (m != null) m.SetTexture("_Noise", noise);
            Iso = 100; Shutter = 1000; Signal = 1f;
            enabled = false;
        }

        private static Material Copy(string name)
        {
            Material original = Resources.Load<Material>("Effects/" + name);
            if (original == null) { Debug.LogWarning("Missing Assets/Resources/Effects/" + name + ".mat"); return null; }
            return new Material(original);
        }

        private static Texture2D Noise()
        {
            const int size = 128;
            Texture2D picture = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            Color32[] points = new Color32[size * size];
            System.Random random = new System.Random(3);
            for (int i = 0; i < points.Length; i++) points[i] = new Color32((byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256), (byte)random.Next(256));
            picture.SetPixels32(points);
            picture.Apply(false, true);
            picture.name = "Camera noise"; picture.wrapMode = TextureWrapMode.Repeat; picture.filterMode = FilterMode.Bilinear;
            return picture;
        }

        // ---- lens ----

        // null: this view is not the picture of a camera on the aircraft.
        public void Choose(CameraView kind, bool wanted)
        {
            look = !wanted ? null : kind == CameraView.Onboard ? onboard : kind == CameraView.Fpv ? fpv : null;
            enabled = look != null;
            fresh = true;
        }

        private float Bend { get { return enabled ? look.GetFloat("_Bend") : 0f; } }

        // The lens enlarges the middle, so the world is drawn with a wider angle.
        public float Wider(float angle) { return Mathf.Atan(Mathf.Tan(angle * 0.5f * Mathf.Deg2Rad) * (1f + Bend)) * 2f * Mathf.Rad2Deg; }

        // Where something stands in the picture that is so many degrees above the middle: 0 = middle, 1 = upper edge.
        public float HeightInPicture(float degrees)
        {
            float straight = Mathf.Tan(Mathf.Clamp(degrees, -75f, 75f) * Mathf.Deg2Rad) / Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float bend = Bend, corner = 1f + view.aspect * view.aspect, place = straight;
            for (int i = 0; i < 6 && bend > 0f; i++) place = straight * (1f + bend) / (1f + bend * Mathf.Min(4f, place * place / corner));
            return place;
        }

        // ---- every frame, after the camera has moved ----

        // vibration: 0 to 1. distance: metres from the pilot. height: metres above the ground.
        public void Show(float vibration, float distance, float height)
        {
            if (!enabled) return;
            float time = Time.deltaTime;
            float down = Mathf.DeltaAngle(0f, transform.eulerAngles.x);
            Vector3 toSun = Shader.GetGlobalVector("_UavSunDirection");
            Color sun = Shader.GetGlobalColor("_UavSunColor");
            Vector3 place = view.WorldToViewportPoint(transform.position + toSun * 1000f);
            Vector2 sunPlace = new Vector2(place.x * 2f - 1f, place.y * 2f - 1f);
            float outside = Mathf.Max(Mathf.Abs(sunPlace.x), Mathf.Abs(sunPlace.y));
            bool seen = place.z > 0f && outside < 1.7f && !Physics.Raycast(transform.position, toSun, 2000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            sunSeen = Mathf.MoveTowards(sunSeen, seen ? 1f : 0f, fresh ? 1f : time * 8f);
            float glare = sunSeen * Mathf.Clamp01((1.7f - outside) / 0.9f) * Mathf.Clamp01(Brightness(sun) * 1.4f - 0.25f);

            Expose(down, glare, fresh ? 1f : 1f - Mathf.Exp(-Adapt * time));
            Vector4 motion = Move(time, vibration);
            Receive(distance, height);
            if (Time.unscaledTime > nextRandom) { nextRandom = Time.unscaledTime + 0.12f; held = Random.value; }

            float noisy = look.GetFloat("_Grain") * (1f + Mathf.Log(Iso / 100f, 2f) * 1.1f);
            float weak = Mathf.Clamp01((0.75f - Signal) / 0.75f) * 0.7f;
            float range = look.GetFloat("_Glare") * glare;
            look.SetVector("_Camera", new Vector4(view.aspect, exposure, noisy, weak));
            look.SetVector("_Motion", motion);
            look.SetVector("_Random", new Vector4(Random.value, Random.value, held, Mathf.Repeat(Time.time, 60f)));
            look.SetVector("_SunPlace", new Vector4(sunPlace.x, sunPlace.y, range, 0f));
            look.SetColor("_SunLight", sun);
            Keyword("DETAIL", detail);
            Keyword("GLARE", range > 0.01f);
            Keyword("BLUR", detail && Mathf.Abs(motion.x) * view.pixelWidth + Mathf.Abs(motion.y) * view.pixelHeight > 2f);
            Keyword("LINK", weak > 0.01f);
            fresh = false;
        }

        private void Keyword(string name, bool on) { if (on) look.EnableKeyword(name); else look.DisableKeyword(name); }

        private static float Brightness(Color c) { return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f; }

        // Automatic exposure: much sky in the picture makes the land darker, looking down makes it brighter.
        private void Expose(float down, float glare, float step)
        {
            float sky = Brightness(Color.Lerp(Shader.GetGlobalColor("_UavHorizonColor"), Shader.GetGlobalColor("_UavSkyColor"), 0.5f));
            float high = Mathf.Max(0f, Shader.GetGlobalVector("_UavSunDirection").y), snow = Shader.GetGlobalVector("_UavWeather").y;
            float land = (Brightness(Shader.GetGlobalColor("_UavAmbientUp")) + Brightness(Shader.GetGlobalColor("_UavSunColor")) * high) * Mathf.Lerp(0.25f, 0.7f, snow);
            float usual = Measure(sky, land, 5f), now = Measure(sky, land, down) + glare * 0.35f * sky;
            float wanted = Mathf.Clamp(Mathf.Pow(usual / Mathf.Max(0.001f, now), look.GetFloat("_Exposure")), 0.65f, 1.6f);
            // The world is painted with much less contrast between day and night than the real one has.
            light = Mathf.Lerp(light, Mathf.Pow(usual / 0.5f, 4f) * now / Mathf.Max(0.001f, usual), step);
            float seconds = DayShutter / Mathf.Max(0.00001f, light), used = Mathf.Clamp(seconds, ShortestShutter, LongestShutter);
            Shutter = Shutters[0];
            foreach (int part in Shutters) if (part * used <= 1.15f) Shutter = part;
            Iso = 100 << Mathf.Clamp(Mathf.RoundToInt(Mathf.Log(Mathf.Max(1f, seconds / used), 2f)), 0, Mathf.RoundToInt(Mathf.Log(MostIso / 100, 2f)));
            // A high ISO makes the night brighter than it is for the eye.
            exposure = Mathf.Lerp(exposure, wanted * (1f + look.GetFloat("_Night") * Mathf.Log(Iso / 100f, 2f) / 6f), step);
        }

        private float Measure(float sky, float land, float down)
        {
            float share = Mathf.Clamp01(0.5f - down / view.fieldOfView);
            return sky * share + land * (1f - share);
        }

        // Blur, lean and wobble, as parts of the picture.
        private Vector4 Move(float time, float vibration)
        {
            Quaternion now = transform.rotation;
            Vector3 turned = (Quaternion.Inverse(before) * now).eulerAngles;
            before = now;
            if (fresh || time <= 0f) return Vector4.zero;
            float tall = view.fieldOfView, wide = Mathf.Atan(Mathf.Tan(tall * 0.5f * Mathf.Deg2Rad) * view.aspect) * 2f * Mathf.Rad2Deg;
            float right = Mathf.Clamp(Mathf.DeltaAngle(0f, turned.y) / time, -300f, 300f) / wide, up = Mathf.Clamp(-Mathf.DeltaAngle(0f, turned.x) / time, -300f, 300f) / tall;
            float open = look.GetFloat("_Shutter") / Shutter;
            return new Vector4(right * open, up * open, -right * ReadTime * look.GetFloat("_Rolling"), vibration * 0.0016f * look.GetFloat("_Jello"));
        }

        // The video gets weak far away from the pilot, and earlier when the aircraft flies low.
        private void Receive(float distance, float height)
        {
            float range = Mathf.Max(100f, look.GetFloat("_Range")) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(height / 40f));
            float good = Mathf.Clamp01(1f - (distance - range) / (range * 1.6f));
            if (good < 1f) good = Mathf.Clamp01(good + (Mathf.PerlinNoise(Time.time * 0.7f, 4.2f) - 0.5f) * 0.35f);
            Signal = fresh ? good : Mathf.MoveTowards(Signal, good, Time.deltaTime * 0.8f);
        }

        private void OnRenderImage(RenderTexture source, RenderTexture target)
        {
            if (look == null) Graphics.Blit(source, target); else Graphics.Blit(source, target, look);
        }

        private void OnDestroy()
        {
            Destroy(noise);
            if (onboard != null) Destroy(onboard);
            if (fpv != null) Destroy(fpv);
        }
    }
}
