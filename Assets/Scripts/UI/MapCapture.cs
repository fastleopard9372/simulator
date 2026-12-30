using UnityEngine;

namespace UAVSimulator.UI
{
    // Photographs the scene from straight above once, so the minimap costs almost nothing during flight.
    public static class MapCapture
    {
        private static readonly Color Outside = new Color(0.10f, 0.15f, 0.17f);

        // area is the part of the world in the picture: x is east and y is north.
        public static Texture2D Take(int pixels, out Rect area)
        {
            Bounds world = new Bounds(Vector3.zero, Vector3.one);
            foreach (MeshRenderer item in Object.FindObjectsOfType<MeshRenderer>()) if (item.enabled) world.Encapsulate(item.bounds);
            float half = Mathf.Min(500f, Mathf.Max(world.extents.x, world.extents.z));
            area = new Rect(world.center.x - half, world.center.z - half, half * 2f, half * 2f);

            GameObject holder = new GameObject("Map camera");
            Camera camera = holder.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true; camera.orthographicSize = half; camera.aspect = 1f;
            camera.nearClipPlane = 1f; camera.farClipPlane = 600f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Outside;
            camera.transform.position = new Vector3(world.center.x, 400f, world.center.z);
            camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            // Fog and distance culling would hide everything from this height.
            bool fog = RenderSettings.fog; float detail = QualitySettings.lodBias;
            RenderSettings.fog = false; QualitySettings.lodBias = 1000f;
            RenderTexture target = RenderTexture.GetTemporary(pixels, pixels, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderSettings.fog = fog; QualitySettings.lodBias = detail;

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            Texture2D map = new Texture2D(pixels, pixels, TextureFormat.RGB24, true);
            map.name = "Minimap picture";
            map.wrapMode = TextureWrapMode.Clamp;
            map.ReadPixels(new Rect(0f, 0f, pixels, pixels), 0, 0);
            RenderTexture.active = previous;
            // The edge pixels repeat outside the picture, so give them the empty colour.
            for (int i = 0; i < pixels; i++) {
                map.SetPixel(i, 0, Outside); map.SetPixel(i, pixels - 1, Outside);
                map.SetPixel(0, i, Outside); map.SetPixel(pixels - 1, i, Outside);
            }
            map.Apply(true);
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(holder);
            return map;
        }
    }
}
