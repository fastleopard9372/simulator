using UnityEngine;
using UAVSimulator.EnvironmentSystem;

namespace UAVSimulator.WorldSystem
{
    // The cloth of a wind sock: it points where the wind goes, hangs down in calm air and is stiff from 8 m/s.
    // Its mesh has rings of points along +z; every ring is turned a little more than the one before.
    public sealed class WindSock : MonoBehaviour
    {
        public int rings = 7, pointsOnRing = 10;
        public float length = 3.4f;
        [Tooltip("Farther away than this, in metres, the cloth stands still.")]
        public float range = 500f;
        private Mesh mesh;
        private Vector3[] rest, points;
        private float strength, direction;

        private void Start()
        {
            mesh = GetComponent<MeshFilter>().mesh;                 // an own copy
            mesh.MarkDynamic();
            rest = mesh.vertices;
            points = new Vector3[rest.Length];
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * length * 2.2f);
        }

        private void Update()
        {
            Camera view = Camera.main;
            if (view == null || (view.transform.position - transform.position).sqrMagnitude > range * range) return;
            Vector3 wind = EnvironmentWeather.Wind * EnvironmentWeather.MetresPerSecond;
            strength = Mathf.Lerp(strength, wind.magnitude, Time.deltaTime * 1.5f);
            if (strength > 0.2f) direction = Mathf.LerpAngle(direction, Mathf.Atan2(wind.x, wind.z) * Mathf.Rad2Deg, Time.deltaTime * 1.5f);
            transform.rotation = Quaternion.Euler(0f, direction + 6f * Mathf.Sin(Time.time * 1.7f), 0f);
            float droop = Mathf.Lerp(82f, 4f, Mathf.Clamp01(strength / 8f)), step = length / (rings - 1);
            Vector3 middle = Vector3.zero;
            for (int r = 0; r < rings; r++) {
                float part = (float)r / (rings - 1), flutter = Mathf.Sin(Time.time * (4f + strength) - part * 5f) * part * Mathf.Min(9f, strength * 1.6f);
                Quaternion turn = Quaternion.Euler(droop * Mathf.Min(1f, part * 2.2f) + flutter, flutter * 0.7f, 0f);
                if (r > 0) middle += turn * Vector3.forward * step;
                for (int k = 0; k < pointsOnRing; k++) {
                    int i = r * pointsOnRing + k;
                    points[i] = middle + turn * new Vector3(rest[i].x, rest[i].y, 0f);
                }
            }
            mesh.vertices = points;
        }

        private void OnDestroy() { Destroy(mesh); }
    }
}
