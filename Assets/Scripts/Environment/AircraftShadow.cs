using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UAVSimulator.FlightPhysics;

namespace UAVSimulator.EnvironmentSystem
{
    // Shadow of the aircraft on the ground. The shaders of the world do not receive the shadows of Unity, which are expensive on a phone,
    // so the aircraft is drawn a second time, laid flat on the ground along the sunlight.
    public sealed class AircraftShadow : MonoBehaviour
    {
        private const float FadeFrom = 25f, FadeTo = 80f;           // metres above the ground
        private const float SoftHeight = 2.5f;                      // under clouds only the ground just below the aircraft gets darker
        private static readonly Color SoftColour = new Color(0.62f, 0.63f, 0.66f);

        private struct Part { public Mesh mesh; public Transform place; public Renderer shown; }

        private readonly List<Part> parts = new List<Part>();
        private SimulationAircraft aircraft;
        private Material material;
        private Mesh joined;
        private Transform model;

        public static AircraftShadow AddTo(SimulationAircraft craft)
        {
            Material look = Resources.Load<Material>("Effects/AircraftShadow");
            if (look == null) { Debug.LogWarning("Missing Assets/Resources/Effects/AircraftShadow.mat"); return null; }
            AircraftShadow shadow = craft.gameObject.AddComponent<AircraftShadow>();
            shadow.aircraft = craft;
            shadow.material = new Material(look);
            shadow.Collect();
            return shadow;
        }

        // All fixed parts become one mesh. Propellers stay separate and are left out while they are only a blur.
        private void Collect()
        {
            model = transform.Find("Model");
            if (model == null) model = transform;
            List<CombineInstance> fixedParts = new List<CombineInstance>();
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>()) {
                string name = filter.name;
                if (filter.sharedMesh == null || name == "Glow" || name.EndsWith("blur") || name.StartsWith("Light") || name.StartsWith("Strobe")) continue;
                Part part = new Part();
                part.mesh = filter.sharedMesh; part.place = filter.transform; part.shown = filter.GetComponent<Renderer>();
                if (name.Contains("Propeller") || !filter.sharedMesh.isReadable) { parts.Add(part); continue; }
                for (int i = 0; i < filter.sharedMesh.subMeshCount; i++) {
                    CombineInstance piece = new CombineInstance();
                    piece.mesh = filter.sharedMesh; piece.subMeshIndex = i;
                    piece.transform = model.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    fixedParts.Add(piece);
                }
            }
            if (fixedParts.Count == 0) return;
            joined = new Mesh();
            joined.name = "Shadow of " + name;
            joined.CombineMeshes(fixedParts.ToArray(), true, true);
        }

        private void LateUpdate()
        {
            if (aircraft.GroundDistance > FadeTo) return;
            Color shade = Shader.GetGlobalColor("_UavShadowColor");
            Vector3 toSun = Shader.GetGlobalVector("_UavSunDirection");
            bool soft = shade.grayscale > 0.8f || toSun.y < 0.12f;
            Color colour = Color.Lerp(shade, Color.white, Mathf.InverseLerp(FadeFrom, FadeTo, aircraft.GroundDistance));
            if (soft) { toSun = Vector3.up; colour = Color.Lerp(SoftColour, Color.white, aircraft.GroundDistance / SoftHeight); }
            if (colour.r > 0.99f) return;
            RaycastHit hit;
            if (!Physics.Raycast(transform.position, -toSun, out hit, FadeTo * 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.5f) return;
            material.color = colour;
            Matrix4x4 flat = Flat(hit.point + hit.normal * 0.02f, hit.normal, toSun);
            if (joined != null) Draw(joined, flat * model.localToWorldMatrix);
            foreach (Part part in parts) if (part.shown == null || part.shown.enabled) Draw(part.mesh, flat * part.place.localToWorldMatrix);
        }

        private void Draw(Mesh mesh, Matrix4x4 place)
        {
            for (int i = 0; i < mesh.subMeshCount; i++) Graphics.DrawMesh(mesh, place, material, 0, null, i, null, ShadowCastingMode.Off, false);
        }

        // Moves every point along the light until it lies in the plane.
        private static Matrix4x4 Flat(Vector3 point, Vector3 normal, Vector3 light)
        {
            Vector3 way = light / Vector3.Dot(light, normal);
            float far = Vector3.Dot(point, normal);
            Matrix4x4 m = Matrix4x4.identity;
            m.SetRow(0, new Vector4(1f - way.x * normal.x, -way.x * normal.y, -way.x * normal.z, way.x * far));
            m.SetRow(1, new Vector4(-way.y * normal.x, 1f - way.y * normal.y, -way.y * normal.z, way.y * far));
            m.SetRow(2, new Vector4(-way.z * normal.x, -way.z * normal.y, 1f - way.z * normal.z, way.z * far));
            return m;
        }

        private void OnDestroy()
        {
            if (material != null) Destroy(material);
            if (joined != null) Destroy(joined);
        }
    }
}
