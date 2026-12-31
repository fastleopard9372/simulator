using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UAVSimulator.AnimationSystem;
using UAVSimulator.EnvironmentSystem;
using UAVSimulator.FlightPhysics;

namespace UAVSimulator.UI
{
    // The aircraft in the main menu. It stands on the launch pad in the free part of the screen and turns slowly;
    // dragging with a finger or the mouse shows it from every side.
    public sealed class AircraftDisplay : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Transform stand;
        public Camera view;
        [Range(0f, 1f)] public float propellerSpeed = 0.06f;
        [Tooltip("Degrees per second.")]
        public float turnSpeed = 9f;
        [Tooltip("Degrees when a finger moves across the whole screen.")]
        public float dragTurn = 300f;
        [Tooltip("Distance of the camera for every metre from the middle of the aircraft to its longest wing.")]
        public float cameraDistance = 3f;
        [Tooltip("Height of the point that keeps its place on the screen when the camera comes nearer, in metres.")]
        public float middleHeight = 0.6f;

        private const float RestSeconds = 2f;           // stands still after dragging
        private const float UsualShape = 16f / 9f;
        private readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
        private Vector3 middle, towardsCamera;
        private float usualView, shape, rest, distance, wantedDistance;
        private bool dragged;

        private void Awake()
        {
            usualView = view.fieldOfView;
            middle = stand.localPosition + Vector3.up * middleHeight;
            towardsCamera = (view.transform.localPosition - middle).normalized;
        }

        // Shows one aircraft from Assets/Resources/Aircraft. Returns null when it does not exist.
        public SimulationAircraft Show(string prefabName)
        {
            if (!models.ContainsKey(prefabName)) models[prefabName] = CreateModel(prefabName);
            foreach (KeyValuePair<string, GameObject> item in models) if (item.Value != null) item.Value.SetActive(item.Key == prefabName);
            GameObject model = models[prefabName];
            if (model == null) return null;
            wantedDistance = Reach(model) * cameraDistance;
            if (distance == 0f) distance = wantedDistance;
            return model.GetComponent<SimulationAircraft>();
        }

        // The real flight prefab with its physics switched off, so the menu always shows what will fly.
        private GameObject CreateModel(string prefabName)
        {
            GameObject prefab = Resources.Load<GameObject>("Aircraft/" + prefabName);
            if (prefab == null) { Debug.LogError("Missing Assets/Resources/Aircraft/" + prefabName + ".prefab"); return null; }
            GameObject model = (GameObject)Instantiate(prefab, stand, false);
            BoxCollider body = model.GetComponent<BoxCollider>();
            model.transform.localPosition = Vector3.down * (body.center.y - body.size.y * 0.5f);
            Rigidbody physics = model.GetComponent<Rigidbody>();
            physics.isKinematic = true;
            physics.interpolation = RigidbodyInterpolation.None;
            model.GetComponent<SimulationAircraft>().enabled = false;
            foreach (AircraftVisualRig rig in model.GetComponentsInChildren<AircraftVisualRig>()) rig.idleMotor = propellerSpeed;
            SurroundingReflections.LeaveOut(model);
            return model;
        }

        // Metres from the middle of the stand to the farthest wing tip or propeller.
        private float Reach(GameObject model)
        {
            float reach = 0.3f;                         // the camera stays outside of a very small aircraft
            foreach (MeshFilter part in model.GetComponentsInChildren<MeshFilter>()) {
                Bounds box = part.sharedMesh.bounds;
                for (int i = 0; i < 8; i++) {
                    Vector3 side = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
                    Vector3 corner = stand.InverseTransformPoint(part.transform.TransformPoint(box.center + Vector3.Scale(box.extents, side)));
                    reach = Mathf.Max(reach, new Vector2(corner.x, corner.z).magnitude);
                }
            }
            return reach;
        }

        private void Update()
        {
            rest -= Time.deltaTime;
            if (!dragged && rest <= 0f) stand.Rotate(0f, turnSpeed * Time.deltaTime, 0f);
            if (shape != view.aspect) FitView();
            distance = Mathf.Lerp(distance, wantedDistance, 1f - Mathf.Exp(-9f * Time.deltaTime));
            view.transform.localPosition = middle + towardsCamera * distance;
        }

        public void OnBeginDrag(PointerEventData finger) { dragged = true; }
        public void OnDrag(PointerEventData finger) { stand.Rotate(0f, -finger.delta.x / Screen.width * dragTurn, 0f); }
        public void OnEndDrag(PointerEventData finger) { dragged = false; rest = RestSeconds; }

        // A screen narrower than 16:9 shows the same width as 16:9, so long wings stay on the screen.
        private void FitView()
        {
            shape = view.aspect;
            float half = Mathf.Tan(usualView * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1f, UsualShape / shape);
            view.fieldOfView = Mathf.Atan(half) * 2f * Mathf.Rad2Deg;
        }
    }
}
