using UnityEngine;
using UnityEngine.UI;

namespace UAVSimulator.UI
{
    // Picture of one controller stick on the flight screen. It shows what reaches the aircraft,
    // from the keyboard as well as from a real controller.
    public sealed class StickDisplay : MonoBehaviour
    {
        private static readonly KeyCode[] Letters = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D };
        private static readonly KeyCode[] Arrows = { KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow };

        public RectTransform knob;
        [Tooltip("How far the knob moves from the middle, in pixels.")]
        public float reach = 34f;
        public Text caption;
        [Tooltip("Keys around the stick: up, down, left, right.")]
        public Image[] keys = new Image[4];
        [Tooltip("What is written on the keys: W A S D or arrows.")]
        public GameObject[] letters = new GameObject[4], arrows = new GameObject[4];
        public Color released = new Color(0.14f, 0.20f, 0.28f, 0.9f), pressed = new Color(1f, 0.48f, 0.10f);
        private KeyCode[] codes;

        // showKeys: the keyboard is used. useLetters: this stick is moved with W A S D instead of the arrow keys.
        public void SetUp(string text, bool showKeys, bool useLetters)
        {
            caption.text = text;
            codes = showKeys ? useLetters ? Letters : Arrows : null;
            for (int i = 0; i < keys.Length; i++) {
                keys[i].gameObject.SetActive(showKeys);
                letters[i].SetActive(useLetters);
                arrows[i].SetActive(!useLetters);
            }
        }

        public void Show(float x, float y)
        {
            knob.anchoredPosition = new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f)) * reach;
            if (codes == null) return;
            for (int i = 0; i < keys.Length; i++) {
                Color colour = UnityEngine.Input.GetKey(codes[i]) ? pressed : released;
                if (keys[i].color != colour) keys[i].color = colour;
            }
        }
    }
}
