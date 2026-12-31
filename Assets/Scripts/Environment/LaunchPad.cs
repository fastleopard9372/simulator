using UnityEngine;

namespace UAVSimulator.EnvironmentSystem
{
    // Marks where aircraft start and restart. Move or rotate the object in the scene to move the start point;
    // the aircraft is put on whatever surface is below it.
    public sealed class LaunchPad : MonoBehaviour
    {
        [Tooltip("Start of a runway: for aeroplanes that cannot take off straight up.")]
        public bool runway;

        // The start point in this scene for this kind of aircraft, or any other when there is none.
        public static LaunchPad Find(bool needsRunway)
        {
            LaunchPad best = null;
            foreach (LaunchPad pad in FindObjectsOfType<LaunchPad>())
                if (best == null || pad.runway == needsRunway && best.runway != needsRunway) best = pad;
            return best;
        }

        // Position that puts the bottom of the aircraft's body collider on the surface.
        public Vector3 StartPosition(BoxCollider body)
        {
            float bottom = body == null ? -0.3f : body.center.y - body.size.y * 0.5f;
            Vector3 place = transform.position;
            RaycastHit hit;
            if (Physics.Raycast(place + Vector3.up * 3f, Vector3.down, out hit, 50f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) place.y = hit.point.y;
            return place + Vector3.up * (0.01f - bottom);
        }

        public Quaternion StartRotation {
            get { return Quaternion.Euler(0f, transform.eulerAngles.y, 0f); }
        }

        // Seen only in the editor.
        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position + Vector3.up * 0.3f, StartRotation, Vector3.one);
            Gizmos.color = new Color(1f, 0.48f, 0.10f);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(3f, 0.6f, 3f));
            Gizmos.DrawLine(Vector3.zero, Vector3.forward * (runway ? 12f : 4f));
        }
    }
}
