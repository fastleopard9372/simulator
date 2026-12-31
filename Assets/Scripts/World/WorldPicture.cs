using System.Collections.Generic;
using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // Paints a part of the world as it looks from above, for the map on the screen:
    // the picture of the land, the pictures of the city blocks and the roads.
    public sealed class WorldPicture
    {
        public RenderTexture Texture { get; private set; }
        public Rect Area { get; private set; }              // painted part, in metres of the scene
        private readonly WorldStreamer world;
        private readonly Material paint;

        public WorldPicture(WorldStreamer streamer, int pixels)
        {
            world = streamer;
            paint = new Material(streamer.data.map2D);
            Texture = new RenderTexture(pixels, pixels, 0, RenderTextureFormat.ARGB32);
            Texture.name = "Map";
            Texture.useMipMap = pixels > 512;
            Texture.wrapMode = TextureWrapMode.Clamp;
        }

        // Phones lose this kind of picture when the program was in the background.
        public bool Lost { get { return !Texture.IsCreated(); } }

        public void Paint(Vector3 middle, float metres)
        {
            WorldData data = world.data;
            Area = new Rect(middle.x - metres * 0.5f, middle.z - metres * 0.5f, metres, metres);
            Rect part = new Rect(Area.x + world.origin.x, Area.y + world.origin.y, metres, metres);     // in metres of the world
            RenderTexture before = RenderTexture.active;
            Graphics.SetRenderTarget(Texture);
            GL.PushMatrix();
            GL.LoadOrtho();
            GL.Clear(false, true, new Color(0.2f, 0.25f, 0.2f));
            Land(data.landFar, part);
            Land(data.landNear, part);
            Begin(data.road.mainTexture);
            GL.Color(new Color(0.80f, 0.80f, 0.78f));
            foreach (List<Vector2> line in world.Roads.lines) Road(line, part);
            GL.End();
            Begin(data.far.mainTexture);
            GL.Color(Color.white);
            foreach (WorldItem item in world.Map.items) if (item.area.Overlaps(part)) Block(item, part);
            GL.End();
            GL.PopMatrix();
            RenderTexture.active = before;
        }

        private void Begin(Texture picture)
        {
            paint.mainTexture = picture;
            paint.SetPass(0);
            GL.Begin(GL.QUADS);
        }

        private static void Corner(Vector2 place, Rect part, float u, float v)
        {
            GL.TexCoord2(u, v);
            GL.Vertex3((place.x - part.x) / part.width, (place.y - part.y) / part.height, 0f);
        }

        private void Land(Material land, Rect part)
        {
            Vector4 area = land.GetVector("_Area");         // west, south, size
            Rect all = new Rect(area.x, area.y, area.z, area.z);
            if (!all.Overlaps(part)) return;
            Begin(land.mainTexture);
            GL.Color(Color.white);
            Corner(new Vector2(all.xMin, all.yMin), part, 0f, 0f); Corner(new Vector2(all.xMin, all.yMax), part, 0f, 1f);
            Corner(new Vector2(all.xMax, all.yMax), part, 1f, 1f); Corner(new Vector2(all.xMax, all.yMin), part, 1f, 0f);
            GL.End();
        }

        private void Road(List<Vector2> line, Rect part)
        {
            float half = Mathf.Max(3.6f, part.width / Texture.width * 0.6f);
            Rect near = new Rect(part.x - 30f, part.y - 30f, part.width + 60f, part.height + 60f);
            for (int i = 0; i + 1 < line.Count; i++) {
                if (!near.Contains(line[i])) continue;
                Vector2 along = line[i + 1] - line[i], side = new Vector2(along.y, -along.x).normalized * half;
                Corner(line[i] - side, part, 0.10f, 0.80f); Corner(line[i + 1] - side, part, 0.10f, 0.81f);
                Corner(line[i + 1] + side, part, 0.105f, 0.81f); Corner(line[i] + side, part, 0.105f, 0.80f);
            }
        }

        private static void Block(WorldItem item, Rect part)
        {
            Rect a = item.block.area, p = item.block.picture;
            Vector2 middle = new Vector2(item.place.x, item.place.z);
            Corner(middle + Turned(a.xMin, a.yMin, item.turn), part, p.xMin, p.yMin); Corner(middle + Turned(a.xMin, a.yMax, item.turn), part, p.xMin, p.yMax);
            Corner(middle + Turned(a.xMax, a.yMax, item.turn), part, p.xMax, p.yMax); Corner(middle + Turned(a.xMax, a.yMin, item.turn), part, p.xMax, p.yMin);
        }

        private static Vector2 Turned(float x, float z, int turn)
        {
            return turn == 0 ? new Vector2(x, z) : turn == 1 ? new Vector2(z, -x) : turn == 2 ? new Vector2(-x, -z) : new Vector2(-z, x);
        }

        public void Release()
        {
            Texture.Release();
            WorldStreamer.Remove(Texture); WorldStreamer.Remove(paint);
        }
    }
}
