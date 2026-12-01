using UnityEngine;
using UnityEngine.UI;

namespace AnimalFootball
{
    // Presentation uses real time; it never changes authoritative match time.
    public sealed class MatchPresentation : MonoBehaviour
    {
        ArenaController arena;
        GameObject banner;
        RectTransform bannerRect;
        CanvasGroup bannerAlpha;
        Text goalTitle, goalCaption;
        Image goalPortrait, resultPortrait;
        readonly RectTransform[] confetti = new RectTransform[24];
        readonly Transform[] goals = new Transform[4];
        readonly Vector3[] goalScale = new Vector3[4];
        Image goalStripe;
        bool scoredByPlayer;
        readonly float[] previousCharge = new float[4], previousBump = new float[4];
        int left, right, scorer, effectId, cutinId, goalId;
        float goalStart = -10, resultStart = -10, lastHit = -10, previousClock;
        bool active, resultVisible;
        int reward;

        public void ResetMatch()
        {
            active = true; left = right = effectId = cutinId = goalId = 0; previousClock = 0;
            goalStart = -10; resultVisible = false;
            for (int i = 0; i < 4; i++) previousCharge[i] = previousBump[i] = 0;
        }

        void Start()
        {
            arena = GetComponent<ArenaController>();
            var ui = arena.ui;
            banner = new GameObject("Goal celebration", typeof(RectTransform), typeof(CanvasGroup));
            bannerRect = (RectTransform)banner.transform;
            bannerRect.SetParent(ui.hud.transform, false);
            bannerRect.anchorMin = bannerRect.anchorMax = new Vector2(.5f, .5f);
            bannerRect.sizeDelta = new Vector2(600, 180);
            bannerRect.anchoredPosition = new Vector2(0, 95);
            bannerAlpha = banner.GetComponent<CanvasGroup>(); bannerAlpha.blocksRaycasts = false;
            var plate=Picture(banner.transform,Vector2.zero,new Vector2(700,190));plate.color=new Color(.04f,.10f,.12f,.88f);
            goalStripe=Picture(banner.transform,new Vector2(0,-90),new Vector2(700,8));
            goalTitle = Label(banner.transform, "GOAL!", 80, new Vector2(35, 30), new Vector2(430, 110));
            goalTitle.color = new Color(1, .84f, .12f);
            var outline = goalTitle.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(.12f, .2f, .18f); outline.effectDistance = new Vector2(3, -3);
            goalCaption = Label(banner.transform, "", 28, new Vector2(40, -42), new Vector2(520, 65));
            goalPortrait = Picture(banner.transform, new Vector2(-235, 12), new Vector2(120, 120));
            for (int i = 0; i < confetti.Length; i++)
            {
                var image = Picture(banner.transform, Vector2.zero, new Vector2(9, 18));
                image.color = i % 3 == 0 ? new Color(1, .82f, .12f) : i % 3 == 1 ? new Color(.2f, .9f, .75f) : new Color(1, .48f, .4f);
                confetti[i] = image.rectTransform;
            }
            banner.SetActive(false);
            goals[0] = GameObject.Find("Left goal")?.transform; goals[1] = GameObject.Find("Right goal")?.transform;
            for (int i = 0; i < 2; i++) if (goals[i] != null) goalScale[i] = goals[i].localScale;

            var result = (RectTransform)ui.resultPanel.transform;
            result.sizeDelta = new Vector2(740, 510);
            ui.resultTitle.rectTransform.anchoredPosition = new Vector2(0, 192);
            ui.resultScore.rectTransform.anchoredPosition = new Vector2(65, 68);
            ui.resultScore.rectTransform.sizeDelta = new Vector2(450, 90);
            ui.resultScore.verticalOverflow = VerticalWrapMode.Overflow;
            ui.resultReward.rectTransform.anchoredPosition = new Vector2(0, -45);
            resultPortrait = Picture(result, new Vector2(-235, 65), new Vector2(135, 135));
            var retry = Instantiate(ui.resultHome, result);
            retry.name = "Play again";
            var retryRect = (RectTransform)retry.transform;
            retryRect.anchoredPosition = new Vector2(0, -122);
            retryRect.sizeDelta = new Vector2(550, 60);
            retry.onClick = new Button.ButtonClickedEvent();
            retry.onClick.AddListener(() =>
            {
                UISound.Play(false);
                if (arena.Mode == ArenaMode.Online) {
                    bool automatic=ui.GetComponent<MatchmakingUI>().LastMatchAutomatic;
                    arena.Home();
                    if(automatic)ui.GetComponent<MatchmakingUI>().QuickMatch();else ui.GetComponent<MatchmakingUI>().OpenFriends();
                }
                else arena.StartMatch(arena.Mode);
            });
            retry.GetComponentInChildren<Text>().text = "한 판 더!";
            retry.gameObject.AddComponent<RetryCaption>().arena = arena;
            ui.resultHome.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -195);
            ui.resultHome.GetComponent<Image>().color = new Color(.79f, .88f, .82f);
        }
        public static string GoalCaption(MatchState match)
        {
            int actor=match.goalToucher;
            bool valid=actor>=0&&actor<match.players.Count;
            bool own=valid&&(match.mode=="royale"?actor==match.lastGoal:actor%2==match.lastGoal);
            string who=valid?match.players[actor].name+(own?" · 자책골":" 득점!"):match.mode=="royale"?"실점 기록":FourPlayerPresentation.SeatName(match.mode,1-match.lastGoal)+" 득점!";
            return who+"\n"+(match.mode=="royale"?FourPlayerPresentation.SeatName(match.mode,match.lastGoal)+" 골대 실점":match.score[0]+" : "+match.score[1]);
        }
        Text Label(Transform parent, string value, int size, Vector2 position, Vector2 bounds)
        {
            var go = new GameObject(value, typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>(); text.font = arena.ui.resultTitle.font; text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter; text.color = new Color(1, .98f, .88f); text.text = value; text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.sizeDelta = bounds; text.rectTransform.anchoredPosition = position; return text;
        }
        Image Picture(Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject("Celebration graphic", typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>(); image.raycastTarget = false; image.preserveAspect = true;
            image.rectTransform.anchoredPosition = position; image.rectTransform.sizeDelta = size; return image;
        }
        public void Result(int winner, int coins, bool online)
        {
            if (arena == null) return;
            resultPortrait.enabled = arena.ui.GetComponent<RoundResults>() == null && arena.Match.mode != "royale";
            arena.ui.resultScore.fontSize = 48; arena.ui.resultScore.rectTransform.sizeDelta = new Vector2(450, 90); arena.ui.resultScore.rectTransform.anchoredPosition = new Vector2(65, 68);
            reward = coins; resultStart = Time.unscaledTime; resultVisible = true;
            resultPortrait.sprite = arena.ui.portraits[AnimalInfo.Index(arena.Match.players[winner < 0 ? arena.LocalSide : winner].animal)];
            UISound.Cue(winner < 0 ? "draw" : winner == (arena.Match.mode == "teams" ? arena.LocalSide % 2 : arena.LocalSide) ? "victory" : "defeat");
        }
        void LateUpdate()
        {
            var match = arena.Match;
            if (match == null) return;
            if (!arena.InMatch || !active || match.clock < previousClock)
            {
                left = match.score[0]; right = match.score[1]; effectId = cutinId = 0;
                goalStart = -10; banner.SetActive(false);
                for (int i = 0; i < 4; i++) previousCharge[i] = previousBump[i] = 0;
            }
            // A rematch can start without a frame in the lobby.
            if (match.score[0] < left || match.score[1] < right) { left = match.score[0]; right = match.score[1]; effectId = cutinId = 0; goalStart = -10; }
            active = arena.InMatch;
            previousClock = match.clock;
            if (!active) { RestoreGoals(); return; }
            if (match.goalId > goalId || (match.players.Count == 2 && (match.score[0] > left || match.score[1] > right)))
            {
                scorer = match.goalToucher; goalId = match.goalId; left = match.score[0]; right = match.score[1]; goalStart = Time.unscaledTime;
                bool valid=scorer>=0&&scorer<match.players.Count;
                scoredByPlayer=valid&&(match.mode=="royale"?scorer!=match.lastGoal:scorer%2!=match.lastGoal);
                goalPortrait.enabled=valid;
                if(valid)goalPortrait.sprite = arena.ui.portraits[AnimalInfo.Index(match.players[scorer].animal)];
                Color teamColor=match.mode=="royale"?FourPlayerPresentation.SeatColor(scoredByPlayer?scorer:match.lastGoal):FourPlayerPresentation.SeatColor(1-match.lastGoal);
                goalTitle.color=goalStripe.color=teamColor;
                for(int i=0;i<confetti.Length;i++)confetti[i].GetComponent<Image>().color=i%3==0?Color.white:teamColor;
                goalCaption.supportRichText = false;
                goalCaption.text = GoalCaption(match);
                UISound.Cue("goal");
            }
            float t = Time.unscaledTime - goalStart;
            bool celebrating = match.goalDelay > 0 && t < 1.6f && !arena.ui.resultPanel.activeSelf;
            banner.SetActive(celebrating);
            RestoreGoals();
            if (celebrating)
            {
                bannerAlpha.alpha = Mathf.Clamp01((1.6f - t) / .25f);
                bannerRect.localScale = Vector3.one * (1 + Mathf.Sin(t * 16) * Mathf.Exp(-t * 7) * .22f);
                goalPortrait.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 10) * 9);
                if(scoredByPlayer){
                    var view = arena.scenePlayers[scorer];
                    view.facing.localPosition += Vector3.up * Mathf.Abs(Mathf.Sin(t * 8)) * .35f;
                    view.facing.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 12) * 8);
                }
                int goal = match.goalId > 0 ? match.lastGoal : 1 - scorer;
                if (goal >= 0 && goal < goals.Length && goals[goal] != null) goals[goal].localScale = Vector3.Scale(goalScale[goal], new Vector3(1 + Mathf.Sin(t * 40) * Mathf.Exp(-t * 5) * .16f, 1, 1));
                for (int i = 0; i < confetti.Length; i++)
                {
                    float direction = (i % 2 == 0 ? -1 : 1);
                    confetti[i].anchoredPosition = new Vector2(direction * (90 + (i % 7) * 42) * t, 60 + (140 + i % 5 * 25) * t - 180 * t * t);
                    confetti[i].localRotation = Quaternion.Euler(0, 0, i * 41 + t * 220 * direction);
                }
            }
            for (int i = 0; i < match.players.Count; i++)
            {
                var p = match.players[i];
                if (p.bumpCharge >= .999f && previousCharge[i] < .999f && p.mode == "charge" && i == arena.LocalSide) UISound.Cue("ready");
                if (p.cd.bump > previousBump[i] + .25f) UISound.Cue("bump");
                previousCharge[i] = p.bumpCharge; previousBump[i] = p.cd.bump;
            }
            foreach (var e in match.effects)
            {
                if (e.id <= effectId) continue;
                if (e.type == "hit" && Time.unscaledTime - lastHit > .07f) { UISound.Cue("hit"); lastHit = Time.unscaledTime; }
                effectId = Mathf.Max(effectId, e.id);
            }
            if (match.freeze > 0 && match.cutin != null && match.cutin.id != cutinId) { cutinId = match.cutin.id; UISound.Cue("ultimate"); }
            if (arena.ui.resultPanel.activeSelf && resultVisible)
            {
                float age = Time.unscaledTime - resultStart;
                arena.ui.resultPanel.transform.localScale = Vector3.one * (1 - .12f * Mathf.Exp(-age * 9) * Mathf.Cos(age * 15));
                resultPortrait.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(age * 4) * 4);
                if (arena.Mode == ArenaMode.Online) arena.ui.resultReward.text = "경기 보상 +" + Mathf.RoundToInt(reward * Mathf.Clamp01((age-.65f) / .8f)) + " C";
            }
            else { resultVisible = false; arena.ui.resultPanel.transform.localScale = Vector3.one; }
        }
        void RestoreGoals() { for (int i = 0; i < 4; i++) {
            if(goals[i]==null&&i>=2){goals[i]=GameObject.Find(i==2?"North goal":"South goal")?.transform;if(goals[i]!=null)goalScale[i]=goals[i].localScale;}
            if (goals[i] != null) goals[i].localScale = goalScale[i];
        } }
        void OnDisable() { RestoreGoals(); }
    }
    public sealed class RetryCaption : MonoBehaviour
    {
        public ArenaController arena;
        void OnEnable() { if (arena != null) GetComponentInChildren<Text>().text = arena.Mode == ArenaMode.Online ? (arena.ui.GetComponent<MatchmakingUI>().LastMatchAutomatic ? "다시 매칭" : "친구와 새 경기") : "한 판 더!"; }
    }
}
