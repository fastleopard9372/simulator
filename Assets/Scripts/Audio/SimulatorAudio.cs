using UnityEngine;
using UAVSimulator.FlightPhysics;
using UAVSimulator.UI;

namespace UAVSimulator.AudioSystem
{
    // Motor, wind and signal sounds. The files are in Assets/Resources/Audio: a file with the same name replaces a sound.
    public sealed class SimulatorAudio : MonoBehaviour
    {
        private SimulationAircraft aircraft;
        private AudioSource rotors, engine, wind, signal, impact;
        private AudioClip click, warning, ready;
        private int impacts;

        public void Begin(SimulationAircraft craft)
        {
            aircraft = craft;
            impacts = craft.Impacts;
            rotors = Loop("Rotors", craft.gameObject);          // on the aircraft, so it gets quieter with distance
            engine = Loop("Engine", craft.gameObject);
            wind = Loop("Wind", gameObject);
            impact = craft.gameObject.AddComponent<AudioSource>();
            signal = gameObject.AddComponent<AudioSource>();
            impact.clip = Clip("Impact");
            impact.playOnAwake = signal.playOnAwake = false;
            click = Clip("Click"); warning = Clip("Warning"); ready = Clip("Ready");
        }

        private static AudioClip Clip(string name)
        {
            AudioClip clip = Resources.Load<AudioClip>("Audio/" + name);
            if (clip == null) Debug.LogWarning("Missing sound: Assets/Resources/Audio/" + name);
            return clip;
        }

        private static AudioSource Loop(string name, GameObject owner)
        {
            AudioSource source = owner.AddComponent<AudioSource>();
            source.clip = Clip(name);
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;
            source.spatialBlend = owner.GetComponent<SimulationAircraft>() != null ? 1f : 0f;
            source.minDistance = 7f;
            source.dopplerLevel = 0.6f;
            source.Play();
            return source;
        }

        private void Update()
        {
            if (aircraft == null) return;
            float volume = SimulatorSettings.Volume;
            Motor(rotors, aircraft.LiftPower, volume, 0.62f, 0.75f);
            Motor(engine, aircraft.EnginePower, volume, 0.6f, 0.8f);
            float air = Mathf.Clamp01(aircraft.Airspeed / 25f);
            wind.volume = Mathf.MoveTowards(wind.volume, volume * air * 0.6f, Time.unscaledDeltaTime);
            wind.pitch = 0.75f + air * 0.6f;
            if (aircraft.Impacts != impacts) {
                impacts = aircraft.Impacts;
                float strength = Mathf.Clamp01(aircraft.LastImpact / 6f);
                if (strength > 0.05f) { impact.pitch = 1.3f - strength * 0.4f; impact.volume = volume * strength; impact.Play(); }
            }
        }

        // Pitch and loudness follow the power, with the short delay of a real motor.
        private static void Motor(AudioSource source, float power, float volume, float slowest, float range)
        {
            float step = Time.unscaledDeltaTime * 5f;
            source.pitch = Mathf.MoveTowards(source.pitch, slowest + range * Mathf.Sqrt(power), step);
            source.volume = Mathf.MoveTowards(source.volume, power <= 0f || Time.timeScale == 0f ? 0f : volume * (0.25f + 0.6f * power), step);
        }

        public void PlayUi() { Signal(click, 0.5f); }
        public void PlayConnection() { Signal(ready, 0.6f); }
        public void PlayWarning() { Signal(warning, 0.6f); }

        private void Signal(AudioClip clip, float loudness)
        {
            if (signal != null && clip != null) signal.PlayOneShot(clip, SimulatorSettings.Volume * loudness);
        }
    }
}
