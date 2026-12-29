using UnityEngine;
using UnityEngine.SceneManagement;

namespace UAVSimulator.UI
{
    public sealed class PhaseOneMenu : MonoBehaviour
    {
        public void StartTest()
        {
            SceneManager.LoadScene("PhaseOneTest");
        }

        public void MainMenu()
        {
            SceneManager.LoadScene("MainMenu");
        }
    }
}
