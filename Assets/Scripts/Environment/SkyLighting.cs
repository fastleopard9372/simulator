using UnityEngine;
using UnityEngine.Rendering;

namespace UAVSimulator.EnvironmentSystem
{
    // One set of sky colours drives the sky, fog, ambient light, reflections on aircraft and window glass,
    // so materials look the same whether a scene was opened directly or loaded from the hub.
    public sealed class SkyLighting
    {
        private const int Size = 32;
        private Cubemap reflection;
        private Vector2 cloudOffset;

        public void Apply(Color sky, Color horizon, Color ground, float ambient, float windowGlow)
        {
            // Colours set through ambientLight are ignored while the mode is Skybox, which has no baked data here.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(sky, horizon, 0.75f) * ambient;
            RenderSettings.ambientEquatorColor = Color.Lerp(horizon, ground, 0.35f) * ambient * 0.9f;
            RenderSettings.ambientGroundColor = ground * ambient * 0.8f;
            RenderSettings.fogColor = horizon;
            Shader.SetGlobalColor("_UavSkyColor", sky);
            Shader.SetGlobalColor("_UavHorizonColor", horizon);
            Shader.SetGlobalColor("_UavGroundColor", ground);
            Shader.SetGlobalFloat("_UavNightGlow", windowGlow);
            BuildReflection(sky, horizon, ground);
        }

        // Sun position and cloud tint for the sky shader. Cloud alpha sets how much of the sky they cover.
        public void ApplySun(Light sun, Color clouds)
        {
            Shader.SetGlobalColor("_UavCloudColor", clouds);
            Shader.SetGlobalColor("_UavSunColor", sun == null ? Color.black : sun.color * sun.intensity);
            Shader.SetGlobalVector("_UavSunDirection", sun == null ? Vector3.up : -sun.transform.forward);
        }

        public void MoveClouds(Vector3 wind)
        {
            cloudOffset += new Vector2(wind.x + 1.2f, wind.z + 0.5f) * Time.deltaTime * 0.0006f;
            cloudOffset.x = Mathf.Repeat(cloudOffset.x, 1f); cloudOffset.y = Mathf.Repeat(cloudOffset.y, 1f);
            Shader.SetGlobalVector("_UavCloudOffset", cloudOffset);
        }

        public void Release()
        {
            if (reflection != null) Object.Destroy(reflection);
            reflection = null;
        }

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
