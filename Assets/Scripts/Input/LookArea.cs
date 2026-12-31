using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UAVSimulator.InputSystem
{
    // The free part of the touch screen. One finger that moves here turns the camera of the aircraft, two quick taps turn it
    // back to the front. The area is invisible, costs no drawing, and lies behind the sticks and buttons.
    public sealed class LookArea : Graphic, IBeginDragHandler, IDragHandler, IPointerClickHandler
    {
        private const float DegreesPerScreen = 80f;     // for a finger that moves as far as the screen is high
        private Vector2 moved;                          // degrees to the right and down since the last frame
        private int finger;
        private bool ahead;

        public static LookArea Behind(Transform controls)
        {
            LookArea area = new GameObject("Look area", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<LookArea>();
            RectTransform place = area.rectTransform;
            place.SetParent(controls, false);
            place.SetAsFirstSibling();
            place.anchorMin = Vector2.zero; place.anchorMax = Vector2.one;
            place.offsetMin = place.offsetMax = Vector2.zero;
            return area;
        }

        protected override void OnPopulateMesh(VertexHelper shape) { shape.Clear(); }

        protected override void OnDisable() { base.OnDisable(); moved = Vector2.zero; ahead = false; }

        public void OnBeginDrag(PointerEventData eventData) { finger = eventData.pointerId; }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != finger) return;
            moved += new Vector2(eventData.delta.x, -eventData.delta.y) * (DegreesPerScreen / Screen.height);
        }

        public void OnPointerClick(PointerEventData eventData) { if (eventData.clickCount == 2) ahead = true; }

        // Moves what the finger has done since the last frame into the channels.
        public void Take(ref SimulatorChannels channels)
        {
            channels.lookRight = moved.x; channels.lookDown = moved.y; channels.lookAhead = ahead;
            moved = Vector2.zero; ahead = false;
        }
    }
}
