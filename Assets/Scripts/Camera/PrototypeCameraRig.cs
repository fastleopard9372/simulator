using UnityEngine;
using UAVSimulator.InputSystem;

namespace UAVSimulator.CameraSystem
{
    public sealed class PrototypeCameraRig : MonoBehaviour
    {
        private const float FastSpeed = 25f;            // m/s at which the speed effects are complete

        public Transform target;
        public ControllerInputManager inputManager;
        [Tooltip("Points on the aircraft for the FPV and Belly cameras. Move them in the aircraft prefab.")]
        public Transform pilotView, bellyView;
        public float followDistance = 6f;
        public float fieldOfView = 65f;
        [Tooltip("Strength of vibration and impact shake. 0 switches both off.")]
        public float shake = 1f;
        [HideInInspector] public Vector3 groundPosition;     // where the "Ground" camera stands
        [HideInInspector] public float vibration;            // 0 to 1, set by the effects of the aircraft
        public int ModeIndex { get; private set; }
        public string ModeName { get { return names[ModeIndex]; } }
        public float ViewAngle { get { return cameraComponent.fieldOfView; } }
        private readonly string[] names = { "FPV", "Follow", "Ground", "Belly", "Free" };
        private Camera cameraComponent;
        private Rigidbody body;
        private Vector3 course = Vector3.forward;            // smoothed direction in which the aircraft points
        private float nearDistance, jolt, bank;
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

        public void NextMode() { ModeIndex = (ModeIndex + 1) % names.Length; Snap(); }
        public void Zoom(float amount) { fieldOfView = Mathf.Clamp(fieldOfView + amount, 35f, 95f); }

        // Shakes the picture after an impact. strength 1 is a crash.
        public void Jolt(float strength) { jolt = Mathf.Max(jolt, Mathf.Clamp01(strength)); }

        // Moves to the right place at once, for example after a restart.
        public void Snap() { if (target != null) Place(1f, 1f); }

        private float Speed01 { get { return body == null ? 0f : Mathf.Clamp01(body.velocity.magnitude / FastSpeed); } }

        // Part of the way to go in this frame. Looks the same at any frame rate.
        private static float Step(float perSecond) { return 1f - Mathf.Exp(-perSecond * Time.deltaTime); }

        private void LateUpdate()
        {
            if (target == null) return;
            if (body == null) body = target.GetComponent<Rigidbody>();
            Place(Step(8f), Step(4f));
            cameraComponent.fieldOfView = Mathf.Lerp(cameraComponent.fieldOfView, WantedView(), Step(4f));
            Shake();
        }

        // Wider at high speed. The camera on the ground zooms in on a distant aircraft.
        private float WantedView()
        {
            if (ModeIndex != 2) return Mathf.Min(100f, fieldOfView + 9f * Speed01);
            float distance = Vector3.Distance(transform.position, target.position);
            return Mathf.Clamp(Mathf.Atan(6f / Mathf.Max(1f, distance)) * 2f * Mathf.Rad2Deg, 14f, fieldOfView);
        }

