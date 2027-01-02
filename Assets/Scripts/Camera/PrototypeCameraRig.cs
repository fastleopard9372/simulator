using UnityEngine;
using UAVSimulator.InputSystem;

namespace UAVSimulator.CameraSystem
{
    // Onboard: the camera under the aircraft, as a real pilot sees it on the remote control. Fpv: from the nose.
    // Free: only with the keyboard.
    public enum CameraView { Onboard, Fpv, Follow, Ground, Free }

    public sealed class PrototypeCameraRig : MonoBehaviour
    {
        private const float FastSpeed = 25f;            // m/s at which the speed effects are complete
        private const float TiltUp = 25f, TiltDown = 90f;       // degrees, as on usual camera drones
        private const float UsualAngle = 65f;           // field of view that counts as 1x
        // Inertia of the onboard camera in its gimbal. 0 switches each of them off.
        private const float SoftTurn = 0.16f;           // seconds in which the camera follows the stick, with a soft start and stop
        private const float TurnDelay = 0.12f;          // seconds by which the camera is late when the aircraft turns
        private const float MostDelay = 15f;            // degrees
        private const float TipOver = 0.012f;           // degrees by which the horizon tips for each degree per second of a quick lean
        private const float FpvTurn = 90f;              // degrees to each side. The onboard camera turns all the way round
        private static readonly string[] Names = { "Onboard", "FPV", "Follow", "Ground", "Free" };

        public Transform target;
        public ControllerInputManager inputManager;
        [Tooltip("Points on the aircraft for the FPV and Onboard cameras. Move them in the aircraft prefab.")]
        public Transform pilotView, bellyView;
        public float followDistance = 6f;
        public float fieldOfView = 65f;
        [Tooltip("The onboard camera has a longer lens than the others. 0.8 = the picture is 0.8 times as wide.")]
        public float onboardLens = 0.8f;
        [Tooltip("Strength of vibration and impact shake. 0 switches both off.")]
        public float shake = 1f;
        [HideInInspector] public Vector3 groundPosition;     // where the "Ground" camera stands
        [HideInInspector] public float vibration;            // 0 to 1, set by the effects of the aircraft
        [HideInInspector] public float groundDistance = 100f;       // metres below the aircraft

        public CameraView View { get; private set; }
        public string ModeName { get { return Names[(int)View]; } }
        // Which views the pilot can choose, in the order of CameraView. CAMERA_VIEWS in the settings file.
        private bool[] allowed = { true, true, true, true, true };
        // The picture of a real camera, for the views Onboard and FPV.
        public CameraPicture Picture { get; private set; }
        public float ZoomFactor { get { return UsualAngle / fieldOfView; } }
        // Degrees below the horizon at which the onboard camera looks. 90 = straight down. FPV: below the nose.
        public float Tilt { get; private set; }
        // Degrees to the right of the nose, -180 to 180.
        public float Turn { get { return Mathf.DeltaAngle(0f, turnNow); } }
        // False while the pilot has turned the camera to a side.
        public bool LooksAhead { get { return !IsCarried || Mathf.Abs(Mathf.DeltaAngle(0f, look[(int)View].x)) < 0.5f; } }
        public bool IsCarried { get { return View == CameraView.Fpv || View == CameraView.Onboard; } }

        private Camera cameraComponent;
        private Rigidbody body;
        private Vector3 course = Vector3.forward;            // smoothed direction in which the aircraft points
        private readonly Vector2[] look = new Vector2[Names.Length];       // for each view: degrees to the right and down from its usual direction
        private float jolt, bank, tiltNow, turnNow, angle = 65f;
        private bool realPicture = true;
        private float tiltSpeed, turnSpeed;                  // of the camera in its gimbal
        private float late, lateSpeed, heading;              // degrees by which the camera is behind a turn of the aircraft
        private Vector2 leanBefore, tip, tipSpeed;           // forwards and sideways: lean of the aircraft, and what the gimbal does not take away

        private void Awake()
        {
            cameraComponent = GetComponent<Camera>();
            groundPosition = transform.position;
            Picture = gameObject.AddComponent<CameraPicture>();
        }

        // on: lens, exposure, noise and the other effects of a real camera. detail: also the ones that need more time.
        public void SetPicture(bool on, bool detail)
        {
            realPicture = on;
            Picture.detail = detail;
            Picture.Choose(View, on);
            cameraComponent.fieldOfView = Picture.Wider(angle);
        }

        private bool Keyboard { get { return inputManager != null && inputManager.UsesKeyboard; } }

