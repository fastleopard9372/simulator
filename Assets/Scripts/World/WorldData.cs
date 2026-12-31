using System;
using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // Everything the world is made of. Assets/World/World.asset
    // x is east and z is north, in metres. (0, 0) is the start of the runway of the drone port in the city.
    public sealed class WorldData : ScriptableObject
    {
        public const float West = -10200f, South = -10200f, Size = 20480f, Field = 80f;
        public const int Fields = 256;                      // fields of 80 x 80 m from west to east and from south to north
        public const float WaterLevel = -3.2f;

        [Header("Map")]
        [Tooltip("One pixel is a field of 80 x 80 m. The colours are explained in the list of zones.")]
        public Texture2D map;
        [Tooltip("Heights of the land. Change them with the brushes of a Unity terrain.")]
        public TerrainData land;
        public TextAsset roads;
        [Tooltip("Fine structure for the ground: grass, earth, rock and clouds in the four colour channels.")]
        public Texture2D detail;
        public WorldZone[] zones = new WorldZone[0];
        [Tooltip("Large areas with a fixed place, for example the airport.")]
        public WorldSite[] sites = new WorldSite[0];
        [Tooltip("The other half of the street at the edge of the city.")]
        public WorldBlock edge;
        public WorldBlock edgeCorner;
        [Tooltip("Half of a bridge over the river. Two halves stand side by side.")]
        public WorldBlock bridge;
        [Tooltip("Number of fields from one bridge to the next.")]
        public int bridgeEvery = 5;
        [Tooltip("Single things with a fixed place in the world, for example the television tower.")]
        public GameObject landmarks;
        public WorldTree[] trees = new WorldTree[0];

        [Header("Materials")]
        public Material walls;
        public Material ground, airfield, water, far, farTrees, foliage, landNear, landFar, road, shadow, leafShadow, glow, map2D;

        public Material Sheet(WorldSheet sheet)
        {
            return sheet == WorldSheet.Walls ? walls : sheet == WorldSheet.Ground ? ground : sheet == WorldSheet.Airfield ? airfield : water;
        }

        public WorldTree Tree(string name)
        {
            foreach (WorldTree tree in trees) if (tree.name == name) return tree;
            return null;
        }
    }

    [Serializable]
    public sealed class WorldZone
    {
        public string name;
        [Tooltip("Colour of this zone in the map picture.")]
        public Color32 mapColour;
        [Tooltip("City blocks that can stand here. Write a block several times to see it more often.")]
        public WorldBlock[] blocks = new WorldBlock[0];
        [Tooltip("Number of trees on a field of 80 x 80 m without houses.")]
        public float trees;
        [Tooltip("A canal through the city. Its blocks are never turned, and the first one is used between the bridges.")]
        public bool river;
        [Tooltip("Lakes and rivers outside the city.")]
        public bool water;
    }

    [Serializable]
    public sealed class WorldSite
    {
        public WorldBlock block;
        public Vector2 place;
        [Tooltip("Ground without trees, for take-off and landing. In metres around the place.")]
        public Rect clear;
    }

    // A kind of tree: the model, and its two pictures in Foliage.png for the distance.
    [Serializable]
    public sealed class WorldTree
    {
        public string name;
        public Mesh model;
        public Rect side, top;
        public float width, height;
        [Tooltip("Grows in the woods up to this height above the city, in metres. 0 = not in the woods.")]
        public float highest;
        [Tooltip("Grows in the woods only above this height.")]
        public float lowest;
    }
}
