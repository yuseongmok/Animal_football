using System;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalFootball
{
    public sealed class RoundResults : MonoBehaviour
    {
        ArenaController arena;ArenaUI ui;GameObject shade;
        readonly RectTransform[] cards=new RectTransform[4];readonly Image[] portraits=new Image[4];
        readonly Text[] names=new Text[4],details=new Text[4];readonly CanvasGroup[] fades=new CanvasGroup[4];
        readonly bool[] celebrating=new bool[4];Text progress;float began;bool shown;
        readonly Text[] winnerTags=new Text[4];
        CanvasGroup rewardFade;Text outcome;bool localWin,draw;Color accent;
        readonly RectTransform[] celebration=new RectTransform[28];
        public void Build(ArenaController controller)
        {
            arena=controller;ui=arena.ui;
            var dim=FlowUI.Box(ui.transform,"Result backdrop",Vector2.zero,Vector2.zero,new Color(.03f,.08f,.12f,.65f));FlowUI.Stretch(dim,0);dim.GetComponent<Image>().raycastTarget=true;shade=dim.gameObject;
            dim.SetSiblingIndex(ui.resultPanel.transform.GetSiblingIndex());shade.SetActive(false);
            for(int i=0;i<4;i++){
                cards[i]=FlowUI.Box(ui.resultPanel.transform,"Result player "+i,Vector2.zero,new Vector2(260,300),new Color(.86f,.94f,.88f));
                fades[i]=cards[i].gameObject.AddComponent<CanvasGroup>();fades[i].blocksRaycasts=false;
                var pic=FlowUI.Box(cards[i],"Player portrait",new Vector2(0,33),new Vector2(185,185),Color.white);portraits[i]=pic.GetComponent<Image>();portraits[i].preserveAspect=true;
                names[i]=FlowUI.Label(cards[i],ui,"",30,new Vector2(0,-76),new Vector2(244,40));names[i].resizeTextForBestFit=true;names[i].resizeTextMinSize=22;names[i].resizeTextMaxSize=30;
                winnerTags[i]=FlowUI.Label(cards[i],ui,"",20,new Vector2(0,128),new Vector2(244,30));
                details[i]=FlowUI.Label(cards[i],ui,"",24,new Vector2(0,-120),new Vector2(244,36));
                cards[i].gameObject.SetActive(false);
            }
            progress=FlowUI.Label(ui.resultPanel.transform,ui,"",26,new Vector2(0,-200),new Vector2(1090,60));
            rewardFade=ui.resultReward.gameObject.AddComponent<CanvasGroup>();
            outcome=FlowUI.Label(ui.resultPanel.transform,ui,"VICTORY",23,new Vector2(0,323),new Vector2(1000,40));outcome.fontStyle=FontStyle.Bold;
            for(int i=0;i<celebration.Length;i++){celebration[i]=FlowUI.Box(ui.resultPanel.transform,"Victory confetti "+i,Vector2.zero,new Vector2(7,14),Color.white);celebration[i].GetComponent<Image>().raycastTarget=false;celebration[i].SetAsFirstSibling();}

        }
        public void Show(int winner,int reward,bool online)
        {
            ui.GetComponent<MobileCombatUI>()?.Close();ui.hud.SetActive(false);ui.joystick.ResetInput();
            shown=true;began=Time.unscaledTime;shade.SetActive(true);
            var m=arena.Match;draw=winner<0;localWin=!draw&&winner==(m.mode=="teams"?arena.LocalSide%2:arena.LocalSide);accent=draw?new Color(.65f,.7f,1):localWin?new Color(1,.82f,.18f):new Color(.55f,.75f,.9f);
            ui.resultPanel.GetComponent<Image>().color=localWin?new Color(.07f,.23f,.2f):new Color(.09f,.13f,.22f);outcome.text=draw?"DRAW":localWin?"VICTORY":"DEFEAT";outcome.color=accent;
            bool royale=m.mode=="royale",teams=m.mode=="teams";
            var panel=(RectTransform)ui.resultPanel.transform;panel.sizeDelta=new Vector2(1180,700);
            FlowUI.Place(ui.resultTitle.rectTransform,new Vector2(0,267),new Vector2(1100,70));ui.resultTitle.fontSize=42;
            FlowUI.Place(ui.resultScore.rectTransform,new Vector2(0,210),new Vector2(1000,65));ui.resultScore.fontSize=40;
            ui.resultScore.text=royale?"최종 순위":m.score[0]+"  :  "+m.score[1];
            if(royale)ui.resultTitle.text="배틀로얄 경기 결과";
            else if(winner<0)ui.resultTitle.text="멋진 승부 · 무승부!";
            else if(teams)ui.resultTitle.text=FourPlayerPresentation.SeatName(m.mode,winner)+" 승리!";
            else ui.resultTitle.text=winner==arena.LocalSide?"승리!":"다음 판은 내 차례!";
            ui.resultTitle.text=draw?"끝까지 팽팽한 승부!":localWin?"멋진 승리!":"아쉬운 패배 · 다시 도전!";
            if(royale&&m.ranking!=null){var mine=Array.Find(m.ranking,r=>r.side==arena.LocalSide);if(mine!=null)ui.resultTitle.text=localWin?"최후의 승자!":"최종 "+mine.rank+"위 · 다음엔 더 높이!";}
            ui.resultTitle.color=accent;ui.resultScore.color=new Color(1,.97f,.88f);ui.resultReward.color=accent;progress.color=new Color(.8f,.86f,.9f);
            int count=Mathf.Min(4,m.players.Count);
            for(int slot=0;slot<4;slot++){
                cards[slot].gameObject.SetActive(slot<count);if(slot>=count)continue;
                int side=teams?new[]{0,2,1,3}[slot]:slot;RankingEntry row=null;
                if(royale&&m.ranking!=null&&slot<m.ranking.Length){row=m.ranking[slot];side=row.side;}
                var player=m.players[side];bool mine=side==arena.LocalSide;
                portraits[slot].sprite=Resources.Load<Sprite>("Cutins/"+player.animal+"-character")??ui.portraits[AnimalInfo.Index(player.animal)];
                names[slot].text=(mine?"나 · ":"")+player.name;
                celebrating[slot]=winner>=0&&(teams?side%2==winner:side==winner);
                winnerTags[slot].text=celebrating[slot]?"★ WINNER ★":"";
                winnerTags[slot].color=FourPlayerPresentation.PlayerColor(m.mode,side)*.65f;winnerTags[slot].color=new Color(winnerTags[slot].color.r,winnerTags[slot].color.g,winnerTags[slot].color.b,1);
                details[slot].text=row!=null?row.rank+"위 · "+row.goals+"득점 / "+row.conceded+"실점"+(row.forfeited?"\n연결 이탈":""):teams?FourPlayerPresentation.SeatName(m.mode,side)+(celebrating[slot]?" · 승리":""):celebrating[slot]?"승리":"좋은 경기!";
                cards[slot].GetComponent<Image>().color=mine?new Color(.24f,.31f,.34f):new Color(.13f,.2f,.25f);names[slot].color=mine?accent:Color.white;details[slot].color=new Color(.8f,.89f,.9f);winnerTags[slot].color=new Color(1,.82f,.2f);
                cards[slot].anchoredPosition=new Vector2(count==2?(slot==0?-230:230):-420+280*slot,30);
                fades[slot].alpha=0;
            }
            FlowUI.Place(ui.resultReward.rectTransform,new Vector2(0,-145),new Vector2(1100,55));ui.resultReward.fontSize=30;
            var retry=ui.resultPanel.transform.Find("Play again");
            if(retry!=null){FlowUI.Place((RectTransform)retry,new Vector2(-185,-285),new Vector2(630,85));var text=retry.GetComponentInChildren<Text>();FlowUI.Stretch(text.rectTransform,12);text.fontSize=32;}
            FlowUI.Place((RectTransform)ui.resultHome.transform,new Vector2(365,-285),new Vector2(390,85));FlowUI.Stretch(ui.resultHome.GetComponentInChildren<Text>().rectTransform,12);ui.resultHome.GetComponentInChildren<Text>().text="로비로";
            progress.text=online?"계정의 보상을 확인하고 있어요…":"";
            rewardFade.alpha=0;
            if(!online)RefreshProgress(true);
        }
        public void RefreshProgress(bool success)
        {
            if(!shown||!ui.resultPanel.activeSelf)return;
            var p=arena.network.Profile;
            if(!success){progress.text="보상 잔액은 로비에서 다시 확인해주세요.";return;}
            if(p==null){progress.text="로그인하면 동물을 해금할 수 있어요.";return;}
            int next=Array.IndexOf(p.unlocked,"rabbit")<0?2:Array.IndexOf(p.unlocked,"giraffe")<0?3:Array.IndexOf(p.unlocked,"octopus")<0?4:Array.IndexOf(p.unlocked,"elephant")<0?5:Array.IndexOf(p.unlocked,"turtle")<0?6:Array.IndexOf(p.unlocked,"trex")<0?7:Array.IndexOf(p.unlocked,"monkey")<0?8:Array.IndexOf(p.unlocked,"fox")<0?9:Array.IndexOf(p.unlocked,"cat")<0?10:Array.IndexOf(p.unlocked,"unicorn")<0?11:Array.IndexOf(p.unlocked,"rudolph")<0?12:-1;
            if(next<0){progress.text="모든 동물 보유! 다른 선수로도 도전해보세요.";return;}
            int remaining=Mathf.Max(0,AnimalInfo.Costs[next]-p.coins);
            progress.text=remaining==0?AnimalInfo.Names[next]+" 해금 가능 · 동물 상점에서 영입하세요":AnimalInfo.Names[next]+" 해금까지 "+remaining+" C · 현재 "+p.coins+" C";
        }
        void LateUpdate()
        {
            if(!ui.resultPanel.activeSelf){shade.SetActive(false);shown=false;return;}
            if(!shown)return;
            Render(Time.unscaledTime-began);
        }
        public void Render(float age)
        {
            outcome.rectTransform.localScale=Vector3.one*(localWin?1+.12f*Mathf.Exp(-age*5)*Mathf.Sin(age*12):1);
            ui.resultTitle.rectTransform.localScale=Vector3.one*(localWin?1+.12f*Mathf.Exp(-age*5):1);
            for(int i=0;i<celebration.Length;i++){var r=celebration[i];r.gameObject.SetActive(localWin);if(!localWin)continue;float t=Mathf.Repeat(age*.35f+i*.137f,1);r.anchoredPosition=new Vector2(-555+i%14*85+Mathf.Sin(age+i)*12,340-t*680);r.localRotation=Quaternion.Euler(0,0,i*42+age*100);r.GetComponent<Image>().color=i%3==0?Color.white:accent;}

            rewardFade.alpha=Mathf.Clamp01((age-.65f)/.25f);
            for(int i=0;i<4;i++)if(cards[i].gameObject.activeSelf){
                fades[i].alpha=Mathf.Clamp01((age-.15f-.12f*i)/.25f);
                cards[i].localScale=Vector3.one*(1+.08f*Mathf.Sin(Mathf.Clamp01((age-.15f-.12f*i)/.4f)*Mathf.PI));
                portraits[i].rectTransform.anchoredPosition=new Vector2(0,33+(celebrating[i]?Mathf.Abs(Mathf.Sin(age*4+i)) * 8:0));
                portraits[i].rectTransform.localRotation=Quaternion.Euler(0,0,celebrating[i]?Mathf.Sin(age*3+i)*4:0);
            }
        }
    }
}
