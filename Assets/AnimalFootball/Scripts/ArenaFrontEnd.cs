using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AnimalFootball
{
    public enum FrontScreen { Opening, Account, Lobby, Shop }
    public sealed class ArenaFrontEnd : MonoBehaviour
    {
        public ArenaController arena;
        public GameObject opening, account, home, store, settings;
        public Text[] shopStates;
        public RectTransform logo, openingBall;
        public RectTransform[] openingAnimals;
        public Image hero, shopHero;
        public Text prompt, identity, balance, shopBalance, heroName, heroSkill, shopName, shopDescription, shopPrice, shopNotice, authNotice;
        public Button continueButton, skip, purchase;
        public Image[] selection;
        public FrontScreen Screen { get; private set; }
        float openedAt;
        int storeAnimal;
        bool busy, wasInMatch;
        Vector2[] starts;
        float selectedAt, celebrationUntil;
        static readonly string[] Roles = { "돌진형 · 공과 상대를 강하게 밀쳐요", "방해형 · 얼음 길로 움직임을 흔들어요", "기동형 · 세 번의 대쉬와 조준 슛", "범위형 · 긴 목으로 넓게 쳐내요" };
        void Start()
        {
            openedAt = Time.unscaledTime;
            starts = new Vector2[openingAnimals.Length];
            for (int i = 0; i < starts.Length; i++) starts[i] = openingAnimals[i].anchoredPosition;
            continueButton.onClick.AddListener(Continue);
            skip.onClick.AddListener(() => openedAt = Time.unscaledTime - 4.5f);
            purchase.onClick.AddListener(Buy);
            Show(FrontScreen.Opening);
        }
        public void Show(FrontScreen screen)
        {
            Screen = screen;
            arena.ui.lobby.SetActive(false); arena.ui.help.gameObject.SetActive(false); arena.ui.coins.gameObject.SetActive(false);
            opening.SetActive(screen == FrontScreen.Opening); account.SetActive(screen == FrontScreen.Account);
            home.SetActive(screen == FrontScreen.Lobby); store.SetActive(screen == FrontScreen.Shop);
            if (screen == FrontScreen.Shop) SelectStore((int)arena.selectedAnimal);
            Refresh();
        }
        public void Continue()
        {
            if (Time.unscaledTime - openedAt < 4.2f) { openedAt = Time.unscaledTime - 4.5f; return; }
            Show(arena.network.Profile == null ? FrontScreen.Account : FrontScreen.Lobby);
        }
        public void Select(int animal) { selectedAt = Time.unscaledTime; arena.SelectAnimal(animal); Refresh(); }
        public void ShowTitle() { openedAt = Time.unscaledTime - 4.5f; Show(FrontScreen.Opening); }
        public void OpenSettings() { settings.SetActive(true); }
        public void CloseSettings() { settings.SetActive(false); }
        public void OpenShop() { Show(FrontScreen.Shop); }
        public void OpenLobby() { Show(FrontScreen.Lobby); }
        public void OpenOnline() { arena.ui.onlinePanel.SetActive(true); arena.ui.UpdateAccount(); }
        public void SignOut()
        {
            CloseSettings();
            arena.network.Logout(result => { if (!string.IsNullOrEmpty(result.error)) { arena.ui.Notify(result.error); return; } arena.ui.UpdateAccount(); Show(FrontScreen.Account); });
        }
        public void SelectStore(int animal)
        {
            storeAnimal = animal; shopNotice.text = ""; Refresh();
        }
        bool Owned(int animal)
        {
            return animal < 2 || (arena.network.Profile?.unlocked != null && Array.IndexOf(arena.network.Profile.unlocked, AnimalInfo.Ids[animal]) >= 0);
        }
        public void Refresh()
        {
            if (arena == null) return;
            var p = arena.network.Profile; int selected = (int)arena.selectedAnimal;
            identity.text = p == null ? "나의 라커룸" : p.name + "   ·   " + p.played + "전 " + p.wins + "승";
            balance.text = shopBalance.text = (p?.coins ?? 0).ToString("N0") + "  C";
            hero.sprite = arena.ui.portraits[selected]; heroName.text = AnimalInfo.Names[selected];
            heroSkill.text = AnimalInfo.Skills[selected] + "  /  " + AnimalInfo.Ultimates[selected];
            for (int i = 0; i < selection.Length; i++) selection[i].color = i == selected ? new Color(1, .79f, .18f) : new Color(.9f, .98f, .93f);
            shopHero.sprite = arena.ui.portraits[storeAnimal]; shopName.text = AnimalInfo.Names[storeAnimal];
            shopDescription.text = Roles[storeAnimal] + "\n\n스킬 · " + AnimalInfo.Skills[storeAnimal] + "\n궁극기 · " + AnimalInfo.Ultimates[storeAnimal];
            if (shopStates != null) for (int i = 0; i < shopStates.Length; i++) shopStates[i].text = Owned(i) ? (selected == i ? "선택 중" : "보유") : (i == 2 ? "300 C · 미보유" : "450 C · 미보유");
            int cost = storeAnimal == 2 ? 300 : 450;
            shopPrice.text = Owned(storeAnimal) ? "보유 중 · 선수로 선택" : cost + " C  ·  해금하기";
            purchase.interactable = !busy && p != null && (Owned(storeAnimal) || p.coins >= cost);
            if (!Owned(storeAnimal) && p != null && p.coins < cost) shopNotice.text = "코인이 " + (cost - p.coins) + " C 부족해요. 대전을 즐기며 모아보세요!";
        }
        void Buy()
        {
            if (busy) return;
            if (Owned(storeAnimal)) { Select(storeAnimal); Show(FrontScreen.Lobby); return; }
            busy = true; purchase.interactable = false; int target = storeAnimal;
            arena.network.Unlock(AnimalInfo.Ids[target], result =>
            {
                busy = false; Refresh();
                shopNotice.text = string.IsNullOrEmpty(result.error) ? AnimalInfo.Names[target] + " 선수가 합류했어요!" : result.error;
                if (string.IsNullOrEmpty(result.error)) { celebrationUntil = Time.unscaledTime + 1.5f; UISound.Play(true); }
                arena.ui.UpdateAccount();
            });
        }
        void LateUpdate()
        {
            var scaler = arena.ui.GetComponent<CanvasScaler>();
            scaler.matchWidthOrHeight = (float)UnityEngine.Screen.width / Mathf.Max(1, UnityEngine.Screen.height) >= 1400f / 760 ? 1 : 0;
            arena.ui.lobby.SetActive(false); arena.ui.help.gameObject.SetActive(false); arena.ui.coins.gameObject.SetActive(false);
            if (arena.InMatch)
            {
                opening.SetActive(false); account.SetActive(false); home.SetActive(false); store.SetActive(false); wasInMatch = true; return;
            }
            if (wasInMatch) { wasInMatch = false; Show(arena.network.Profile == null ? FrontScreen.Account : FrontScreen.Lobby); }
            if (Screen == FrontScreen.Account)
            {
                authNotice.text = arena.ui.onlineStatus.text;
                if (arena.network.Profile != null) Show(FrontScreen.Lobby);
            }
            if (Screen == FrontScreen.Opening)
            {
                float t = Time.unscaledTime - openedAt;
                for (int i = 0; i < openingAnimals.Length; i++)
                {
                    float side = i % 2 == 0 ? -1 : 1;
                    float arrival = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - i * .42f) / .65f));
                    float action = Mathf.Sin(Mathf.Clamp01((t - .65f - i * .55f) / .6f) * Mathf.PI);
                    openingAnimals[i].anchoredPosition = starts[i] + new Vector2(side * 650 * (1 - arrival) - side * action * 90, i == 2 ? action * 145 : Mathf.Sin(t * 4 + i * 2) * 8);
                    openingAnimals[i].localRotation = Quaternion.Euler(0, 0, i == 1 ? -action * 65 : side * action * 15);
                }
                float bx = t < 1 ? Mathf.Lerp(-700, -340, t) : t < 1.65f ? Mathf.Lerp(-340, 340, (t - 1) / .65f) : t < 2.4f ? Mathf.Lerp(340, -150, (t - 1.65f) / .75f) : Mathf.Lerp(-150, 0, Mathf.Clamp01((t - 2.4f) / .6f));
                openingBall.anchoredPosition = new Vector2(bx, 120 + (t > 1.65f && t < 3 ? Mathf.Sin((t - 1.65f) / 1.35f * Mathf.PI) * 160 : 0));
                openingBall.localScale = Vector3.one * (t > 2.8f && t < 3.35f ? 1 + Mathf.Sin((t - 2.8f) / .55f * Mathf.PI) * 2 : 1);
                openingBall.localRotation = Quaternion.Euler(0, 0, -Mathf.Min(t, 3.4f) * 240);
                float title = Mathf.Clamp01((t - 3.3f) / .55f);
                logo.gameObject.SetActive(title > 0);
                logo.localScale = Vector3.one * (title < 1 ? Mathf.Lerp(2.4f, 1, title) + Mathf.Sin(title * Mathf.PI) * .14f : 1);
                prompt.gameObject.SetActive(t > 4.2f); prompt.color = new Color(1, 1, .9f, .65f + .35f * Mathf.Sin(t * 3));
                if (t > .3f && Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) Continue();
            }
            if (home.activeSelf)
            {
                float greeting = Mathf.Sin(Mathf.Clamp01((Time.unscaledTime - selectedAt) / .55f) * Mathf.PI);
                hero.rectTransform.localScale = new Vector3(1 - Mathf.Sin(Time.unscaledTime * 2) * .008f, 1 + Mathf.Sin(Time.unscaledTime * 2) * .012f + greeting * .08f, 1);
                hero.rectTransform.localRotation = Quaternion.Euler(0, 0, greeting * -9);
            }
            shopHero.rectTransform.localScale = Vector3.one * (Time.unscaledTime < celebrationUntil ? 1 + .07f * Mathf.Sin((celebrationUntil - Time.unscaledTime) * 12) : 1);
        }
    }
}
