using UnityEngine;
using UAVSimulator.InputSystem;

namespace UAVSimulator.CameraSystem
{
    public sealed class PrototypeCameraRig : MonoBehaviour
    {
        public Transform target;
        public ControllerInputManager inputManager;
        public float followDistance = 8f;
        public float fieldOfView = 65f;
        public float shake = 0f;
        public int ModeIndex { get; private set; }
        public string ModeName { get { return names[ModeIndex]; } }
        private readonly string[] names = { "FPV", "Follow", "Ground", "Mounted", "Free" };
        private Camera cameraComponent;
        private Vector3 groundPosition;
        private bool cameraSwitchHeld;

        private void Awake()
        {
            cameraComponent = GetComponent<Camera>();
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

        private void LateUpdate()
        {
            if (target == null) return;
            cameraComponent.fieldOfView = Mathf.Lerp(cameraComponent.fieldOfView, fieldOfView,
                Time.unscaledDeltaTime * 5f);
            Vector3 desired = transform.position;
            Vector3 lookAt = target.position + Vector3.up * 0.3f;
            if (ModeIndex == 0) {
                desired = target.TransformPoint(new Vector3(0f, 0.2f, 0.8f));
                lookAt = desired + target.forward * 15f;
            } else if (ModeIndex == 1) {
                desired = target.position - target.forward * followDistance + Vector3.up * 3f;
                RaycastHit hit;
                if (Physics.Linecast(lookAt, desired, out hit) && hit.transform != target &&
                    !hit.transform.IsChildOf(target)) desired = hit.point + hit.normal * 0.25f;
            } else if (ModeIndex == 2) desired = groundPosition;
            else if (ModeIndex == 3) {
                desired = target.TransformPoint(new Vector3(0f, -0.15f, 0.5f));
                lookAt = desired + target.TransformDirection(new Vector3(0f, -0.5f, 1f)) * 15f;
            } else {
                Vector3 freeMove = new Vector3(
                    (UnityEngine.Input.GetKey(KeyCode.L) ? 1f : 0f) - (UnityEngine.Input.GetKey(KeyCode.J) ? 1f : 0f),
                    (UnityEngine.Input.GetKey(KeyCode.O) ? 1f : 0f) - (UnityEngine.Input.GetKey(KeyCode.U) ? 1f : 0f),
                    (UnityEngine.Input.GetKey(KeyCode.I) ? 1f : 0f) - (UnityEngine.Input.GetKey(KeyCode.K) ? 1f : 0f));
                desired += freeMove * Time.unscaledDeltaTime * 8f;
            }
            float speed = ModeIndex == 4 ? 1f : Mathf.Clamp01(Time.unscaledDeltaTime * 7f);
            transform.position = Vector3.Lerp(transform.position, desired, speed);
            Vector3 direction = lookAt - transform.position;
            if (direction.sqrMagnitude > 0.001f) {
                Quaternion rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, rotation,
                    Mathf.Clamp01(Time.unscaledDeltaTime * 9f));
            }
            if (shake > 0f) transform.position += new Vector3(
                (Mathf.PerlinNoise(Time.time * 13f, 0f) - 0.5f) * shake,
                (Mathf.PerlinNoise(0f, Time.time * 11f) - 0.5f) * shake, 0f);
        }
    }
}