        private void Update()
        {
            if (inputManager != null) {
                // The button of the remote control first turns the camera back to the front.
                if (inputManager.CameraPressed) { if (LooksAhead || Keyboard) NextMode(); else LookAhead(); }
                if (IsCarried && Time.timeScale > 0f) Look(inputManager.Channels);
                inputManager.CameraLook = look[(int)CameraView.Onboard];
            }
            if (!Keyboard) return;
            if (UnityEngine.Input.GetKey(KeyCode.Z)) Zoom(-Time.unscaledDeltaTime * 30f);
            if (UnityEngine.Input.GetKey(KeyCode.X)) Zoom(Time.unscaledDeltaTime * 30f);
        }

        public void Show(CameraView view) { View = view; Picture.Choose(view, realPicture); Snap(); }

        // ---- which views there are ----

        public static string[] ViewNames { get { return Names; } }
        public void Allow(bool[] views) { allowed = views; }
        public bool Has(CameraView view) { return allowed[(int)view] && (view != CameraView.Free || Keyboard); }
        public int ViewCount { get { int count = 0; for (int i = 0; i < Names.Length; i++) if (Has((CameraView)i)) count++; return count; } }

        // The next view that the pilot can choose, after this one. The same one again when there is no other.
        public CameraView After(CameraView view)
        {
            for (int i = 1; i <= Names.Length; i++) {
                CameraView next = (CameraView)(((int)view + i) % Names.Length);
                if (Has(next)) return next;
            }
            return CameraView.Onboard;
        }

        public void NextMode()
        {
            CameraView next = After(View);
            if (next != View) Show(next);
        }

        public void Zoom(float amount) { fieldOfView = Mathf.Clamp(fieldOfView + amount, 35f, 95f); }

        // The camera of this view looks again in its usual direction.
        public void LookAhead() { look[(int)View] = Vector2.zero; }

        private void Look(SimulatorChannels channels)
        {
            if (channels.lookAhead) { LookAhead(); return; }
            Vector2 wish = look[(int)View] + new Vector2(channels.lookRight, channels.lookDown);
            wish.x = View == CameraView.Fpv ? Mathf.Clamp(wish.x, -FpvTurn, FpvTurn) : Mathf.DeltaAngle(0f, wish.x);
            wish.y = Mathf.Clamp(wish.y, -TiltUp - RestTilt, TiltDown - RestTilt);
            look[(int)View] = wish;
        }

        // For a new flight.
        public void Restart()
        {
            for (int i = 0; i < look.Length; i++) look[i] = Vector2.zero;
            Snap();
        }

        // Shakes the picture after an impact. strength 1 is a crash.
        public void Jolt(float strength) { jolt = Mathf.Max(jolt, Mathf.Clamp01(strength)); }

        // Moves to the right place at once, for example after a restart.
        public void Snap()
        {
            if (target == null) return;
            tiltSpeed = turnSpeed = late = lateSpeed = 0f; tip = tipSpeed = Vector2.zero;
            heading = target.eulerAngles.y; leanBefore = Lean();
            Aim(true);
            Place(1f, 1f);
            angle = WantedView();
            cameraComponent.fieldOfView = Picture.Wider(angle);
        }

        private float Speed01 { get { return body == null ? 0f : Mathf.Clamp01(body.velocity.magnitude / FastSpeed); } }

        // Part of the way to go in this frame. Looks the same at any frame rate.
        private static float Step(float perSecond) { return 1f - Mathf.Exp(-perSecond * Time.deltaTime); }

        private void LateUpdate()
        {
            if (target == null) return;
            if (body == null) body = target.GetComponent<Rigidbody>();
            Aim(false);
            Inertia();
            Place(Step(8f), Step(4f));
            angle = Mathf.Lerp(angle, WantedView(), Step(4f));
            cameraComponent.fieldOfView = Picture.Wider(angle);
            Shake();
            Picture.Show(vibration, Vector3.Distance(transform.position, groundPosition), groundDistance);
        }

        // Wider at high speed. The onboard camera has a fixed lens, and the camera on the ground zooms in on a distant aircraft.
        private float WantedView()
        {
            if (View == CameraView.Onboard) return fieldOfView * onboardLens;
            if (View != CameraView.Ground) return Mathf.Min(100f, fieldOfView + 9f * Speed01);
            float distance = Vector3.Distance(transform.position, target.position);
            return Mathf.Clamp(Mathf.Atan(6f / Mathf.Max(1f, distance)) * 2f * Mathf.Rad2Deg, 6f, fieldOfView);
        }

