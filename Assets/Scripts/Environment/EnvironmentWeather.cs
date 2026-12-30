using UnityEngine;

namespace UAVSimulator.EnvironmentSystem
{
    public enum DayPhase { Day, Sunset, Night }
    public enum MobileGraphicsPreset { Low, Medium, High }

    public sealed class EnvironmentWeather : MonoBehaviour
    {
        public Light sun;
        public Renderer[] emissiveRenderers;
        public Renderer[] cloudRenderers;
        public DayPhase phase = DayPhase.Day;
        public MobileGraphicsPreset graphicsPreset = MobileGraphicsPreset.Low;
        public float windStrength = 0.5f;
        public static Vector3 Wind { get; private set; }
        private MaterialPropertyBlock emissionBlock;
        private MaterialPropertyBlock cloudBlock;
        private readonly SkyLighting lighting = new SkyLighting();

        private void Awake()
        {
            emissionBlock = new MaterialPropertyBlock();
            cloudBlock = new MaterialPropertyBlock();
            Apply();
        }

        private void Update()
        {
            Wind = new Vector3(Mathf.Sin(Time.time * 0.09f) * windStrength,
                0f, Mathf.Cos(Time.time * 0.07f) * windStrength);
            lighting.MoveClouds(Wind);
        }

        public void NextPhase() { ChangePhase(1); }
        public void ChangePhase(int step) { phase = (DayPhase)(((int)phase + step + 3) % 3); Apply(); }
        public void NextGraphicsPreset()
        {
            graphicsPreset = (MobileGraphicsPreset)(((int)graphicsPreset + 1) % 3);
            Apply();
        }
        public void IncreaseWind() { windStrength = Mathf.Min(3f, windStrength + 0.25f); }
        public void DecreaseWind() { windStrength = Mathf.Max(0f, windStrength - 0.25f); }

        public void Apply()
        {
            bool night = phase == DayPhase.Night;
            bool sunset = phase == DayPhase.Sunset;
            if (sun != null) {
                sun.intensity = night ? 0.38f : sunset ? 0.8f : 0.92f;
                sun.color = sunset ? new Color(1f, 0.66f, 0.42f) :
                    night ? new Color(0.55f, 0.67f, 0.95f) : new Color(1f, 0.97f, 0.91f);
                sun.transform.rotation = Quaternion.Euler(sunset ? 13f : 50f, -35f, 0f);
                sun.shadows = graphicsPreset == MobileGraphicsPreset.Low ? LightShadows.None : LightShadows.Hard;
            }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = graphicsPreset == MobileGraphicsPreset.Low ? 70f : 100f;
            RenderSettings.fogEndDistance = graphicsPreset == MobileGraphicsPreset.Low ? 170f : 260f;
            Color horizon = night ? new Color(0.07f, 0.10f, 0.17f) :
                sunset ? new Color(0.90f, 0.66f, 0.50f) : new Color(0.75f, 0.84f, 0.91f);
            lighting.Apply(night ? new Color(0.03f, 0.05f, 0.11f) :
                    sunset ? new Color(0.38f, 0.42f, 0.60f) : new Color(0.33f, 0.53f, 0.82f),
                horizon, night ? new Color(0.03f, 0.04f, 0.05f) :
                    sunset ? new Color(0.30f, 0.24f, 0.21f) : new Color(0.35f, 0.36f, 0.31f),
                night ? 2.8f : 0.64f, night ? 1f : sunset ? 0.45f : 0f);
            lighting.ApplySun(sun, night ? new Color(0.17f, 0.20f, 0.29f, 0.7f) :
                sunset ? new Color(1f, 0.80f, 0.70f, 0.9f) : new Color(1f, 1f, 1f, 0.9f));
            foreach (LandmarkDetail landmark in FindObjectsOfType<LandmarkDetail>())
                landmark.Show(graphicsPreset != MobileGraphicsPreset.Low);
            QualitySettings.shadowDistance = graphicsPreset == MobileGraphicsPreset.Low ? 0f :
                graphicsPreset == MobileGraphicsPreset.Medium ? 30f : 60f;
            QualitySettings.lodBias = graphicsPreset == MobileGraphicsPreset.Low ? 0.55f :
                graphicsPreset == MobileGraphicsPreset.Medium ? 0.8f : 1f;
            QualitySettings.antiAliasing = graphicsPreset == MobileGraphicsPreset.High ? 2 : 0;
            if (Camera.main != null) Camera.main.farClipPlane = graphicsPreset == MobileGraphicsPreset.Low ? 180f :
                graphicsPreset == MobileGraphicsPreset.Medium ? 260f : 340f;
            Application.targetFrameRate = 30;
            if (emissiveRenderers != null)
                foreach (Renderer renderer in emissiveRenderers) if (renderer != null) {
                    emissionBlock.SetColor("_EmissionColor", night ? Color.white : Color.black);
                    renderer.SetPropertyBlock(emissionBlock);
                }
            if (cloudRenderers != null)
                for (int i = 0; i < cloudRenderers.Length; i++) if (cloudRenderers[i] != null) {
                    Renderer renderer = cloudRenderers[i];
                    renderer.enabled = graphicsPreset == MobileGraphicsPreset.High ||
                        graphicsPreset == MobileGraphicsPreset.Medium && i % 2 == 0;
                    cloudBlock.SetColor("_Color", night ? new Color(0.25f, 0.3f, 0.4f, 0.55f) :
                        new Color(1f, 1f, 1f, 0.55f));
                    renderer.SetPropertyBlock(cloudBlock);
                }
        }

        private void OnDestroy()
        {
            Wind = Vector3.zero;
            lighting.Release();
        }
    }
}
