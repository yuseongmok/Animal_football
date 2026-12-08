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
            var accountBridge=new GameObject("Mobile account bridge").AddComponent<BrowserAccountBridge>();
            accountBridge.transform.SetParent(transform,false);accountBridge.Build(this);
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
        public void Select(int animal) { if(arena.network.Profile!=null&&!Owned(animal)){Show(FrontScreen.Shop);SelectStore(animal);return;} selectedAt = Time.unscaledTime; arena.SelectAnimal(animal); Refresh(); }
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
            return arena.network.Profile?.unlocked != null && Array.IndexOf(arena.network.Profile.unlocked, AnimalInfo.Ids[animal]) >= 0;
        }
        public void Refresh()
        {
            if (arena == null) return;
            var p = arena.network.Profile; int selected = (int)arena.selectedAnimal;
            identity.color=p?.supporter==true?new Color(.83f,.55f,.08f):FlowUI.Ink;
            identity.text = p == null ? "나의 라커룸" : p.name + "   ·   " + p.played + "전 " + p.wins + "승";
            balance.text = (p?.coins ?? 0).ToString("N0") + "  C";
            shopBalance.text = (p?.coins ?? 0).ToString("N0");
            hero.sprite = arena.ui.portraits[selected]; heroName.text = AnimalInfo.Names[selected];
            heroSkill.text = AnimalInfo.Skills[selected] + "  /  " + AnimalInfo.Ultimates[selected];
            for (int i = 0; i < selection.Length; i++) selection[i].color = i == selected ? new Color(1, .79f, .18f) : new Color(.9f, .98f, .93f);
            shopHero.sprite = arena.ui.portraits[storeAnimal]; shopName.text = AnimalInfo.Names[storeAnimal];
            shopDescription.text = Roles[storeAnimal] + "\n\n스킬 · " + AnimalInfo.Skills[storeAnimal] + "\n궁극기 · " + AnimalInfo.Ultimates[storeAnimal];
            if (shopStates != null) for (int i = 0; i < shopStates.Length; i++) shopStates[i].text = Owned(i) ? (selected == i ? "선택 중" : "보유") : "미보유";
            shopPrice.text = Owned(storeAnimal) ? "보유 중 · 선수로 선택" : "랜덤 뽑기로 만나기";
            purchase.interactable = p != null;
            store.GetComponent<ShopPresentation>()?.Refresh(storeAnimal);
            if(!Owned(storeAnimal))shopNotice.text="미보유 동물 중 무작위로 등장해요.";
        }
        void Buy()
        {
            if (Owned(storeAnimal)) { Select(storeAnimal); Show(FrontScreen.Lobby); return; }
            arena.ui.GetComponent<CharacterDrawUI>().Open();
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
            Layout(form, new Vector2(150,0), new Vector2(820, 650));
            var eyebrow=FlowUI.Label(form,arena.ui,"ANIMAL FOOTBALL CLUB",18,new Vector2(0,282),new Vector2(720,32));
            eyebrow.color=new Color(.04f,.5f,.42f);eyebrow.fontStyle=FontStyle.Bold;
            SetText(form.Find("Heading"), new Vector2(0, 220), new Vector2(740, 65), 44);
            SetText(form.Find("Hint"), new Vector2(0, 160), new Vector2(740, 44), 25);
            Layout((RectTransform)arena.ui.username.transform, new Vector2(0, 75), new Vector2(700, 86));
            Layout((RectTransform)arena.ui.password.transform, new Vector2(0, -30), new Vector2(700, 86));
            foreach (var field in new[] { arena.ui.username, arena.ui.password })
                foreach (var text in field.GetComponentsInChildren<Text>(true)) { text.fontSize = 36; text.resizeTextForBestFit = false; }
            Layout((RectTransform)arena.ui.login.transform, new Vector2(-180, -140), new Vector2(340, 86));
            Layout((RectTransform)arena.ui.register.transform, new Vector2(180, -140), new Vector2(340, 86));
            foreach (var button in new[] { arena.ui.login, arena.ui.register })
                button.GetComponentInChildren<Text>().fontSize = 36;
            SetText(authNotice.transform, new Vector2(0, -250), new Vector2(720, 100), 26);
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
