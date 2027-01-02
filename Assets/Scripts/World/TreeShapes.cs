using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // Trees for the distance: two upright pictures that cross each other and one picture from above.
    public static class TreeShapes
    {
        // chance: see Chance below.
        public static void AddCard(MeshParts to, WorldTree kind, Vector3 foot, float turn, float size, Color tint, float chance = 0f)
        {
            float half = kind.width * size * 0.5f, high = kind.height * size;
            Color low = Shade(tint, 0.70f, 0f), top = Shade(tint, 1.02f, 0.5f), middle = Shade(tint, 0.95f, 0.35f);
            for (int side = 0; side < 2; side++) {
                float angle = (turn + side * 90f) * Mathf.Deg2Rad;
                Vector3 right = new Vector3(Mathf.Cos(angle), 0f, -Mathf.Sin(angle)), up = Vector3.up * high;
                Vector3 left = -right * half, other = right * half;
                int first = to.Count;
                Add(to, foot, left, new Vector3(-right.x, 0.35f, -right.z), low, new Vector2(kind.side.xMin, kind.side.yMin));
                Add(to, foot, left + up, new Vector3(-right.x, 1.4f, -right.z), top, new Vector2(kind.side.xMin, kind.side.yMax));
                Add(to, foot, other + up, new Vector3(right.x, 1.4f, right.z), top, new Vector2(kind.side.xMax, kind.side.yMax));
                Add(to, foot, other, new Vector3(right.x, 0.35f, right.z), low, new Vector2(kind.side.xMax, kind.side.yMin));
                to.Quad(0, first, first + 1, first + 2, first + 3);
            }
            int above = to.Count; float a = turn * Mathf.Deg2Rad;
            Vector3 east = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)) * half, north = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * half, lift = Vector3.up * high * 0.58f;
            Add(to, foot, lift - east - north, (-east - north) / half + Vector3.up * 2f, middle, new Vector2(kind.top.xMin, kind.top.yMin));
            Add(to, foot, lift - east + north, (-east + north) / half + Vector3.up * 2f, middle, new Vector2(kind.top.xMin, kind.top.yMax));
            Add(to, foot, lift + east + north, (east + north) / half + Vector3.up * 2f, middle, new Vector2(kind.top.xMax, kind.top.yMax));
            Add(to, foot, lift + east - north, (east - north) / half + Vector3.up * 2f, middle, new Vector2(kind.top.xMax, kind.top.yMin));
            to.Quad(0, above, above + 1, above + 2, above + 3);
            for (int i = above - 8; i < to.Count; i++) { Vector4 t = to.tree[i]; t.w = Mark(true, chance); to.tree[i] = t; }
        }

        // Very simple crown for a group of trees far away: six corners at the bottom and a short ridge, eight triangles.
        public static void AddCrown(MeshParts to, Vector3 foot, Vector3 along, Vector3 across, float high, Color colour)
        {
            int first = to.Count;
            Color dark = colour * 0.62f, light = colour * 1.02f;
            for (int i = 0; i < 6; i++) {
                float angle = i * Mathf.PI / 3f;
                Vector3 way = along * Mathf.Cos(angle) + across * Mathf.Sin(angle);
                Crown(to, foot, way + Vector3.up * high * 0.12f, (way.normalized + Vector3.up * 0.4f).normalized, dark);
            }
            Vector3 top = Vector3.up * high;
            Crown(to, foot, top + along * 0.45f, (along.normalized * 0.4f + Vector3.up).normalized, light);
            Crown(to, foot, top - along * 0.45f, (-along.normalized * 0.4f + Vector3.up).normalized, light);
            System.Collections.Generic.List<int> list = to.Triangles(0);
            for (int i = 0; i < 6; i++) {
                int next = (i + 1) % 6, ridge = i == 0 || i == 5 ? 6 : i == 2 || i == 3 ? 7 : i == 1 ? 6 : 7;
                list.Add(first + i); list.Add(first + ridge); list.Add(first + next);
                if (i == 1) { list.Add(first + 2); list.Add(first + 6); list.Add(first + 7); }
                if (i == 4) { list.Add(first + 5); list.Add(first + 7); list.Add(first + 6); }
            }
        }

        private static void Crown(MeshParts to, Vector3 foot, Vector3 way, Vector3 normal, Color colour)
        {
            colour.a = 1f;
            to.points.Add(foot + way); to.normals.Add(normal); to.colours.Add(colour); to.picture.Add(new Vector2(way.y, 0f));
        }

        // Box around the trunk and the middle of the crown. Thin branches at the outside do not stop an aircraft.
        public static WorldSolid Solid(WorldTree kind, Vector3 foot, float turn, float size)
        {
            WorldSolid solid = new WorldSolid();
            float high = kind.height * size, wide = kind.width * size * (kind.height < 2f ? 0.75f : 0.6f);
            solid.centre = foot + Vector3.up * high * 0.45f;
            solid.size = new Vector3(wide, high * 0.9f, wide);
            solid.turn = turn;
            return solid;
        }

        // A number from 0 to 1 for each tree of a city block. With TREES=60 only the trees below 0.6 are shown.
        public static float Chance(Vector3 foot) { return Mathf.Repeat(Mathf.Sin(foot.x * 39.3461f + foot.z * 11.1353f) * 24634.6345f, 1f) * 0.999f; }
        // The last number of MeshParts.tree: 0 to 0.5 is a real tree, 1 to 1.5 a picture of a tree. What is added is half of the chance.
        public static float Mark(bool picture, float chance) { return (picture ? 1f : 0f) + chance * 0.5f; }
        public static bool Shown(float mark, float share) { return (mark >= 1f ? mark - 1f : mark) * 2f < share; }

        // Small differences between trees of the same kind.
        public static Color Tint(Vector3 place)
        {
            float a = Mathf.Repeat(Mathf.Sin(place.x * 12.9898f + place.z * 78.233f) * 43758.5453f, 1f), b = Mathf.Repeat(a * 57.31f, 1f);
            return new Color(0.86f + 0.22f * a, 0.88f + 0.16f * a, 0.80f + 0.20f * b);
        }

        private static Color Shade(Color tint, float light, float sway) { return new Color(tint.r * light, tint.g * light, tint.b * light, sway); }

        private static void Add(MeshParts to, Vector3 foot, Vector3 way, Vector3 normal, Color colour, Vector2 picture)
        {
            to.points.Add(foot + way);
            to.normals.Add(normal.normalized);
            to.colours.Add(colour);
            to.picture.Add(picture);
            to.tree.Add(new Vector4(way.y, way.x, way.z, 1f));
        }
    }
}
