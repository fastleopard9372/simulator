using System;
using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // What the baker needs to know about the models: boxes that can be hit, and lamps. Assets/World/Models/Models.asset
    public sealed class WorldModels : ScriptableObject
    {
        public WorldModel[] models = new WorldModel[0];

        public WorldModel Find(string name)
        {
            foreach (WorldModel model in models) if (model.name == name) return model;
            return null;
        }
    }

    [Serializable]
    public sealed class WorldModel
    {
        [Tooltip("Name of the model in the FBX file.")]
        public string name;
        [Tooltip("Boxes that the aircraft can hit. Without a box the aircraft flies through.")]
        public Bounds[] boxes = new Bounds[0];
        public WorldLamp[] lamps = new WorldLamp[0];
    }

    [Serializable]
    public struct WorldLamp
    {
        public Vector3 place;
        public Color colour;
        [Tooltip("Size of the shine around the lamp, in metres.")]
        public float size;
        [Tooltip("Size of the light on the ground, in metres. 0 = none.")]
        public float ground;
    }
}
