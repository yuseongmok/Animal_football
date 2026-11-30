using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AnimalFootball
{
    // Small shared reactions; no animation/video downloads or per-frame allocations.
    public sealed class UIJuice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        Vector3 rest;
        bool pressed, hover;
        Selectable selectable;
        void Awake() { rest = transform.localScale; selectable = GetComponent<Selectable>(); }
        void OnDisable() { pressed = hover = false; transform.localScale = rest == Vector3.zero ? Vector3.one : rest; }
        public void OnPointerDown(PointerEventData e) { if (selectable != null && !selectable.IsInteractable()) return; pressed = true; UISound.Play(false); }
        public void OnPointerUp(PointerEventData e) { pressed = false; }
        public void OnPointerEnter(PointerEventData e) { hover = true; }
        public void OnPointerExit(PointerEventData e) { hover = pressed = false; }
        void Update()
        {
            bool enabled = selectable == null || selectable.IsInteractable();
            float scale = enabled && pressed ? .94f : enabled && hover ? 1.025f : 1;
            transform.localScale = Vector3.Lerp(transform.localScale, rest * scale, 1 - Mathf.Exp(-24 * Time.unscaledDeltaTime));
        }
    }
}
