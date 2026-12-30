using UnityEngine;
using UAVSimulator.InputSystem;

namespace UAVSimulator.CameraSystem
{
    public sealed class PrototypeCameraRig : MonoBehaviour
    {
        public Transform target;
        public ControllerInputManager inputManager;
        [Tooltip("Points on the aircraft for the FPV and Belly cameras. Move them in the aircraft prefab.")]
        public Transform pilotView, bellyView;
        public float followDistance = 8f;
        public float fieldOfView = 65f;
        public float shake = 0f;
        [HideInInspector] public Vector3 groundPosition;     // where the "Ground" camera stands
        public int ModeIndex { get; private set; }
        public string ModeName { get { return names[ModeIndex]; } }
        public float ViewAngle { get { return cameraComponent.fieldOfView; } }
        private readonly string[] names = { "FPV", "Follow", "Ground", "Belly", "Free" };
        private Camera cameraComponent;
        private float nearDistance;
        private bool cameraSwitchHeld;

        private void Awake()
        {
            cameraComponent = GetComponent<Camera>();
            nearDistance = cameraComponent.nearClipPlane;
            groundPosition = transform.position;
            ModeIndex = 1;
        }

        private void Update()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.C)) NextMode();
            if (UnityEngine.Input.GetKey(KeyCode.Z)) Zoom(-Time.unscaledDeltaTime * 30f);
            if (UnityEngine.Input.GetKey(KeyCode.X)) Zoom(Time.unscaledDeltaTime * 30f);
            if (inputManager != null) {
                bool pressed = inputManager.Channels.camera > 0.7f;
                if (pressed && !cameraSwitchHeld) NextMode();
                cameraSwitchHeld = pressed;
            }
        }

        public void NextMode() { ModeIndex = (ModeIndex + 1) % names.Length; }
        public void Zoom(float amount) { fieldOfView = Mathf.Clamp(fieldOfView + amount, 35f, 95f); }

        // Moves to the right place at once, for example after a restart.
        public void Snap() { if (target != null) Place(1f, 1f); }

        private void LateUpdate()
        {
            if (target == null) return;
            cameraComponent.fieldOfView = Mathf.Lerp(cameraComponent.fieldOfView, fieldOfView,
                Time.unscaledDeltaTime * 5f);
            Place(Mathf.Clamp01(Time.unscaledDeltaTime * 7f), Mathf.Clamp01(Time.unscaledDeltaTime * 9f));
            if (shake > 0f) transform.position += new Vector3(
                (Mathf.PerlinNoise(Time.time * 13f, 0f) - 0.5f) * shake,
                (Mathf.PerlinNoise(0f, Time.time * 11f) - 0.5f) * shake, 0f);
        }

        // moveStep and turnStep run from 0 (stay) to 1 (jump there).
        private void Place(float moveStep, float turnStep)
        {
            // On the ground the belly camera is only a few centimetres above it.
            cameraComponent.nearClipPlane = ModeIndex == 3 ? 0.03f : nearDistance;
            // These two cameras are fixed to the aircraft, so they must not lag behind it.
            if (ModeIndex == 0) { Attach(pilotView, new Vector3(0f, 0.2f, 0.8f), Quaternion.identity); return; }
            if (ModeIndex == 3) { Attach(bellyView, new Vector3(0f, -0.15f, 0.5f), Quaternion.Euler(27f, 0f, 0f)); return; }
            Vector3 desired = transform.position;
            Vector3 lookAt = target.position + Vector3.up * 0.3f;
            if (ModeIndex == 1) {
                desired = target.position - target.forward * followDistance + Vector3.up * 3f;
                RaycastHit hit;
                if (Physics.Linecast(lookAt, desired, out hit) && hit.transform != target &&
                    !hit.transform.IsChildOf(target)) desired = hit.point + hit.normal * 0.25f;
            } else if (ModeIndex == 2) desired = groundPosition;
            else {
                Vector3 freeMove = new Vector3(
                    (UnityEngine.Input.GetKey(KeyCode.L) ? 1f : 0f) - (UnityEngine.Input.GetKey(KeyCode.J) ? 1f : 0f),
                    (UnityEngine.Input.GetKey(KeyCode.O) ? 1f : 0f) - (UnityEngine.Input.GetKey(KeyCode.U) ? 1f : 0f),
                    (UnityEngine.Input.GetKey(KeyCode.I) ? 1f : 0f) - (UnityEngine.Input.GetKey(KeyCode.K) ? 1f : 0f));
                desired += freeMove * Time.unscaledDeltaTime * 8f;
                moveStep = 1f;
            }
            transform.position = Vector3.Lerp(transform.position, desired, moveStep);
            Vector3 direction = lookAt - transform.position;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(direction.normalized, Vector3.up), turnStep);
        }

        private void Attach(Transform point, Vector3 position, Quaternion rotation)
        {
            transform.position = point != null ? point.position : target.TransformPoint(position);
            transform.rotation = point != null ? point.rotation : target.rotation * rotation;
        }
    }
}
