using UnityEngine;
using UnityEngine.Rendering;

namespace UAVSimulator.EnvironmentSystem
{
    // Lets the aircraft mirror the ground and the buildings around it. Without this it only mirrors the sky and looks like plastic.
    // Low: only the sky. Medium: one picture, and a new one when the light changes. High: also new pictures during the flight.
    public sealed class SurroundingReflections : MonoBehaviour
    {
        private const int AircraftLayer = 8;             // free layer, so the aircraft does not mirror itself
        private const float NextPictureAfter = 10f;      // metres, only on High
        private static readonly Vector3 OutOfUse = Vector3.up * 5000f;
        private ReflectionProbe shown, next;
        private EnvironmentWeather weather;
        private MobileGraphicsPreset preset;
        private DayPhase phase;
        private Vector3 place;
        private int picture;

        public static SurroundingReflections AddTo(GameObject craft, EnvironmentWeather weather)
        {
            SurroundingReflections reflections = craft.AddComponent<SurroundingReflections>();
            reflections.weather = weather;
            return reflections;
        }

        // Aircraft in the picture would mirror themselves, so they are left out of it.
        public static void LeaveOut(GameObject craft)
        {
            foreach (Renderer part in craft.GetComponentsInChildren<Renderer>(true)) part.gameObject.layer = AircraftLayer;
        }

        private void Start()
        {
            LeaveOut(gameObject);
            Take();
        }

        private void Update()
        {
            if (weather != null && (weather.graphicsPreset != preset || weather.phase != phase)) Take();
            else if (next != null) { if (next.IsFinishedRendering(picture)) Show(); }
            else if (preset == MobileGraphicsPreset.High && (transform.position - place).magnitude > NextPictureAfter) Take();
        }

        private void Take()
        {
            preset = weather == null ? MobileGraphicsPreset.Medium : weather.graphicsPreset;
            phase = weather == null ? DayPhase.Day : weather.phase;
            place = transform.position;
            if (next != null) Destroy(next.gameObject);
            next = null;
            if (preset == MobileGraphicsPreset.Low) {
                Remove(shown);
                shown = null;
                return;
            }
            next = NewProbe();
            picture = next.RenderProbe();
        }

        // The old picture is used until the new one is ready.
        private void Show()
        {
            Remove(shown);
            shown = next;
            shown.center = Vector3.zero;
            next = null;
        }

        // Deleting a probe that is still in use makes the aircraft black for one frame.
        private static void Remove(ReflectionProbe probe)
        {
            if (probe == null) return;
            probe.center = OutOfUse;
            Destroy(probe.gameObject, 0.5f);
        }

        // Every picture gets its own probe, because in Unity 5.6 the second picture of a probe is black.
        private ReflectionProbe NewProbe()
        {
            GameObject holder = new GameObject("Reflections");
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = Vector3.up * 0.6f;
            ReflectionProbe probe = holder.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.hdr = false;                           // half the memory, and every phone can do it
            probe.resolution = 128;
            probe.size = Vector3.one * 8f;
            probe.center = OutOfUse;
            probe.nearClipPlane = 0.1f;
            probe.farClipPlane = 150f;
            probe.shadowDistance = 0f;
            probe.cullingMask = ~(1 << AircraftLayer);
            return probe;
        }
    }
}
