using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    public sealed class FourPlayerPresentation : MonoBehaviour
    {
        ArenaController arena;
        readonly SpriteRenderer[] goals = new SpriteRenderer[4];
        readonly Text[] names = new Text[4], goalNames = new Text[4];
        readonly AnimalView[] cachedViews = new AnimalView[4];
        readonly SpriteRenderer[][] bodyParts = new SpriteRenderer[4][];
        Text standings;
        RectTransform hud;
        public static string ModeName(string mode) => mode == "royale" ? "4인 배틀로얄" : mode == "teams" ? "2대2 팀전" : "1대1 대전";
        public static string SeatName(string mode, int side) => mode == "royale" ? new[] { "서쪽", "동쪽", "북쪽", "남쪽" }[Mathf.Clamp(side, 0, 3)] : side % 2 == 0 ? "민트 팀" : "코랄 팀";
        public static Color SeatColor(int side) => side switch { 0 => new Color(.35f, 1, .75f), 1 => new Color(1, .48f, .38f), 2 => new Color(.45f, .75f, 1), _ => new Color(1, .8f, .25f) };
        public static Color PlayerColor(string mode, int side) => SeatColor(mode == "teams" ? side % 2 : side);
        public static string GoalLabel(MatchState match, int side, int localSide)
        {
            if (match.mode == "teams") return (side == localSide % 2 ? "우리 골대" : "상대 골대") + " · " + SeatName(match.mode, side);
            string owner = side < match.players.Count ? match.players[side].name : SeatName(match.mode, side);
            return (side == localSide ? "내 골대 · " : "") + owner;
        }
        public static void BuildModePicker(ArenaUI ui, ArenaController controller = null)
        {
            if (ui.GetComponent<MatchmakingUI>() != null) return;
            ui.gameObject.AddComponent<MatchmakingUI>().Build(ui, controller != null ? controller : FindFirstObjectByType<ArenaController>());
        }
        Text Label(string name, Vector2 size, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text)); go.transform.SetParent(hud, false);
            var text = go.GetComponent<Text>(); text.font = arena.ui.score.font; text.fontSize = fontSize; text.supportRichText = false; text.raycastTarget = false; text.alignment = TextAnchor.MiddleCenter;
            text.rectTransform.sizeDelta = size; text.color = Color.white;
            var outline = go.AddComponent<Outline>(); outline.effectColor = new Color(.1f, .18f, .15f); outline.effectDistance = new Vector2(1, -1); return text;
        }
        void Start()
        {
            arena = GetComponent<ArenaController>(); hud = (RectTransform)arena.ui.hud.transform;
            goals[0] = GameObject.Find("Left goal").GetComponent<SpriteRenderer>(); goals[1] = GameObject.Find("Right goal").GetComponent<SpriteRenderer>();
            for (int i = 2; i < 4; i++)
            {
                goals[i] = Instantiate(goals[0], goals[0].transform.parent); goals[i].name = i == 2 ? "North goal" : "South goal";
                goals[i].transform.position = new Vector3(0, i == 2 ? 6.7f : -6.7f, 0); goals[i].transform.rotation = Quaternion.Euler(0, 0, i == 2 ? -90 : 90); goals[i].enabled = false;
            }
            for (int i = 0; i < 4; i++) {
                names[i] = Label("Player name " + i, new Vector2(290, 28), 20);
                goalNames[i] = Label("Goal owner " + i, new Vector2(300, 64), 24);
                names[i].resizeTextForBestFit = true; names[i].resizeTextMinSize = 16; names[i].resizeTextMaxSize = 20;
                names[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                names[i].verticalOverflow = VerticalWrapMode.Truncate;
                goalNames[i].verticalOverflow = VerticalWrapMode.Overflow;
            }
            standings = Label("Battle standings", new Vector2(360, 45), 16); standings.rectTransform.anchoredPosition = new Vector2(430, 320);
        }
        void Place(Text text, Vector3 world, float above = 0)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, arena.gameCamera.WorldToScreenPoint(world), null, out var point);
            var half = text.rectTransform.sizeDelta * .5f;
            point.y += above;
            point.x = Mathf.Clamp(point.x, hud.rect.xMin + half.x + 8, hud.rect.xMax - half.x - 8);
            point.y = Mathf.Clamp(point.y, hud.rect.yMin + half.y + 8, hud.rect.yMax - half.y - 8);
            text.rectTransform.anchoredPosition = point;
        }
        void LateUpdate()
        {
            var m = arena.Match; if (m == null) return; bool royale = arena.InMatch && m.mode == "royale";
            goals[2].enabled = goals[3].enabled = royale;
            // Move the existing top HUD away from the north goal mouth.
            arena.ui.score.transform.parent.GetComponent<RectTransform>().anchoredPosition = new Vector2(royale ? -365 : 0, -55);
            standings.gameObject.SetActive(royale); standings.text = "내 골대: " + SeatName(m.mode, arena.LocalSide) + " · 득점 / 실점";
            for (int i = 0; i < 4; i++)
            {
                bool visible = arena.InMatch && i < m.players.Count && !FoxView.Hidden(m,m.players[i],arena.LocalSide) && !m.players[i].forfeited && !m.players.Exists(owner=>owner.animal=="trex"&&owner.mode=="mawhold"&&owner.id==m.players[i].grabbedBy);
                names[i].gameObject.SetActive(visible); goalNames[i].gameObject.SetActive(arena.InMatch && (i < 2 || royale));
                goals[i].color = PlayerColor(m.mode, i);
                goalNames[i].text = GoalLabel(m, i, arena.LocalSide); goalNames[i].color = PlayerColor(m.mode, i);
                Place(goalNames[i], goals[i].transform.position + (i < 2 ? Vector3.up * 2.4f : Vector3.right * 3.5f));
                if (!visible) continue;
                var p = m.players[i]; names[i].color = PlayerColor(m.mode, i);
                names[i].text = (i == arena.LocalSide ? "나 · " : "") + p.name;
                var view = arena.scenePlayers[i];
                if (cachedViews[i] != view) { cachedViews[i] = view; bodyParts[i] = view.facing.GetComponentsInChildren<SpriteRenderer>(true); }
                Vector3 top = view.transform.position;
                foreach (var part in bodyParts[i])
                    top.y = NameplateArtBounds.Top(part, top.y);
                top.y = NameplateArtBounds.Top(view.groundPose, top.y);
                top.y = NameplateArtBounds.Top(view.transitionPose, top.y);
                Place(names[i], top, names[i].rectTransform.sizeDelta.y * .5f + 4);
            }
        }
        public void ShowRanking()
        {
            var m = arena.Match; if (m.mode != "royale" || m.ranking == null) return;
            var ui = arena.ui; ui.resultTitle.text = "배틀로얄 경기 결과";
            ui.resultScore.fontSize = 23; ui.resultScore.supportRichText = false; ui.resultScore.rectTransform.sizeDelta = new Vector2(680, 185); ui.resultScore.rectTransform.anchoredPosition = new Vector2(0, 70);
            string result = "순위     선수                         득점 / 실점\n";
            foreach (var row in m.ranking) result += row.rank + "위   " + (row.side == arena.LocalSide ? "[나] " : "") + row.name + "   " + row.goals + " / " + row.conceded + (row.forfeited ? " · 이탈" : "") + "\n";
            ui.resultScore.text = result;
        }
    }
}
