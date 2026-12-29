using System.Collections.Generic;
using UnityEngine;

namespace UAVSimulator.EnvironmentSystem
{
    // Keeps the original simulation colliders and physics while changing only renderers.
    public sealed class LicensedVisualIntegration : MonoBehaviour
    {
        private sealed class Replacement
        {
            public Renderer[] original;
            public LODGroup[] lodGroups;
            public GameObject detail;
        }

        private readonly List<Replacement> replacements = new List<Replacement>();

        public void Build(string sceneName, GameObject craft, int aircraftIndex)
        {
            replacements.Clear();
            string aircraftModel = aircraftIndex == 0 ? "CameraDrone" :
                aircraftIndex == 4 ? "SurveyDrone" : aircraftIndex == 7 ? "VtolDrone" : null;
            if (aircraftModel != null) Add(craft.transform, aircraftModel, true);

            if (sceneName == "ModernCity") {
                Add(FindAt("Building", -130f, -130f), "CityBuilding", false);
                Add(FindAt("Building", 130f, 130f), "CityBuilding", false);
            } else if (sceneName == "CivilianAirport") {
                Add(FindAt("Hangar", 115f, -100f), "AircraftHangar", false);
                Add(FindAt("Hangar", 115f, -5f), "AircraftHangar", false);
                Add(FindAt("Hangar", 115f, 90f), "AircraftHangar", false);
                Add(FindAt("Control tower with collider", -90f, -30f), "ControlTower", false);
            }
            ApplyQuality();
        }

        public void ApplyQuality()
        {
            bool detailed = UAVSimulator.UI.SimulatorSettings.Graphics > 0;
            foreach (Replacement replacement in replacements) {
                if (detailed)
                    foreach (LODGroup group in replacement.lodGroups) if (group != null) group.enabled = false;
                foreach (Renderer renderer in replacement.original) if (renderer != null) renderer.enabled = !detailed;
                if (!detailed)
                    foreach (LODGroup group in replacement.lodGroups) if (group != null) group.enabled = true;
                if (replacement.detail != null) replacement.detail.SetActive(detailed);
            }
        }

        private void Add(Transform source, string name, bool aircraft)
        {
            if (source == null) return;
            GameObject prefab = Resources.Load<GameObject>("VisualUpgrades/" + name);
            if (prefab == null) { Debug.LogWarning("Licensed visual missing: " + name); return; }
            Renderer[] original = source.GetComponentsInChildren<Renderer>(true);
            if (original.Length == 0) return;
            Bounds originalBounds = BoundsOf(original);
            GameObject detail = (GameObject)Instantiate(prefab, source.position, source.rotation);
            detail.name = name + " licensed visual";
            if (aircraft) detail.transform.SetParent(source, true);
            Renderer[] newRenderers = detail.GetComponentsInChildren<Renderer>(true);
            if (newRenderers.Length == 0) { Destroy(detail); return; }
            Bounds newBounds = BoundsOf(newRenderers);
            float denominator = aircraft ? newBounds.size.x : newBounds.size.y;
            float numerator = aircraft ? originalBounds.size.x : originalBounds.size.y;
            if (denominator > 0.001f) detail.transform.localScale *= numerator / denominator;
            newBounds = BoundsOf(newRenderers);
            detail.transform.position += originalBounds.center - newBounds.center;
            Replacement replacement = new Replacement();
            replacement.original = original;
            replacement.lodGroups = source.GetComponentsInChildren<LODGroup>(true);
            replacement.detail = detail;
            replacements.Add(replacement);
        }

        private static Bounds BoundsOf(Renderer[] renderers)
        {
            Bounds result = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) result.Encapsulate(renderers[i].bounds);
            return result;
        }

        private static Transform FindAt(string name, float x, float z)
        {
            foreach (Transform candidate in FindObjectsOfType<Transform>())
                if (candidate.name == name && Mathf.Abs(candidate.position.x - x) < 0.1f &&
                    Mathf.Abs(candidate.position.z - z) < 0.1f) return candidate;
            return null;
        }
    }
}
