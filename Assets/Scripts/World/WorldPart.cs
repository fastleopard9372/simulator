using UnityEngine;

namespace UAVSimulator.WorldSystem
{
    // One thing in a city block prefab: a building, a car, a tree. Its colour is multiplied with the picture on the model.
    [ExecuteInEditMode]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class WorldPart : MonoBehaviour
    {
        public Color tint = Color.white;

        private void OnEnable() { Show(); }
        private void OnValidate() { Show(); }

        private void Show()
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.SetColor("_Tint", tint);
            GetComponent<MeshRenderer>().SetPropertyBlock(block);
        }
    }
}
