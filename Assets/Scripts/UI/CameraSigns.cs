using UnityEngine;
using UnityEngine.UI;
using UAVSimulator.CameraSystem;

namespace UAVSimulator.UI
{
    // The signs that a camera on an aircraft writes into its picture. The layout is in Assets/Resources/UI/CameraSigns.prefab.
    public sealed class CameraSigns : MonoBehaviour
    {
        public Text values;
        [Tooltip("Small cross in the middle, only for the onboard camera.")]
        public GameObject centre;
        [Tooltip("Shown while the video link is weak.")]
        public GameObject weakSignal;
        [Range(0f, 1f)] public float weakBelow = 0.45f;

        // Behind everything else on the flight screen.
        public static CameraSigns AddTo(Transform screen)
        {
            GameObject prefab = Resources.Load<GameObject>("UI/CameraSigns");
            if (prefab == null) { Debug.LogWarning("Missing Assets/Resources/UI/CameraSigns.prefab"); return null; }
            GameObject made = (GameObject)Instantiate(prefab, screen, false);
            made.transform.SetAsFirstSibling();
            return made.GetComponent<CameraSigns>();
        }

        public void Show(PrototypeCameraRig rig, bool wanted)
        {
            CameraPicture picture = rig.Picture;
            bool on = wanted && picture != null && picture.enabled;
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
            if (!on) return;
            values.text = "ISO " + picture.Iso + "    1/" + picture.Shutter + "    f/2.8    " + rig.ZoomFactor.ToString("F1") + "x";
            centre.SetActive(rig.View == CameraView.Onboard);
            weakSignal.SetActive(picture.Signal < weakBelow);
        }
    }
}
