using UnityEngine;

namespace UAVSimulator.EnvironmentSystem
{
    // Marks where aircraft start and restart. Move or rotate the object in the scene to move the start point.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LaunchPad : MonoBehaviour
    {
        // Position that puts the bottom of the aircraft's body collider on the pad surface.
        public Vector3 StartPosition(BoxCollider body)
        {
            Bounds pad = GetComponent<BoxCollider>().bounds;
            float bottom = body == null ? -0.3f : body.center.y - body.size.y * 0.5f;
            return new Vector3(pad.center.x, pad.max.y - bottom + 0.01f, pad.center.z);
        }

        public Quaternion StartRotation {
            get { return Quaternion.Euler(0f, transform.eulerAngles.y, 0f); }
        }
    }
}
