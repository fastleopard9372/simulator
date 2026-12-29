using UnityEngine;
using UAVSimulator.FlightPhysics;
using UAVSimulator.UI;

namespace UAVSimulator.AudioSystem
{
    public sealed class SimulatorAudio : MonoBehaviour
    {
        public SimulationAircraft aircraft;
        private AudioSource motor, wind, ambience, effect;
        private AudioClip motorClip, windClip, ambienceClip, toneClip, impactClip;
        private bool crashed;
        private void Awake()
        {
            motorClip = Tone("Original motor", 120f, 0.25f, 0.8f);
            windClip = Noise("Original wind", 0.35f, 1.5f);
            ambienceClip = Tone("Original ambience", 45f, 0.04f, 1.2f);
            toneClip = Tone("Original UI tone", 640f, 0.22f, 0.12f);
            impactClip = Noise("Original impact", 0.55f, 0.25f);
            motor = Source(motorClip, true); wind = Source(windClip, true);
            ambience = Source(ambienceClip, true); effect = Source(toneClip, false);
            motor.Play(); wind.Play(); ambience.Play();
        }
        private AudioSource Source(AudioClip clip, bool loop)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = clip; source.loop = loop; source.playOnAwake = false;
            return source;
        }
        private static AudioClip Tone(string name, float frequency, float level, float seconds)
        {
            const int rate = 11025;
            int count = Mathf.Max(1, Mathf.RoundToInt(seconds * rate));
            float[] data = new float[count];
            for (int i = 0; i < count; i++) {
                float envelope = Mathf.Min(1f, i / (rate * 0.015f)) * Mathf.Min(1f, (count - i) / (rate * 0.02f));
                data[i] = Mathf.Sin(i * frequency * 6.283185f / rate) * level * envelope;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(data, 0); return clip;
        }
        private static AudioClip Noise(string name, float level, float seconds)
        {
            const int rate = 11025;
            int count = Mathf.Max(1, Mathf.RoundToInt(seconds * rate));
            float[] data = new float[count];
            System.Random random = new System.Random(471);
            float previous = 0f;
            for (int i = 0; i < count; i++) {
                previous = previous * 0.92f + ((float)random.NextDouble() * 2f - 1f) * 0.08f;
                data[i] = previous * level * Mathf.Min(1f, (count - i) / (rate * 0.04f));
            }
            AudioClip clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(data, 0); return clip;
        }
        private void Update()
        {
            float volume = SimulatorSettings.Volume;
            if (aircraft != null) {
                motor.pitch = 0.7f + aircraft.Motor01 * 1.3f;
                motor.volume = volume * aircraft.Motor01 * 0.65f;
                wind.volume = volume * Mathf.Clamp01(aircraft.Airspeed / 20f) * 0.35f;
                if (aircraft.Crashed && !crashed) PlayImpact();
                crashed = aircraft.Crashed;
            }
            ambience.volume = volume * 0.1f;
        }
        public void PlayUi() { effect.clip = toneClip; effect.pitch = 1f; effect.volume = SimulatorSettings.Volume * 0.35f; effect.Play(); }
        public void PlayConnection() { PlayUi(); }
        public void PlayWarning() { effect.clip = toneClip; effect.pitch = 0.55f; effect.volume = SimulatorSettings.Volume * 0.55f; effect.Play(); }
        public void PlayImpact() { effect.clip = impactClip; effect.pitch = 1f; effect.volume = SimulatorSettings.Volume * 0.8f; effect.Play(); }
        private void OnDestroy() { Destroy(motorClip); Destroy(windClip); Destroy(ambienceClip); Destroy(toneClip); Destroy(impactClip); }
    }
}