        private void Shake()
        {
            jolt = Mathf.MoveTowards(jolt, 0f, Time.deltaTime * 2.2f);
            float degrees = shake * (vibration * 0.12f + Speed01 * 0.1f + jolt * jolt * 5f);
            if (degrees <= 0f || Time.deltaTime <= 0f) return;
            float time = Time.time * 17f;
            transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(time, 0f) - 0.5f) * degrees,
                (Mathf.PerlinNoise(0f, time) - 0.5f) * degrees, (Mathf.PerlinNoise(time, time) - 0.5f) * degrees);
        }

        // moveStep and turnStep run from 0 (stay) to 1 (jump there).
        private void Place(float moveStep, float turnStep)
        {
            // On the ground the belly camera is only a few centimetres above it.
            cameraComponent.nearClipPlane = ModeIndex == 3 ? 0.03f : nearDistance;
            // These two cameras are carried by the aircraft, so they must not lag behind it.
            if (ModeIndex == 0) { Attach(pilotView, new Vector3(0f, 0.2f, 0.8f), Quaternion.identity); return; }
            if (ModeIndex == 3) { Attach(bellyView, new Vector3(0f, -0.15f, 0.5f), Quaternion.Euler(35f, 0f, 0f)); Gimbal(); return; }
            Vector3 lookAt = target.position + Vector3.up * 0.3f;
            if (ModeIndex == 1) lookAt = Follow(moveStep, turnStep);
            else if (ModeIndex == 2) transform.position = groundPosition;
            else transform.position += FreeMove() * Time.unscaledDeltaTime * 8f;
            Vector3 direction = lookAt - transform.position;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(0f, 0f, ModeIndex == 1 ? bank : 0f);
        }

        // Behind the aircraft. It follows the direction, but not the nodding and rolling, so every lean is easy to see.
        private Vector3 Follow(float moveStep, float turnStep)
        {
            Vector3 ahead = Vector3.ProjectOnPlane(target.forward, Vector3.up);
            if (ahead.sqrMagnitude > 0.05f) course = turnStep >= 1f ? ahead.normalized : Vector3.Slerp(course, ahead.normalized, turnStep);
            float roll = Mathf.DeltaAngle(0f, target.eulerAngles.z);
            bank = Mathf.Lerp(bank, Mathf.Abs(roll) < 80f ? roll * 0.15f : 0f, turnStep);
            Vector3 lookAt = target.position + Vector3.up * followDistance * 0.11f;
            Vector3 desired = target.position - course * followDistance + Vector3.up * followDistance * 0.34f;
            RaycastHit hit;
            if (Physics.Linecast(lookAt, desired, out hit) && hit.transform != target && !hit.transform.IsChildOf(target))
                desired = hit.point + hit.normal * 0.25f;
            transform.position = Vector3.Lerp(transform.position, desired, moveStep);
            return lookAt;
        }

        private static Vector3 FreeMove()
        {
            return new Vector3(
                (UnityEngine.Input.GetKey(KeyCode.L) ? 1f : 0f) - (UnityEngine.Input.GetKey(KeyCode.J) ? 1f : 0f),
                (UnityEngine.Input.GetKey(KeyCode.O) ? 1f : 0f) - (UnityEngine.Input.GetKey(KeyCode.U) ? 1f : 0f),
                (UnityEngine.Input.GetKey(KeyCode.I) ? 1f : 0f) - (UnityEngine.Input.GetKey(KeyCode.K) ? 1f : 0f));
        }

        private void Attach(Transform point, Vector3 position, Quaternion rotation)
        {
            transform.position = point != null ? point.position : target.TransformPoint(position);
            transform.rotation = point != null ? point.rotation : target.rotation * rotation;
        }

        // The belly camera hangs in a gimbal, as on a real camera drone: its picture stays level while the aircraft leans,
        // and the pilot tilts it between straight ahead and straight down.
        private void Gimbal()
        {
            Quaternion view = Quaternion.Inverse(target.rotation) * transform.rotation;
            float down = Mathf.DeltaAngle(0f, view.eulerAngles.x);
            float tilt = inputManager != null ? inputManager.Channels.cameraTilt : 0f;
            view *= Quaternion.AngleAxis(tilt * (tilt > 0f ? 90f - down : down), Vector3.right);
            Vector3 lean = target.eulerAngles;
            transform.rotation = target.rotation * Quaternion.AngleAxis(-Levelled(lean.z), Vector3.forward) *
                Quaternion.AngleAxis(-Levelled(lean.x), Vector3.right) * view;
        }

        // How much of a lean the gimbal takes away: all of it up to 50 degrees, then less and less, and nothing upside down.
        private static float Levelled(float degrees)
        {
            float lean = Mathf.DeltaAngle(0f, degrees), size = Mathf.Abs(lean);
            return size <= 50f ? lean : Mathf.Sign(lean) * 50f * (180f - size) / 130f;
        }
    }
}
