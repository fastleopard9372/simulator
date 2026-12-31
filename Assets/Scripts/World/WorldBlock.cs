using System;
using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // One city block (or airfield) as the app uses it. The files in Assets/World/Baked are made from the prefabs in
    // Assets/World/Blocks with the menu UAV Simulator > World > Bake Blocks. Change the prefab, not this file.
    public sealed class WorldBlock : ScriptableObject
    {
        [Tooltip("Covered ground in metres around the middle of the block: x and y are the south-west corner.")]
        public Rect area = new Rect(-40f, -40f, 80f, 80f);
        [Tooltip("Sides that end in the middle of a street: south, east, north, west.")]
        public bool[] street = new bool[4];
        [Tooltip("Everything except the trees, for a short distance.")]
        public Mesh near;
        [Tooltip("Picture sheet of each part of the near mesh.")]
        public WorldSheet[] sheets = new WorldSheet[0];
        public Mesh trees, cards;           // real trees, and pictures of them for a larger distance
        public Mesh far;                    // simple shapes: first part ground and tall buildings, second part low buildings
        public Mesh crowns;                 // simple trees behind the pictures of trees
        public Mesh shadow;                 // first part: buildings, second part: small things
        public Mesh glow;                   // light of the lamps at night
        public Mesh ground;                 // surface for landing
        public WorldSolid[] solids = new WorldSolid[0];
        [Tooltip("Place of the block in the picture CityFar.png, for the map.")]
        public Rect picture;
    }

    public enum WorldSheet { Walls, Ground, Airfield, Water }

    // Box that the aircraft can hit.
    [Serializable]
    public struct WorldSolid
    {
        public Vector3 centre, size;
        public float turn;
    }
}
