using UnityEngine;

namespace UAVSimulator.EnvironmentSystem
{
    public sealed class CloudDrift : MonoBehaviour
    {
        private Vector3 start;
        private void Start() { start = transform.position; }
        private void Update()
        {
            transform.position += EnvironmentWeather.Wind * Time.deltaTime * 0.4f;
            if ((transform.position - start).sqrMagnitude > 300f * 300f)
                transform.position = start;
        }
    }
}
