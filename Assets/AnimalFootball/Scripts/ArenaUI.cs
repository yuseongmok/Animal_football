using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalFootball
{
    public sealed class ArenaUI : MonoBehaviour
    {
        public GameObject lobby, hud, cutin, onlinePanel, shopPanel, resultPanel, helpPanel, portraitWarning;
        public ArenaJoystick joystick;
        public Button practice, motionLab, localVersus, online, back, help, helpClose;
        public Button[] animalButtons;
        public Image[] animalBorders;
        public Button charge, bringBall, accountClose, login, register, createRoom, joinRoom, logout, unlock, shop, shopClose, ad, payment, resultHome;
        public InputField username, password, room;
        public Text animalName, skillDescription, ultimateDescription, accountLabel, coins, status, score, timer, modeLabel, controlsHint, motionLabel, ultName, ultAnimal, resultTitle, resultScore, resultReward, onlineStatus, shopStatus, animalHelp;
        public Image cutinPortrait;
        public Sprite[] portraits, cutinSprites;
        public ArenaActionButton dash, bump, skill, ultimate;
        ArenaController arena;
        float noticeUntil;
        bool requestBusy;
        public string AuthStatus { get; private set; } = "아이디와 비밀번호를 입력해주세요.";
        public string selectedMode = "duel";
        public bool ControlsOpen { get; set; }
        public bool BlocksInput => ControlsOpen || onlinePanel.activeSelf || shopPanel.activeSelf || helpPanel.activeSelf || resultPanel.activeSelf;

        public void Bind(ArenaController controller)
        {
            arena = controller;
            if (Application.isPlaying && cutin.GetComponent<UltimateCutinFX>() == null) cutin.AddComponent<UltimateCutinFX>();
            for (int i = 0; i < animalButtons.Length; i++) { int captured = i; animalButtons[i].onClick.AddListener(() => arena.SelectAnimal(captured)); }
            practice.onClick.AddListener(() => GetComponent<OptionalTutorial>().OpenPractice());
            motionLab.onClick.AddListener(() => arena.StartMatch(ArenaMode.MotionLab));
            localVersus.onClick.AddListener(() => arena.StartMatch(ArenaMode.LocalVersus));
            online.onClick.AddListener(() => GetComponent<MatchmakingUI>().QuickMatch());
            back.onClick.AddListener(arena.Home); charge.onClick.AddListener(arena.Charge); bringBall.onClick.AddListener(arena.BringBall);
            help.onClick.AddListener(() => helpPanel.SetActive(true)); helpClose.onClick.AddListener(() => helpPanel.SetActive(false));
            accountClose.onClick.AddListener(() => { onlinePanel.SetActive(false); if (arena.Mode == ArenaMode.Lobby) arena.network.Disconnect(); });
            login.onClick.AddListener(() => Login(false)); register.onClick.AddListener(() => Login(true));
            createRoom.onClick.AddListener(() =>
            {
                if (requestBusy) return; requestBusy = true;
                arena.network.CreateRoom(response => { requestBusy = false; if (Error(response)) return; room.text = response.code; arena.Connect(response.code); }, selectedMode);
            });
            joinRoom.onClick.AddListener(() => arena.Connect(room.text));
            logout.onClick.AddListener(() => arena.network.Logout(response => { if (!Error(response)) { password.text = ""; UpdateAccount(); } }));
            unlock.onClick.AddListener(() => arena.network.Unlock(AnimalInfo.Ids[(int)arena.selectedAnimal], response => { if (!Error(response)) { UpdateAccount(); Notify("새로운 동물을 해금했어요!"); } }));
            shop.onClick.AddListener(() => { shopPanel.SetActive(true); shopStatus.text = "실제 광고나 청구가 없는 체험 상점입니다."; });
            shopClose.onClick.AddListener(() => shopPanel.SetActive(false));
            ad.onClick.AddListener(() => StartCoroutine(Demo("ad"))); payment.onClick.AddListener(() => StartCoroutine(Demo("payment")));
            resultHome.onClick.AddListener(arena.Home);
            dash.arena = bump.arena = skill.arena = ultimate.arena = arena;
            UpdateSelection(); UpdateAccount();
            FourPlayerPresentation.BuildModePicker(this, arena);
            gameObject.AddComponent<IdentityAndMatchIntro>().Build(arena);
            gameObject.AddComponent<MobileCombatUI>().Build(arena);
            gameObject.AddComponent<RoundResults>().Build(arena);
            gameObject.AddComponent<OptionalTutorial>().Build(arena);
        }
        bool Error(ApiResult result)
        {
            if (string.IsNullOrEmpty(result.error)) return false;
            onlineStatus.text = shopStatus.text = result.error; Notify(result.error); return true;
        }
        void Login(bool creating)
        {
            if (requestBusy) return; requestBusy = true; login.interactable = register.interactable = false; AuthStatus = onlineStatus.text = creating ? "계정을 만드는 중…" : "로그인 중…";
            arena.network.Login(username.text, password.text, creating, result =>
            {
                requestBusy = false; login.interactable = register.interactable = true; if (Error(result)) { AuthStatus = result.error; return; } password.text = ""; AuthStatus = "아이디와 비밀번호를 입력해주세요."; UpdateAccount();
                onlineStatus.text = "로그인 완료! 방을 만들거나 코드를 입력하세요.";
                arena.network.Track("load", Mathf.RoundToInt(Time.realtimeSinceStartup * 1000).ToString());
            });
        }
        IEnumerator Demo(string kind)
        {
            if (requestBusy) yield break;
            requestBusy = true; ApiResult start = null;
            arena.network.StartDemo(kind, result => start = result);
            while (start == null) yield return null;
            if (Error(start)) { requestBusy = false; yield break; }
            if (kind == "ad")
            {
                for (int i = 5; i > 0; i--) { shopStatus.text = "더미 광고 체험 · " + i + "초\n닫으면 보상을 받지 않아요."; yield return new WaitForSecondsRealtime(1); if (!shopPanel.activeSelf) { requestBusy = false; yield break; } }
            }
            shopStatus.text = kind == "payment" ? "모의 결제 처리 중 · 실제 청구 없음" : "보상 지급 중…";
            ApiResult complete = null; arena.network.CompleteDemo(start.receipt, result => complete = result);
            while (complete == null) yield return null;
            requestBusy = false; if (Error(complete)) yield break;
            shopStatus.text = complete.amount + " 코인을 받았어요!"; UpdateAccount();
        }
        public void UpdateAccount()
        {
            var profile = arena.network.Profile;
            accountLabel.text = profile == null ? "로그인 · 온라인 대전" : profile.name + " · " + profile.played + "전 " + profile.wins + "승";
            coins.text = (profile?.coins ?? 0) + " C";
            login.interactable = register.interactable = !requestBusy;
            createRoom.interactable = joinRoom.interactable = profile != null;
            logout.interactable = profile != null; unlock.interactable = profile != null;
            UpdateSelection();
            var front = arena.GetComponent<ArenaFrontEnd>(); if (front != null) front.Refresh();
        }
        public void UpdateSelection()
        {
            int i = (int)arena.selectedAnimal;
            animalName.text = AnimalInfo.Names[i]; skillDescription.text = "일반 스킬 · " + AnimalInfo.Skills[i]; ultimateDescription.text = "궁극기 · " + AnimalInfo.Ultimates[i];
            for (int n = 0; n < animalBorders.Length; n++) animalBorders[n].color = n == i ? new Color(1, .86f, .43f) : new Color(.88f, .93f, .81f);
            animalHelp.text = i switch
            {
                0 => "뿔을 뒤로 젖혔다가 강하게 들이받아요.\n사탄화하면 맵 끝까지 직선으로 돌진해요.",
                1 => "날개를 펼치고 배로 미끄러져요.\n회전하는 얼음 펭귄 두 마리가 얼음 길을 만들어요.",
                2 => "대쉬 버튼으로 세 번! 모두 쓰면 9초 후 충전돼요.\n쩜프킥은 표시된 원 안에서 조준한 뒤 다시 R!",
                3 => "목을 크게 휘둘러 넓은 범위를 쳐내요.\n궁극기는 목과 다리를 펼쳐 회전하며 전진해요.",
                _ => "촉수를 뻗어 첫 상대나 공을 당겨요.\n먹물은 상대를 밀치고 잠시 시야를 가려요."
            };
            bool owned = i < 2 || (arena.network.Profile?.unlocked != null && Array.IndexOf(arena.network.Profile.unlocked, AnimalInfo.Ids[i]) >= 0);
            unlock.GetComponentInChildren<Text>().text = owned ? "해금 완료" : (AnimalInfo.Names[i] + " 해금 · " + AnimalInfo.Costs[i] + " C");
            unlock.interactable = !owned && arena.network.Profile != null;
        }
        public void ShowLobby()
        {
            help.gameObject.SetActive(true);
            lobby.SetActive(true); hud.SetActive(false); cutin.SetActive(false); resultPanel.SetActive(false); onlinePanel.SetActive(false); shopPanel.SetActive(false);
            status.text = ""; UpdateSelection();
        }
        public void ShowMatch(ArenaMode mode)
        {
            help.gameObject.SetActive(false); helpPanel.SetActive(false);
            lobby.SetActive(false); hud.SetActive(true); onlinePanel.SetActive(false); resultPanel.SetActive(false); shopPanel.SetActive(false); status.text = "";
            bool training = mode == ArenaMode.MotionLab;
            charge.gameObject.SetActive(training); bringBall.gameObject.SetActive(training);
            modeLabel.text = mode switch { ArenaMode.Practice => "AI PRACTICE", ArenaMode.MotionLab => "MOTION LAB", ArenaMode.LocalVersus => "LOCAL 1 VS 1", _ => "ONLINE 1 VS 1" };
            controlsHint.text = mode == ArenaMode.LocalVersus ? "P1  WASD · Q / SPACE / E / R     |     P2  방향키 · J / K / L / U" : "이동 WASD / 방향키     박치기 Q     대쉬 SPACE     스킬 E     궁극기 R";
        }
        public void SetRoom(string code) { onlineStatus.text = "방 코드  " + code + "\n친구가 같은 코드를 입력하면 시작합니다."; }
        public void SetWaiting(NetworkEnvelope message)
        {
            string text = FourPlayerPresentation.ModeName(message.mode) + " · 방 " + message.code + " · " + message.count + "/" + message.capacity + "명\n";
            if (message.roster != null) foreach (var p in message.roster) text += FourPlayerPresentation.SeatName(message.mode, p.side) + " " + p.name + "  ";
            onlineStatus.supportRichText = false; onlineStatus.text = text + "\n모두 입장하면 자동으로 시작합니다.";
        }
        public void Notify(string message, float seconds = 4) { status.text = message; noticeUntil = Time.unscaledTime + seconds; }
        public void UpdateHud(MatchState match, AnimalView[] players)
        {
            if (Time.unscaledTime > noticeUntil) status.text = "";
            portraitWarning.SetActive(Screen.height > Screen.width && arena.InMatch);
            if (!arena.InMatch) return;
            score.text = match.mode == "royale" ? "서" + match.score[0] + " 동" + match.score[1] + " 북" + match.score[2] + " 남" + match.score[3] : match.score[0] + "   :   " + match.score[1];
            score.fontSize = match.mode == "royale" ? 23 : 36; score.verticalOverflow = VerticalWrapMode.Overflow;
            int seconds = Mathf.CeilToInt(match.remaining); timer.text = arena.Mode == ArenaMode.MotionLab ? "연습" : (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            var p = match.players[arena.LocalSide];
            if (skill.icon != null) skill.icon.sprite = portraits[AnimalInfo.Index(p.animal)];
            if (ultimate.icon != null) ultimate.icon.sprite = portraits[AnimalInfo.Index(p.animal)];
            bool touch = GetComponent<MobileCombatUI>()?.Compact ?? Application.isMobilePlatform;
            controlsHint.gameObject.SetActive(!touch);
            bool rabbit = p.animal == "rabbit"; skill.displayOnly = rabbit;
            dash.Show(p.cd.dash / (rabbit ? (p.charges > 0 ? .24f : 9) : 3), rabbit ? (p.charges > 0 ? p.charges + "/3" : p.cd.skill.ToString("0.0")) : p.cd.dash > 0 ? p.cd.dash.ToString("0.0") : touch ? "" : "SPACE");
            bump.Show(p.mode == "charge" ? p.bumpCharge : p.cd.bump / .65f, p.mode == "charge" ? Mathf.RoundToInt(p.bumpCharge * 100) + "%" : touch ? "길게 누르기" : "Q 길게");
            skill.Show(p.cd.skill / AnimalInfo.Cooldowns[AnimalInfo.Index(p.animal)], rabbit ? (p.cd.skill > 0 ? p.cd.skill.ToString("0.0") + "초" : "준비") : touch ? (p.cd.skill > 0 ? p.cd.skill.ToString("0.0") : "") : AnimalInfo.Skills[AnimalInfo.Index(p.animal)]);
            ultimate.Show((p.mode == "aim" || p.mode == "eleaim") ? 0 : 1 - p.energy / 100, p.mode == "eleaim" ? "다시 눌러 착지" : p.mode == "aim" ? "다시 눌러 발사" : p.energy >= 100 ? "READY!" : Mathf.FloorToInt(p.energy) + "%");
            motionLabel.text = arena.Mode == ArenaMode.MotionLab ? "현재 모션: " + players[0].CurrentMotion + "  ·  로비에서 동물을 바꿔 체험하세요" : "";
            if (p.mode == "aim") status.text = touch ? "원 안에서 위치 지정 · 궁극기로 발사" : "원 안에서 착지 지점 지정 · R 또는 궁극기로 발사";
            if(p.mode=="eleaim")status.text=touch?"조이스틱으로 위치 이동 · 궁극기로 내려찍기":"방향키 / WASD로 위치 이동 · R로 내려찍기";
            if(p.mode=="trunk"&&!string.IsNullOrEmpty(p.grabTarget)){status.text=(touch?"조이스틱으로 던질 방향 선택":"방향키 / WASD로 던질 방향 선택")+" · "+p.grabHold.ToString("0.0")+"초 후 던지기";skill.Show(1-p.grabHold,p.grabHold.ToString("0.0")+"초");}
            if(p.animal=="turtle"&&p.shellAway>0){skill.displayOnly=true;skill.Show(1,"껍질 복귀 중");status.text="껍질이 돌아올 때까지 이동과 박치기를 사용할 수 있어요";}
            if(match.players.Exists(owner=>owner.animal=="trex"&&owner.mode=="mawhold"&&owner.id==p.grabbedBy))status.text="티라노에게 삼켜졌어요! 잠시 후 뱉어집니다";
            if(p.mode=="mawhold"){skill.displayOnly=false;skill.Show(0,"뱉기");status.text="방향 조준 · 다시 눌러 뱉기 · "+p.grabHold.ToString("0.0")+"초";}
            if(p.mode=="hide"){skill.displayOnly=false;skill.Show(0,"숨기 해제");status.text="다시 눌러 나오기 · "+p.modeTime.ToString("0.0")+"초";}
            status.rectTransform.anchoredPosition = new Vector2(0, (p.mode == "aim" || p.mode == "eleaim" || p.mode=="trunk" || p.mode=="mawhold" || p.mode=="hide" || (p.animal=="turtle"&&p.shellAway>0)) ? 210 : -320);
            bool show = match.freeze > 0 && match.cutin != null;
            cutin.SetActive(show);
            if (show)
            {
                int animal = AnimalInfo.Index(match.cutin.animal); cutinPortrait.sprite = cutinSprites[animal]; ultName.text = AnimalInfo.Ultimates[animal]; ultAnimal.text = AnimalInfo.Names[animal] + "  ·  ULTIMATE";
            }
        }
        public void ShowResult(int winner, int[] scores, int reward, bool onlineMatch)
        {
            resultPanel.SetActive(true); cutin.SetActive(false);
            resultTitle.text = winner == -1 ? "무승부!" : winner == (arena.Match.mode == "teams" ? arena.LocalSide % 2 : arena.LocalSide) ? "우리 팀의 승리!" : "다음 판은 우리 차례!";
            resultScore.text = scores[0] + " : " + scores[1]; resultReward.text = onlineMatch ? "경기 보상 +" + reward + " C" : "연습 경기 · 온라인 대전에서 코인을 모아요";
            arena.GetComponent<MatchPresentation>()?.Result(winner, reward, onlineMatch);
            arena.GetComponent<FourPlayerPresentation>()?.ShowRanking();
            GetComponent<RoundResults>()?.Show(winner,reward,onlineMatch);
        }
    }
}
