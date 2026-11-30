using UnityEngine;
using UnityEngine.EventSystems;

namespace AnimalFootball
{
    public sealed class ArenaJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform handle;
        public Vector2 Value { get; private set; }
        int pointer = int.MinValue;
        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue) return;
            pointer = e.pointerId; OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            var rect = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.pressEventCamera, out Vector2 local)) return;
            float radius = rect.rect.width * .28f;
            Value = Vector2.ClampMagnitude(local / radius, 1); handle.anchoredPosition = Value * radius;
        }
        public void OnPointerUp(PointerEventData e) { if (e.pointerId == pointer) ResetInput(); }
        public void ResetInput() { pointer = int.MinValue; Value = Vector2.zero; if (handle != null) handle.anchoredPosition = Vector2.zero; }
        void OnDisable() { ResetInput(); }
        void OnApplicationFocus(bool focused) { if (!focused) ResetInput(); }
    }
}
