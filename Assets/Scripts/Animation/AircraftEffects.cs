using UnityEngine;
using UAVSimulator.CameraSystem;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.FlightPhysics;

namespace UAVSimulator.AnimationSystem
{
    // Dust, spray or snow under the propellers, puffs from the wheels, smoke after a crash and the vibration of the running motors.
    // The particles are in Assets/Resources/Effects/FlightEffects.prefab and can be changed there.
    public sealed class AircraftEffects : MonoBehaviour
    {
        public ParticleSystem dust, touchdown, smoke;
        [Tooltip("Above this height, in metres, the propellers no longer raise dust.")]
        public float dustHeight = 3.5f;
        [Tooltip("Dust particles per second just above the ground at full power.")]
        public float dustPerSecond = 150f;
        [Tooltip("Colours instead of the dust on wet ground and on snow.")]
        public Color spray = new Color(0.80f, 0.85f, 0.90f, 0.30f), snow = new Color(0.96f, 0.98f, 1f, 0.62f);
        [Tooltip("Vibration of the aircraft at full power, in metres.")]
        public float vibration = 0.004f;

        private SimulationAircraft aircraft;
        private PrototypeCameraRig cameraRig;
        private EnvironmentWeather weather;
        private ParticleSystem.MinMaxGradient dustColour, touchdownColour;
        private Transform model;
        private Vector3 modelPosition;
        private Quaternion modelRotation;
        private int impacts;

        public void Begin(SimulationAircraft craft, PrototypeCameraRig rig, EnvironmentWeather conditions)
        {
            aircraft = craft;
            cameraRig = rig;
            weather = conditions;
            dustColour = dust.main.startColor; touchdownColour = touchdown.main.startColor;
            impacts = craft.Impacts;
            model = craft.transform.Find("Model");
            if (model == null) return;
            modelPosition = model.localPosition;
            modelRotation = model.localRotation;
        }

        // Removes what is left in the air after a restart.
        public void Clear()
        {
            dust.Clear(); touchdown.Clear(); smoke.Clear();
            impacts = aircraft.Impacts;
        }

        private void LateUpdate()
        {
            if (aircraft == null || Time.deltaTime <= 0f) return;
            ShowDust();
            ShowImpacts();
            Vibrate();
        }

        private void ShowDust()
        {
            float near = 1f - Mathf.Clamp01(aircraft.GroundDistance / dustHeight);
            bool white = weather != null && weather.Snow > 0.4f, wet = weather != null && weather.Wet > 0.4f;
            Emit(dust, dustPerSecond * near * aircraft.LiftPower * (white ? 2.2f : wet ? 0.8f : 1f));
            ParticleSystem.MainModule look = dust.main, puff = touchdown.main;
            look.startColor = white ? snow : wet ? spray : dustColour;
            puff.startColor = white ? snow : wet ? spray : touchdownColour;
            dust.transform.position = aircraft.GroundPoint + Vector3.up * 0.1f;
            Shader.SetGlobalFloat("_UavPuffGround", aircraft.GroundPoint.y);
            Emit(smoke, aircraft.Crashed ? 14f : 0f);
            smoke.transform.position = aircraft.transform.position;
        }

        private static void Emit(ParticleSystem particles, float perSecond)
        {
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = perSecond;
        }

        private void ShowImpacts()
        {
            if (aircraft.Impacts == impacts) return;
            impacts = aircraft.Impacts;
            float strength = aircraft.LastImpact;
            touchdown.transform.position = aircraft.GroundPoint + Vector3.up * 0.08f;
            touchdown.Emit(Mathf.RoundToInt(Mathf.Clamp(strength * 7f + aircraft.Airspeed, 0f, 50f)));
            cameraRig.Jolt(aircraft.Crashed ? 1f : strength * 0.1f);
        }

        private void Vibrate()
        {
            float power = Mathf.Max(aircraft.LiftPower, aircraft.EnginePower);
            float rolling = aircraft.NeedsRunway && aircraft.Grounded ? Mathf.Clamp01(aircraft.Airspeed / 15f) : 0f;
            cameraRig.vibration = Mathf.Clamp01(power + rolling);
            if (model == null) return;
            float size = vibration * (power + rolling), time = Time.time * 31f;
            model.localPosition = modelPosition + new Vector3(Mathf.PerlinNoise(time, 0f) - 0.5f, Mathf.PerlinNoise(0f, time) - 0.5f, 0f) * 2f * size;
            model.localRotation = Quaternion.Euler((Mathf.PerlinNoise(time, 5f) - 0.5f) * size * 60f, 0f, (Mathf.PerlinNoise(5f, time) - 0.5f) * size * 60f) * modelRotation;
        }
    }
}
