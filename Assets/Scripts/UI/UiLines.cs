using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UAVSimulator.UI
{
    // Draws many thin lines in one mesh. Used for the map grid and the compass marks.
    public sealed class UiLines : MaskableGraphic
    {
        private struct Line { public Vector2 from, to; public float width; public Color32 tint; }
        private readonly List<Line> lines = new List<Line>();

        public void Clear() { lines.Clear(); SetVerticesDirty(); }

        // Positions are measured from the pivot of this object.
        public void Add(Vector2 from, Vector2 to, float width, Color tint)
        {
            Line line = new Line();
            line.from = from; line.to = to; line.width = width; line.tint = tint * color;
            lines.Add(line);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (Line line in lines) {
                Vector2 along = (line.to - line.from).normalized;
                Vector2 side = new Vector2(-along.y, along.x) * line.width * 0.5f;
                int first = mesh.currentVertCount;
                mesh.AddVert(line.from - side, line.tint, Vector2.zero);
                mesh.AddVert(line.from + side, line.tint, Vector2.zero);
                mesh.AddVert(line.to + side, line.tint, Vector2.zero);
                mesh.AddVert(line.to - side, line.tint, Vector2.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first, first + 2, first + 3);
            }
        }
    }
}
