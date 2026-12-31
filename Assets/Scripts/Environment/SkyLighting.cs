using UnityEngine;
using UnityEngine.Rendering;

namespace UAVSimulator.EnvironmentSystem
{
    // Sets the light for everything: the shaders of the world read the _Uav values, and the materials of the aircraft
    // use the sun, the ambient light, the fog and the reflection of Unity.
    public sealed class SkyLighting
    {
        private const int Size = 32;
        private Cubemap reflection;
        private Vector2 clouds;

        // dim: 1 in the daytime, less for clouds and rain in the evening and at night.
        public void Apply(WeatherLook look, Color dim, float nightLights, Light sun)
        {
            ShowInShaders(look, dim);
            cloudShadows = look.cloudShadows * (1f - nightLights);
            if (sun != null) {
                sun.transform.rotation = Quaternion.LookRotation(-ToSun(look));
                sun.color = look.sun * dim;
                sun.intensity = 1f;
            }
            Color light = look.light * dim, below = look.lightBelow * dim;
            // Colours set through ambientLight are ignored while the mode is Skybox, which has no baked data here.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = light;
            RenderSettings.ambientEquatorColor = Color.Lerp(light, below, 0.45f);
            RenderSettings.ambientGroundColor = below;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = look.haze * 0.0001f;
            RenderSettings.fogColor = look.horizon * dim;
            BuildReflection(look.top * dim, look.horizon * dim, look.ground * dim);
        }

        private float cloudShadows;

        private static Vector3 ToSun(WeatherLook look) { return Quaternion.Euler(-look.sunHeight, 145f, 0f) * Vector3.forward; }

        public static void ShowInShaders(WeatherLook look, Color dim)
        {
            Color light = look.light * dim, sunColour = look.sun * dim;
            Vector3 toSun = ToSun(look);
            Shader.SetGlobalTexture("_UavSkyPicture", Picture(look.skyPicture));
            Shader.SetGlobalColor("_UavSkyTint", look.skyTint * dim);
            Shader.SetGlobalColor("_UavSkyColor", look.top * dim);
            Shader.SetGlobalColor("_UavHorizonColor", look.horizon * dim);
            Color hazeSun = look.horizonSun * dim; hazeSun.a = 1f;
            Shader.SetGlobalColor("_UavHazeSun", hazeSun);
            Shader.SetGlobalColor("_UavGroundColor", look.ground * dim);
            Shader.SetGlobalColor("_UavSunColor", sunColour);
            Shader.SetGlobalVector("_UavSunDirection", toSun);
            Shader.SetGlobalColor("_UavAmbientUp", light);
            Shader.SetGlobalColor("_UavAmbientDown", look.lightBelow * dim);
            // Light of a shaded place compared with a sunny one.
            float up = toSun.y;
            Shader.SetGlobalColor("_UavShadowColor", new Color(Shade(light.r, sunColour.r * up), Shade(light.g, sunColour.g * up), Shade(light.b, sunColour.b * up)));
            Shader.SetGlobalVector("_UavHaze", new Vector4(look.haze * 0.0001f, 0.0012f, look.skyHaze, 0f));
        }

        // Only one sky is in the memory. The one before goes away when the weather changes.
        private static Texture2D picture;

        private static Texture2D Picture(string name)
        {
            if (picture != null && picture.name == name) return picture;
            Texture2D before = picture;
            picture = Resources.Load<Texture2D>("Sky/" + name);
            if (picture == null) Debug.LogWarning("Missing Assets/Resources/Sky/" + name + ".jpg");
            if (before != null) Resources.UnloadAsset(before);
            return picture;
        }

        private static float Shade(float sky, float sun) { return Mathf.Lerp(sky / Mathf.Max(0.001f, sky + sun), 1f, 0.06f); }

        // Rain, snow and lamps; they change slowly while the weather changes.
        public static void SetWeather(float wet, float snow, float nightLights, float rain)
        {
            Shader.SetGlobalVector("_UavWeather", new Vector4(wet, snow, nightLights, rain));
        }

        // wind in metres per second. The clouds are faster than the air at the ground.
        public void Move(Vector3 wind)
        {
            Vector3 fast = wind * 2.5f + new Vector3(2f, 0f, 1f);
            clouds -= new Vector2(fast.x, fast.z) * Time.deltaTime * 0.00042f;
            clouds.x = Mathf.Repeat(clouds.x, 1f); clouds.y = Mathf.Repeat(clouds.y, 1f);
            Shader.SetGlobalVector("_UavCloudOffset", new Vector4(0f, cloudShadows, clouds.x, clouds.y));
            Shader.SetGlobalVector("_UavWindMove", new Vector4(wind.x, wind.y, wind.z, Mathf.Repeat(Time.time, 3600f)));
        }

        public void Release()
        {
            if (reflection != null) Object.DestroyImmediate(reflection);
            reflection = null;
        }

        // Simple surroundings for the aircraft, until the picture of the real surroundings is ready.
        private void BuildReflection(Color sky, Color horizon, Color ground)
        {
            if (reflection == null) reflection = new Cubemap(Size, TextureFormat.RGB24, true);
            Color[] pixels = new Color[Size * Size];
            for (int face = 0; face < 6; face++) {
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++) {
                        float u = (x + 0.5f) / Size * 2f - 1f;
                        float v = (y + 0.5f) / Size * 2f - 1f;
                        float up = face == (int)CubemapFace.PositiveY ? 1f :
                            face == (int)CubemapFace.NegativeY ? -1f : -v;
                        up /= Mathf.Sqrt(1f + u * u + v * v);
                        Color colour = Color.Lerp(horizon, sky, Mathf.Clamp01(up * 1.5f));
                        pixels[y * Size + x] = Color.Lerp(ground, colour, Mathf.Clamp01(up * 7f + 0.5f));
                    }
                reflection.SetPixels(pixels, (CubemapFace)face);
            }
            reflection.Apply(true);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflection = reflection;
        }
    }
}
