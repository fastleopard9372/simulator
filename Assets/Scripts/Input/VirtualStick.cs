using UnityEngine;
using UnityEngine.EventSystems;

namespace UAVSimulator.InputSystem
{
    public sealed class VirtualStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Vector2 Value { get; private set; }
        public bool holdVertical;
        private RectTransform rect;

        private void Awake() { rect = GetComponent<RectTransform>(); }
        public void SetThrottle(bool throttle)
        {
            holdVertical = throttle;
            Value = new Vector2(0f, throttle ? -1f : 0f);
        }
        public void OnPointerDown(PointerEventData eventData) { OnDrag(eventData); }
        public void OnDrag(PointerEventData eventData)
        {
            Vector2 point;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,
                eventData.position, eventData.pressEventCamera, out point)) {
                Vector2 half = rect.rect.size * 0.5f;
                Value = new Vector2(Mathf.Clamp(point.x / half.x, -1f, 1f),
                    Mathf.Clamp(point.y / half.y, -1f, 1f));
            }
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            Value = new Vector2(0f, holdVertical ? Value.y : 0f);
        }
    }
}
