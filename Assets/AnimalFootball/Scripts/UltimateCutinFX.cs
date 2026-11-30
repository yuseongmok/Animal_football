using UnityEngine;
using UnityEngine.UI;

namespace AnimalFootball
{
    public sealed class UltimateCutinFX : MonoBehaviour
    {
        ArenaUI ui;
        Image backdrop, flash;
        readonly RectTransform[] streaks = new RectTransform[14];
        readonly Image[] colors = new Image[14];
        float started;
        static readonly Color[] Palette = { new Color(.72f, .27f, 1), new Color(.25f, .85f, 1), new Color(1, .4f, .65f), new Color(1, .76f, .18f) };
        void Awake()
        {
            ui = GetComponentInParent<ArenaUI>(); backdrop = GetComponent<Image>();
            for (int i = 0; i < streaks.Length; i++)
            {
                var go = new GameObject("Ultimate speed line " + i, typeof(RectTransform), typeof(Image));
                var r = (RectTransform)go.transform; r.SetParent(transform, false); r.SetAsFirstSibling();
                r.sizeDelta = new Vector2(200 + i % 4 * 90, 3 + i % 3 * 3); r.localRotation = Quaternion.Euler(0, 0, -8);
                streaks[i] = r; colors[i] = go.GetComponent<Image>(); colors[i].raycastTarget = false;
            }
            var light = new GameObject("Single impact flash", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)light.transform; rect.SetParent(transform, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.sizeDelta = Vector2.zero;
            flash = light.GetComponent<Image>(); flash.raycastTarget = false;
        }
        void OnEnable() { started = Time.unscaledTime; UISound.Play(false); }
        void LateUpdate()
        {
            if (ui == null) return;
            float t = Time.unscaledTime - started, progress = Mathf.Clamp01(t / .22f), settle = 1 - Mathf.Pow(1 - progress, 3);
            int animal = System.Array.IndexOf(ui.cutinSprites, ui.cutinPortrait.sprite); if (animal < 0) animal = 0;
            Color accent = Palette[animal]; backdrop.color = new Color(accent.r * .16f, accent.g * .16f, accent.b * .16f, .97f);
            ui.cutinPortrait.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-850, -300, settle), Mathf.Sin(t * 18) * 3 * (1 - progress));
            ui.cutinPortrait.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.22f, 1, settle);
            ui.ultName.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(950, 320, settle), -10);
            ui.ultName.rectTransform.localScale = Vector3.one * (1 + Mathf.Sin(progress * Mathf.PI) * .16f); ui.ultName.color = Color.Lerp(Color.white, accent, .35f);
            for (int i = 0; i < streaks.Length; i++)
            {
                streaks[i].anchoredPosition = new Vector2(Mathf.Repeat(i * 173 - t * (1200 + i * 33), 1800) - 900, -140 + i * 21);
                colors[i].color = new Color(accent.r, accent.g, accent.b, .24f + i % 3 * .08f);
            }
            flash.color = new Color(1, 1, 1, Mathf.Max(0, .35f - t * 5));
        }
    }
}
