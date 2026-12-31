using UnityEngine;
using UAVSimulator.InputSystem;

namespace UAVSimulator.AnimationSystem
{
    // Prefabs store the number of a motion, so new ones go to the end.
    public enum AircraftMotion
    {
        Rotor, RotorBlur, AileronLeft, AileronRight, Elevator, Rudder,
        ElevonLeft, ElevonRight, Gimbal, FoldArm, LandingGear,
        VtolTilt, NavigationLight, BatteryLight, Strobe
    }

    // Moves one part of an aircraft model: a propeller, control surface, camera or light.
    public sealed class AircraftMovingPart : MonoBehaviour
    {
        // Above this speed the eye no longer sees single blades, only the blur disc.
        private const float BladesVanish = 0.62f;

        public AircraftVisualRig rig;
        public AircraftMotion motion;
        public Vector3 axis = Vector3.up;
        public float maxAngle = 22f;
        public float speed = 1200f;
        public float direction = 1f;
        public float blinkPhase;
        private Quaternion restRotation;
        private Vector3 place;
        private float spinAngle, spin, deflection, turn;
        private Renderer visual;
        private MaterialPropertyBlock block;
        private Color lightColor = Color.white;
        private Transform glow;

        private void Awake()
        {
            restRotation = transform.localRotation;
            visual = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            if (rig == null) rig = GetComponentInParent<AircraftVisualRig>();
            if (rig != null) place = rig.transform.InverseTransformPoint(transform.position);
            // Lights keep the emission colour set on their material.
            if (visual != null && visual.sharedMaterial != null && visual.sharedMaterial.IsKeywordEnabled("_EMISSION"))
                lightColor = visual.sharedMaterial.GetColor("_EmissionColor");
            glow = transform.Find("Glow");
        }

        private void Update()
        {
            if (rig == null) return;
            switch (motion) {
                case AircraftMotion.Rotor:
                case AircraftMotion.RotorBlur: Spin(); break;
                case AircraftMotion.NavigationLight: Light(true); break;
                case AircraftMotion.BatteryLight: Light(rig.Battery > 0.2f || Mathf.Repeat(Time.time, 0.5f) < 0.25f); break;
                case AircraftMotion.Strobe:
                    float beat = Mathf.Repeat(Time.time + blinkPhase, 1.3f);
                    Light(beat < 0.06f || beat > 0.18f && beat < 0.24f); break;
                case AircraftMotion.Gimbal: Stabilize(); break;
                default: Turn(Position()); break;
            }
        }

        private void LateUpdate()
        {
            if (glow == null || !glow.gameObject.activeSelf || rig == null || rig.Eye == null) return;
            // The glow always faces the camera and floats just in front of the lamp.
            Transform eye = rig.Eye;
            glow.rotation = eye.rotation;
            glow.position = transform.position + (eye.position - transform.position).normalized * 0.1f;
        }

        // Propellers speed up quickly and run down slowly. Fast blades fade into a disc.
        private void Spin()
        {
            float power = rig.PropellerPower(place, Mathf.Abs(axis.y) > 0.5f);
            float target = power <= 0f ? 0f : 0.35f + 0.65f * Mathf.Sqrt(power);
            spin = Mathf.MoveTowards(spin, target, Time.deltaTime * (target > spin ? 1.4f : 0.7f));
            bool blur = motion == AircraftMotion.RotorBlur;
            // The faint blades inside the disc seem to turn slowly, as on a video of a real propeller.
            spinAngle = Mathf.Repeat(spinAngle + (blur ? 200f : speed) * spin * direction * Time.deltaTime, 360f);
            transform.localRotation = blur ? Quaternion.AngleAxis(spinAngle, axis) * restRotation : restRotation * Quaternion.AngleAxis(spinAngle, axis);
            if (visual == null) return;
            if (!blur) { visual.enabled = spin < BladesVanish; return; }
            float strength = Mathf.InverseLerp(0.25f, BladesVanish, spin);
            visual.enabled = strength > 0f;
            // Seen from the side, the eye looks through more of the blades.
            if (rig.Eye != null) {
                Vector3 view = (rig.Eye.position - transform.position).normalized;
                strength *= Mathf.Lerp(2.2f, 1f, Mathf.Abs(Vector3.Dot(view, transform.parent.TransformDirection(axis))));
            }
            block.SetColor("_Color", new Color(1f, 1f, 1f, strength));
            visual.SetPropertyBlock(block);
        }

        private void Light(bool on)
        {
            if (visual == null) return;
            block.SetColor("_EmissionColor", on ? lightColor : Color.black);
            visual.SetPropertyBlock(block);
            if (glow != null && glow.gameObject.activeSelf != on) glow.gameObject.SetActive(on);
        }

        // The camera stays level while the aircraft leans, and looks down when the pilot tilts it.
        private void Stabilize()
        {
            Vector3 lean = rig.transform.eulerAngles;
            float pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, lean.x), -35f, 35f), bank = Mathf.Clamp(Mathf.DeltaAngle(0f, lean.z), -35f, 35f);
            deflection = Mathf.MoveTowards(deflection, rig.CameraLook.y * direction, Time.deltaTime * 120f);
            turn = Mathf.MoveTowardsAngle(turn, rig.CameraLook.x, Time.deltaTime * 180f);
            transform.localRotation = Quaternion.AngleAxis(-bank, Vector3.forward) * Quaternion.AngleAxis(-pitch, axis) *
                Quaternion.AngleAxis(turn, Vector3.up) * restRotation * Quaternion.AngleAxis(deflection, axis);
        }

        private float Position()
        {
            Vector3 surfaces = rig.Surfaces;          // elevator (1 = nose down), rudder, ailerons
            switch (motion) {
                case AircraftMotion.AileronLeft: return surfaces.z;
                case AircraftMotion.AileronRight: return -surfaces.z;
                case AircraftMotion.Elevator: return -surfaces.x;
                case AircraftMotion.Rudder: return surfaces.y;
                case AircraftMotion.ElevonLeft: return surfaces.z - surfaces.x;
                case AircraftMotion.ElevonRight: return -surfaces.z - surfaces.x;
                case AircraftMotion.FoldArm: return rig.Motor < 0.05f ? 1f : 0f;
                case AircraftMotion.LandingGear: return rig.Motor > 0.6f ? 1f : 0f;
                case AircraftMotion.VtolTilt: return rig.Channels.mode > 0.5f ? 1f : 0f;
                default: return 0f;
            }
        }

        // Small electric motors move the surfaces, so they need a moment.
        private void Turn(float position)
        {
            deflection = Mathf.MoveTowards(deflection, Mathf.Clamp(position, -1f, 1f) * maxAngle * direction, Time.deltaTime * 140f);
            transform.localRotation = restRotation * Quaternion.AngleAxis(deflection, axis);
        }
    }
}
