using UnityEngine;
using UnityEngine.EventSystems;

namespace UAVSimulator.InputSystem
{
    // Stick on the touch screen. Released, it springs back to the middle; a throttle that works
    // like an engine lever stays where it was left.
    public sealed class VirtualStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float ReturnSeconds = 0.12f;
        public Vector2 Value { get; private set; }
        [Tooltip("Up and down on this stick is the throttle.")]
        public bool holdVertical;
        private RectTransform rect;
        private bool held, centred;

        private void Awake() { rect = GetComponent<RectTransform>(); }

        // centred: the throttle rests in the middle instead of at the bottom.
        public void SetThrottle(bool throttle, bool centred)
        {
            holdVertical = throttle;
            this.centred = centred;
            held = false;
            Value = new Vector2(0f, throttle && !centred ? -1f : 0f);
        }

        public void SetCentred(bool value) { centred = value; }

        private void Update()
        {
            if (held) return;
            float step = Time.unscaledDeltaTime / ReturnSeconds;
            Value = new Vector2(Mathf.MoveTowards(Value.x, 0f, step),
                holdVertical && !centred ? Value.y : Mathf.MoveTowards(Value.y, 0f, step));
        }

        public void OnPointerDown(PointerEventData eventData) { held = true; OnDrag(eventData); }
        public void OnPointerUp(PointerEventData eventData) { held = false; }
        private void OnDisable() { held = false; }

        public void OnDrag(PointerEventData eventData)
        {
            Vector2 point;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,
                eventData.position, eventData.pressEventCamera, out point)) return;
            Vector2 half = rect.rect.size * 0.5f;
            Value = new Vector2(Mathf.Clamp(point.x / half.x, -1f, 1f),
                Mathf.Clamp(point.y / half.y, -1f, 1f));
        }
    }
}
