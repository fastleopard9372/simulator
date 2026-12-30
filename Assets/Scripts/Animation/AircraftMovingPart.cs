using UnityEngine;
using UAVSimulator.InputSystem;

namespace UAVSimulator.AnimationSystem
{
    public enum AircraftMotion
    {
        Rotor, RotorBlur, AileronLeft, AileronRight, Elevator, Rudder,
        ElevonLeft, ElevonRight, Gimbal, FoldArm, LandingGear,
        VtolTilt, NavigationLight, BatteryLight
    }

    public sealed class AircraftMovingPart : MonoBehaviour
    {
        public AircraftVisualRig rig;
        public AircraftMotion motion;
        public Vector3 axis = Vector3.up;
        public float maxAngle = 22f;
        public float speed = 1200f;
        public float direction = 1f;
        public float blinkPhase;
        private Quaternion restRotation;
        private float spinAngle;
        private Renderer visual;
        private MaterialPropertyBlock lightBlock;
        private Color lightColor = Color.white;

        private void Awake()
        {
            restRotation = transform.localRotation;
            visual = GetComponent<Renderer>();
            if (visual != null) lightBlock = new MaterialPropertyBlock();
            // Lights keep the emission colour set on their material.
            bool isLight = motion == AircraftMotion.NavigationLight || motion == AircraftMotion.BatteryLight;
            if (isLight && visual != null && visual.sharedMaterial != null && visual.sharedMaterial.IsKeywordEnabled("_EMISSION"))
                lightColor = visual.sharedMaterial.GetColor("_EmissionColor");
            if (rig == null) rig = GetComponentInParent<AircraftVisualRig>();
        }

        private void Update()
        {
            if (rig == null) return;
            SimulatorChannels c = rig.Channels;
            if (motion == AircraftMotion.NavigationLight || motion == AircraftMotion.BatteryLight) {
                if (visual == null) return;
                bool active = motion == AircraftMotion.NavigationLight ?
                    Mathf.Repeat(Time.time + blinkPhase, 1f) < 0.65f : rig.Battery > 0.15f;
                lightBlock.SetColor("_EmissionColor", active ? lightColor : Color.black);
                visual.SetPropertyBlock(lightBlock);
                return;
            }
            if (motion == AircraftMotion.RotorBlur) {
                if (visual == null) return;
                float strength = Mathf.Clamp01((rig.Motor - 0.12f) * 1.4f) * 0.55f;
                visual.enabled = strength > 0.01f;
                lightBlock.SetColor("_Color", new Color(1f, 1f, 1f, strength));
                visual.SetPropertyBlock(lightBlock);
                return;
            }
            float value = 0f;
            if (motion == AircraftMotion.Rotor) {
                spinAngle = Mathf.Repeat(spinAngle + rig.Motor * speed * direction * Time.deltaTime, 360f);
                transform.localRotation = restRotation * Quaternion.AngleAxis(spinAngle, axis);
                return;
            }
            if (motion == AircraftMotion.AileronLeft) value = c.roll;
            else if (motion == AircraftMotion.AileronRight) value = -c.roll;
            else if (motion == AircraftMotion.Elevator) value = c.pitch;
            else if (motion == AircraftMotion.Rudder) value = c.yaw;
            else if (motion == AircraftMotion.ElevonLeft) value = c.pitch + c.roll;
            else if (motion == AircraftMotion.ElevonRight) value = c.pitch - c.roll;
            else if (motion == AircraftMotion.Gimbal) value = c.camera;
            else if (motion == AircraftMotion.FoldArm) value = rig.Motor < 0.05f ? 1f : 0f;
            else if (motion == AircraftMotion.LandingGear) value = rig.Motor > 0.6f ? 1f : 0f;
            else if (motion == AircraftMotion.VtolTilt) value = c.mode > 0.5f ? 1f : 0f;
            Quaternion target = restRotation * Quaternion.AngleAxis(value * maxAngle * direction, axis);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, target,
                Mathf.Clamp01(Time.deltaTime * 8f));
        }
    }
}
