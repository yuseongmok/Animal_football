using UnityEngine;
namespace AnimalFootball
{
    public sealed class UIPageEntrance : MonoBehaviour
    {
        CanvasGroup group;
        float elapsed;
        void OnEnable() { group = GetComponent<CanvasGroup>(); elapsed = 0; if (group != null) group.alpha = 0; }
        void Update() { elapsed += Time.unscaledDeltaTime; if (group != null) group.alpha = Mathf.Clamp01(elapsed / .18f); }
    }
}
