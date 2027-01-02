using UnityEngine;
using UnityEngine.UI;

namespace UAVSimulator.UI
{
    // One picture in the aircraft list of the main menu. SimulatorHub fills it from its list.
    public sealed class AircraftCard : MonoBehaviour
    {
        public Button button;
        public RawImage picture;
        public Text title;
        [Tooltip("Orange frame shown while this aircraft is selected.")]
        public GameObject selectedFrame;
        // On a wide card: part of the height of the picture that is visible, and the height of the aircraft in the picture (0 = lower edge).
        private const float WideHeight = 0.80f, AircraftHeight = 0.62f;
        private static readonly Color plain = new Color(0.14f, 0.20f, 0.28f);

        // Without a picture the card shows only the name.
        public void Show(string name, Texture look)
        {
            title.text = name;
            picture.texture = look;
            picture.color = look == null ? plain : Color.white;
            if (look == null) return;
            // The middle of the picture fills the card, whatever shape the picture has. On a very wide card the background goes on at both sides.
            Rect card = picture.rectTransform.rect;
            float wide = (float)look.width / look.height * card.height / card.width;
            if (wide < WideHeight) {
                look.wrapMode = TextureWrapMode.Clamp;
                float across = WideHeight / wide;
                picture.uvRect = new Rect(0.5f - 0.5f * across, AircraftHeight * (1f - WideHeight), across, WideHeight);
                return;
            }
            picture.uvRect = wide > 1f ? new Rect(0.5f - 0.5f / wide, 0f, 1f / wide, 1f) : new Rect(0f, 0.5f - 0.5f * wide, 1f, wide);
        }
    }
}
