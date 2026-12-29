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
        private Material runtimeSkybox;
        private MaterialPropertyBlock emissionBlock;
        private MaterialPropertyBlock cloudBlock;

        private void Awake()
        {
            emissionBlock = new MaterialPropertyBlock();
            cloudBlock = new MaterialPropertyBlock();
            if (RenderSettings.skybox != null) {
                runtimeSkybox = new Material(RenderSettings.skybox);
                RenderSettings.skybox = runtimeSkybox;
            }
            Apply();
        }

        private void Update()
        {
            Wind = new Vector3(Mathf.Sin(Time.time * 0.09f) * windStrength,
                0f, Mathf.Cos(Time.time * 0.07f) * windStrength);
        }

        public void NextPhase() { phase = (DayPhase)(((int)phase + 1) % 3); Apply(); }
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
            if (sun != null) {
                sun.intensity = night ? 0.12f : phase == DayPhase.Sunset ? 0.5f : 0.9f;
                sun.color = phase == DayPhase.Sunset ? new Color(1f, 0.55f, 0.32f) :
                    night ? new Color(0.45f, 0.58f, 0.9f) : Color.white;
                sun.shadows = graphicsPreset == MobileGraphicsPreset.Low ? LightShadows.None : LightShadows.Hard;
            }
            RenderSettings.ambientLight = night ? new Color(0.12f, 0.16f, 0.25f) :
                phase == DayPhase.Sunset ? new Color(0.48f, 0.32f, 0.26f) : new Color(0.62f, 0.68f, 0.72f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = graphicsPreset == MobileGraphicsPreset.Low ? 70f : 100f;
            RenderSettings.fogEndDistance = graphicsPreset == MobileGraphicsPreset.Low ? 170f : 260f;
            RenderSettings.fogColor = night ? new Color(0.08f, 0.11f, 0.18f) :
                phase == DayPhase.Sunset ? new Color(0.66f, 0.44f, 0.36f) : new Color(0.64f, 0.77f, 0.84f);
            if (runtimeSkybox != null) {
                if (runtimeSkybox.HasProperty("_SkyTint")) runtimeSkybox.SetColor("_SkyTint", RenderSettings.fogColor);
                if (runtimeSkybox.HasProperty("_Exposure")) runtimeSkybox.SetFloat("_Exposure", night ? 0.3f : 1f);
            }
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
            if (runtimeSkybox != null) Destroy(runtimeSkybox);
        }
    }
}
