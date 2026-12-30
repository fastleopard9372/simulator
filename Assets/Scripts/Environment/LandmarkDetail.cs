using UnityEngine;

namespace UAVSimulator.EnvironmentSystem
{
    // A landmark with a detailed model and simple shapes. Low graphics show the simple shapes.
    // Move or rotate the object in the scene and both follow. The collider does not change.
    public sealed class LandmarkDetail : MonoBehaviour
    {
        public GameObject detailedModel;
        public Renderer[] simpleShapes = new Renderer[0];

        public void Show(bool detailed)
        {
            LODGroup group = GetComponent<LODGroup>();
            if (group != null) group.enabled = !detailed;
            foreach (Renderer shape in simpleShapes) if (shape != null) shape.enabled = !detailed;
            if (detailedModel != null) detailedModel.SetActive(detailed);
        }
    }
}
