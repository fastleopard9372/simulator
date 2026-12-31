using UnityEngine;

namespace UAVSimulator.EnvironmentSystem
{
    // For looking around when a scene is started in the editor without the menu.
    // W A S D = move, Q E = down and up, arrow keys = look, left Shift = ten times as fast.
    public sealed class EnvironmentPreviewCamera : MonoBehaviour
    {
        public float moveSpeed = 14f;
        public float turnSpeed = 65f;

        private void Update()
        {
            float forward = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            float sideways = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float vertical = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
            float yaw = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float pitch = (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            transform.Rotate(Vector3.up, yaw * turnSpeed * Time.deltaTime, Space.World);
            transform.Rotate(Vector3.right, -pitch * turnSpeed * Time.deltaTime, Space.Self);
            transform.position += (transform.forward * forward + transform.right * sideways +
                Vector3.up * vertical) * moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? 10f : 1f) * Time.deltaTime;
        }
    }
}
