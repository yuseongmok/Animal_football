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
        OpeningPresentation openingPresentation;
        float selectedAt, celebrationUntil;
        static readonly string[] Roles = { "돌진형 · 공과 상대를 강하게 밀쳐요", "방해형 · 얼음 길로 움직임을 흔들어요", "기동형 · 세 번의 대쉬와 조준 슛", "범위형 · 긴 목으로 넓게 쳐내요", "방해형 · 촉수로 당기고 먹물로 시야를 가려요", "강습형 · 코로 잡아 던지고 공중에서 내려찍어요", "수비형 · 숨은 껍질로 막고 튕기는 껍질을 발사해요", "돌파형 · 삼켜 뱉고 가까운 적을 포효로 날려요", "설치형 · 바나나 껍질로 공과 상대를 미끄러뜨려요", "교란형 · 잔상과 가짜 공으로 상대를 속여요", "제압형 · 가까운 상대를 덮치고 연속 펀치로 막아요", "지원형 · 별회오리로 가두고 무지개길로 아군을 강화해요", "돌파형 · 트리로 막고 아군과 썰매를 타고 달려요" };
        void Start()
        {
            EnlargeAccountForm();
            openedAt = Time.unscaledTime;
            openingPresentation = new OpeningPresentation(this);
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
            Show(arena.network.Profile == null || !arena.network.Profile.nicknameSet ? FrontScreen.Account : FrontScreen.Lobby);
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
            if (shopStates != null) for (int i = 0; i < shopStates.Length; i++) shopStates[i].text = Owned(i) ? (selected == i ? "선택 중" : "보유") : (AnimalInfo.Costs[i] + " C · 미보유");
            int cost = AnimalInfo.Costs[storeAnimal];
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
                authNotice.text = arena.ui.AuthStatus;
                if (arena.network.Profile != null && arena.network.Profile.nicknameSet) Show(FrontScreen.Lobby);
            }
            if (Screen == FrontScreen.Opening)
            {
                float t = Time.unscaledTime - openedAt;
                openingPresentation.Render(t);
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
        void EnlargeAccountForm()
        {
            // Give the form the central safe area instead of shrinking a two-column layout.
            var root = account.transform;
            foreach (string name in new[] { "Brand", "Welcome goat", "Welcome" })
                root.Find(name).gameObject.SetActive(false);
            var form = (RectTransform)root.Find("Account card");
            Layout(form, Vector2.zero, new Vector2(1000, 690));
            SetText(form.Find("Heading"), new Vector2(0, 275), new Vector2(900, 65), 46);
            SetText(form.Find("Hint"), new Vector2(0, 210), new Vector2(900, 50), 30);
            Layout((RectTransform)arena.ui.username.transform, new Vector2(0, 120), new Vector2(880, 92));
            Layout((RectTransform)arena.ui.password.transform, new Vector2(0, 10), new Vector2(880, 92));
            foreach (var field in new[] { arena.ui.username, arena.ui.password })
                foreach (var text in field.GetComponentsInChildren<Text>(true)) { text.fontSize = 36; text.resizeTextForBestFit = false; }
            Layout((RectTransform)arena.ui.login.transform, new Vector2(-230, -105), new Vector2(420, 94));
            Layout((RectTransform)arena.ui.register.transform, new Vector2(230, -105), new Vector2(420, 94));
            foreach (var button in new[] { arena.ui.login, arena.ui.register })
                button.GetComponentInChildren<Text>().fontSize = 36;
            SetText(authNotice.transform, new Vector2(0, -240), new Vector2(880, 130), 30);
            var back = (RectTransform)root.Find("Return title");
            Layout(back, new Vector2(-610, 315), new Vector2(155, 70));
            back.GetComponentInChildren<Text>().fontSize = 28;
        }
        static void Layout(RectTransform target, Vector2 at, Vector2 size)
        {
            target.anchoredPosition = at; target.sizeDelta = size;
            if (target.GetComponent<Selectable>() != null)
                foreach (RectTransform child in target)
                { child.anchoredPosition = Vector2.zero; child.sizeDelta = size - new Vector2(24, 8); }
        }
        static void SetText(Transform target, Vector2 at, Vector2 size, int fontSize)
        { Layout((RectTransform)target, at, size); var text = target.GetComponent<Text>(); text.fontSize = fontSize; text.resizeTextForBestFit = false; }
    }
}