        private void Shake()
        {
            jolt = Mathf.MoveTowards(jolt, 0f, Time.deltaTime * 2.2f);
            // The gimbal takes away most of the vibration.
            float degrees = shake * ((vibration * 0.12f + Speed01 * 0.1f) * (View == CameraView.Onboard ? 0.25f : 1f) + jolt * jolt * 5f);
            if (degrees <= 0f || Time.deltaTime <= 0f) return;
            float time = Time.time * 17f;
            transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(time, 0f) - 0.5f) * degrees,
                (Mathf.PerlinNoise(0f, time) - 0.5f) * degrees, (Mathf.PerlinNoise(time, time) - 0.5f) * degrees);
        }

        // moveStep and turnStep run from 0 (stay) to 1 (jump there).
        private void Place(float moveStep, float turnStep)
        {
            // On the ground the cameras of the aircraft are only a few centimetres above it. Higher up a larger distance keeps far things steady.
            cameraComponent.nearClipPlane = IsCarried ? Mathf.Clamp(groundDistance * 0.4f, 0.04f, 0.3f) : 0.3f;
            // These two cameras are carried by the aircraft, so they must not lag behind it.
            if (View == CameraView.Fpv) { Attach(pilotView, new Vector3(0f, 0.2f, 0.8f), Quaternion.identity); transform.rotation *= Aimed; return; }
            if (View == CameraView.Onboard) { Attach(bellyView, new Vector3(0f, -0.15f, 0.5f), Quaternion.Euler(5f, 0f, 0f)); Gimbal(); return; }
            Vector3 lookAt = target.position + Vector3.up * 0.3f;
            if (View == CameraView.Follow) lookAt = Follow(moveStep, turnStep);
            else if (View == CameraView.Ground) transform.position = groundPosition;
            else transform.position += FreeMove() * Time.unscaledDeltaTime * (UnityEngine.Input.GetKey(KeyCode.LeftShift) ? 80f : 8f);
            Vector3 direction = lookAt - transform.position;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(0f, 0f, View == CameraView.Follow ? bank : 0f);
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

        // The usual tilt of the onboard camera comes from the point in the aircraft prefab. The pilot moves the camera from there.
        private float RestTilt {
            get {
                if (View != CameraView.Onboard) return 0f;
                return bellyView == null ? 5f : Mathf.DeltaAngle(0f, (Quaternion.Inverse(target.rotation) * bellyView.rotation).eulerAngles.x);
            }
        }

        // The camera follows the wish of the pilot softly, like one with small motors.
        private void Aim(bool atOnce)
        {
            Vector2 wish = look[(int)View];
            if (atOnce) { tiltNow = RestTilt + wish.y; turnNow = wish.x; }
            else if (Time.deltaTime > 0f) {
                tiltNow = Mathf.SmoothDamp(tiltNow, RestTilt + wish.y, ref tiltSpeed, SoftTurn);
                turnNow = Mathf.SmoothDampAngle(turnNow, wish.x, ref turnSpeed, SoftTurn);
            }
            Tilt = tiltNow;
        }

        private Quaternion Aimed { get { return Quaternion.AngleAxis(turnNow, Vector3.up) * Quaternion.AngleAxis(tiltNow, Vector3.right); } }

        private Vector2 Lean() { return new Vector2(Mathf.DeltaAngle(0f, target.eulerAngles.x), Mathf.DeltaAngle(0f, target.eulerAngles.z)); }

        // The camera is heavy and its motors are small: it follows a turn a moment later, and a quick lean tips it for a moment.
        private void Inertia()
        {
            float time = Mathf.Min(Time.deltaTime, 0.05f);
            if (time <= 0f) return;
            float turned = Mathf.DeltaAngle(heading, target.eulerAngles.y);
            heading = target.eulerAngles.y;
            if (Mathf.Abs(turned) < 30f) late = Mathf.Clamp(late - turned, -MostDelay, MostDelay);       // more is a somersault, not a turn
            late = Mathf.SmoothDamp(late, 0f, ref lateSpeed, Mathf.Max(0.001f, TurnDelay));
            Vector2 lean = Lean(), rate = (lean - leanBefore) / time;
            leanBefore = lean;
            Vector2 wanted = Vector2.ClampMagnitude(rate, 130f) * TipOver;
            // A spring that swings a little before it is quiet again.
            for (int i = 0; i < 3; i++) {
                tipSpeed += ((wanted - tip) * 500f - tipSpeed * 17f) * (time / 3f);
                tip += tipSpeed * (time / 3f);
            }
            tip = Vector2.ClampMagnitude(tip, 2.5f);
        }

        // The onboard camera hangs in a gimbal, as on a real camera drone: its picture stays level while the aircraft leans.
        private void Gimbal()
        {
            Vector3 lean = target.eulerAngles;
            transform.rotation = target.rotation * Quaternion.AngleAxis(tip.y * shake - Levelled(lean.z), Vector3.forward) *
                Quaternion.AngleAxis(tip.x * shake - Levelled(lean.x), Vector3.right) * Quaternion.AngleAxis(late, Vector3.up) * Aimed;
        }

        // How much of a lean the gimbal takes away: all of it up to 50 degrees, then less and less, and nothing upside down.
        private static float Levelled(float degrees)
        {
            float lean = Mathf.DeltaAngle(0f, degrees), size = Mathf.Abs(lean);
            return size <= 50f ? lean : Mathf.Sign(lean) * 50f * (180f - size) / 130f;
        }
    }
}
