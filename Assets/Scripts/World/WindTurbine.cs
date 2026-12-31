using UnityEngine;
using UAVSimulator.EnvironmentSystem;

namespace UAVSimulator.WorldSystem
{
    // Turns into the wind and spins faster when the wind is stronger. Stands still in calm air.
    public sealed class WindTurbine : MonoBehaviour
    {
        public Transform rotor;
        [Tooltip("Degrees in a second at 10 m/s of wind.")]
        public float speed = 95f;
        private float now, direction;
        private bool started;

        private void Update()
        {
            Vector3 wind = EnvironmentWeather.Wind * EnvironmentWeather.MetresPerSecond;
            float wanted = Mathf.Clamp01((wind.magnitude - 1.2f) / 8.8f) * speed;
            if (wind.sqrMagnitude > 0.5f) {
                // The rotor is at -z, so +z points where the wind goes.
                float to = Mathf.Atan2(wind.x, wind.z) * Mathf.Rad2Deg;
                direction = started ? Mathf.MoveTowardsAngle(direction, to, Time.deltaTime * 2f) : to;
                if (!started) now = wanted;
                started = true;
                transform.rotation = Quaternion.Euler(0f, direction, 0f);
            }
            now = Mathf.MoveTowards(now, wanted, Time.deltaTime * 6f);
            rotor.Rotate(0f, 0f, now * Time.deltaTime, Space.Self);
        }
    }
}
