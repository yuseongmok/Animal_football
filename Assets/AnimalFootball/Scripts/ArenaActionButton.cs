using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AnimalFootball
{
    public sealed class ArenaActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public ArenaController arena;
        public string action;
        public bool displayOnly;
        public Image cooldown;
        public Image icon;
        public Text status;
        int heldPointer = int.MinValue;
        public void OnPointerDown(PointerEventData e)
        {
            if (displayOnly) return;
            if (action != "bump") { arena.Act(action); return; }
            if (heldPointer != int.MinValue) return;
            heldPointer = e.pointerId; arena.Act("bump_start");
        }
        public void OnPointerUp(PointerEventData e) { if (heldPointer != e.pointerId) return; heldPointer = int.MinValue; arena.Act("bump_release"); }
        public void OnPointerExit(PointerEventData e) { if (heldPointer != e.pointerId) return; heldPointer = int.MinValue; arena.Act("bump_cancel"); }
        void OnDisable() { if (heldPointer != int.MinValue && arena != null) arena.Act("bump_cancel"); heldPointer = int.MinValue; }
        public void Show(float fraction, string caption)
        {
            cooldown.fillAmount = Mathf.Clamp01(fraction); status.text = caption;
        }
    }
}
