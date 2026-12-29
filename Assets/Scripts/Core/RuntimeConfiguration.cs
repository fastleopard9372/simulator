using UnityEngine;

namespace UAVSimulator.Core
{
    public sealed class RuntimeConfiguration : MonoBehaviour
    {
        private void Awake()
        {
            Application.targetFrameRate = 30;
        }
    }
}
