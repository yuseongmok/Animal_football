using UnityEngine;
using UnityEngine.UI;

namespace AnimalFootball
{
    // Entirely local: learning never grants rewards or gates online play.
    public sealed class OptionalTutorial : MonoBehaviour
    {
        ArenaController arena; ArenaUI ui; ArenaFrontEnd front;
        GameObject menu, guide; Text heading, description, instruction;
        Button primary, secondary, next,jungle,glacier,mushroom,beach; AnimalKind previousAnimal;
        bool running, achieved, charged, welcome; int step, startingGoals;
        Vector2 start; string accountKey;
        public bool Running => running;
        public int Step => step;
        string SeenKey => "tutorial.offer.v1." + (arena.network.Profile?.id ?? "guest");

        public void Build(ArenaController controller)
        {
            arena=controller;ui=arena.ui;front=arena.GetComponent<ArenaFrontEnd>();
            var shade=FlowUI.Box(ui.transform,"Optional tutorial choice",Vector2.zero,Vector2.zero,new Color(0,0,0,.65f));
            FlowUI.Stretch(shade,0);shade.GetComponent<Image>().raycastTarget=true;menu=shade.gameObject;
            var card=FlowUI.Box(shade,"Choice card",Vector2.zero,new Vector2(1000,590),FlowUI.Cream);
            heading=FlowUI.Label(card,ui,"",42,new Vector2(0,210),new Vector2(930,70));
            description=FlowUI.Label(card,ui,"",30,new Vector2(0,65),new Vector2(900,180));
            primary=FlowUI.Button(card,ui,"바로 플레이",new Vector2(-230,-120),new Vector2(420,94),Primary);
            secondary=FlowUI.Button(card,ui,"조작 배워보기",new Vector2(230,-120),new Vector2(420,94),Begin);
            jungle=FlowUI.Button(card,ui,"정글 맵 체험",new Vector2(-345,-235),new Vector2(220,60),()=>{Dismiss();arena.StartJunglePractice();});
            glacier=FlowUI.Button(card,ui,"빙하 맵 체험",new Vector2(-115,-235),new Vector2(220,60),()=>{Dismiss();arena.StartGlacierPractice();});
            mushroom=FlowUI.Button(card,ui,"버섯 맵 체험",new Vector2(115,-235),new Vector2(220,60),()=>{Dismiss();arena.StartMushroomPractice();});
            beach=FlowUI.Button(card,ui,"해변 맵 체험",new Vector2(345,-235),new Vector2(220,60),()=>{Dismiss();arena.StartBeachPractice();});
            FlowUI.Button(card,ui,"닫기",new Vector2(385,210),new Vector2(150,60),Dismiss);
            menu.SetActive(false);
            var strip=FlowUI.Box(ui.hud.transform,"Tutorial instruction",new Vector2(0,-115),new Vector2(1000,125),FlowUI.Cream);
            strip.anchorMin=strip.anchorMax=new Vector2(.5f,1);guide=strip.gameObject;
            instruction=FlowUI.Label(strip,ui,"",28,new Vector2(-130,0),new Vector2(710,110));
            next=FlowUI.Button(strip,ui,"다음",new Vector2(380,0),new Vector2(210,80),Next);
            FlowUI.Button(strip,ui,"다시 배치",new Vector2(300,-105),new Vector2(180,60),ResetStage);
            FlowUI.Button(strip,ui,"나가기",new Vector2(100,-105),new Vector2(180,60),Exit);
            guide.SetActive(false);
        }
        void Offer(bool first)
        {
            welcome=first;heading.text=first?"처음 오셨나요?":"연습하기";
            jungle.gameObject.SetActive(!first);glacier.gameObject.SetActive(!first);mushroom.gameObject.SetActive(!first);beach.gameObject.SetActive(!first);
            description.text=first?"바로 경기를 즐겨도 좋아요!\n원하면 이동부터 궁극기까지 직접 배워보세요.\n나중에도 연습하기에서 시작할 수 있어요.":"혼자 AI와 연습하거나 조작을 배워보세요.\n튜토리얼은 염소로 진행하며 언제든 나갈 수 있어요.";
            primary.GetComponentInChildren<Text>().text=first?"바로 플레이":"AI와 자유 연습";
            secondary.GetComponentInChildren<Text>().text="조작 배워보기";
            menu.SetActive(true);menu.transform.SetAsLastSibling();
        }
        public void OpenPractice(){Offer(false);}
        void Remember(){PlayerPrefs.SetInt(SeenKey,1);PlayerPrefs.Save();}
        public void Dismiss(){Remember();menu.SetActive(false);}
        void Primary(){bool quick=welcome;Dismiss();if(quick)ui.GetComponent<MatchmakingUI>().QuickMatch();else arena.StartMatch(ArenaMode.Practice);}
        public void Begin()
        {
            Dismiss();previousAnimal=arena.selectedAnimal;arena.selectedAnimal=AnimalKind.Goat;
            arena.StartMatch(ArenaMode.Tutorial);running=true;step=0;guide.SetActive(true);ResetStage();
        }
        public void Exit()
        {
            Cleanup();arena.Home();front.OpenLobby();
        }
        void Cleanup(){if(!running)return;running=false;guide.SetActive(false);arena.selectedAnimal=previousAnimal;ui.UpdateSelection();}
        public void ResetStage()
        {
            if(!running)return;
            var m=arena.Match;var p=m.players[0];
            m.kickoff=m.freeze=m.goalDelay=0;m.cutin=null;m.projectiles.Clear();m.ice.Clear();m.effects.Clear();
            p.x=step==2?1100:570;p.y=380;p.vx=p.vy=0;p.fx=1;p.fy=0;p.mode="";p.stun=p.tumble=0;p.bumpCharge=0;p.bumpReleaseQueued=false;
            p.input=new V2();p.hits.Clear();p.cd.bump=p.cd.skill=p.cd.dash=0;p.energy=100;
            m.players[1].x=100;m.players[1].y=100;m.players[1].input=new V2();
            m.ball=new BallState{x=p.x+60,y=380};ui.joystick.ResetInput();
            start=new Vector2(p.x,p.y);startingGoals=m.score[0];achieved=charged=false;next.interactable=false;
            next.GetComponentInChildren<Text>().text=step==4?"완료 · 로비로":"다음";
            string[] lessons={"1 / 5  이동\n조이스틱 또는 WASD / 방향키로 움직여보세요.","2 / 5  차징 박치기\n박치기 버튼 또는 Q를 잠시 누른 뒤 놓아 공을 맞혀보세요.","3 / 5  골 넣기 →\n오른쪽 골대에 공을 넣어보세요. 빗나가면 다시 배치!","4 / 5  일반 스킬\n스킬 버튼 또는 E로 염소의 들이받기를 써보세요.","5 / 5  궁극기\n궁극기 버튼 또는 R로 사탄화를 써보세요."};
            instruction.text=lessons[step];
        }
        public void ActionAccepted(string action)
        {
            if(!running)return;
            if(action=="bump_start")charged=false;
            if(step==1&&action=="bump_release"&&arena.Match.players[0].bumpCharge>=.35f)charged=true;
            if(step==3&&action=="skill"||step==4&&action=="ult")CompleteStep();
        }
        void CompleteStep(){if(achieved)return;achieved=true;instruction.text=step==4?"잘했어요! 이제 경기에 도전해보세요.\n언제든 연습하기에서 다시 배울 수 있어요.":"잘했어요! 다음 단계로 넘어가세요.";UISound.Play(true);}
        public void Next(){if(!achieved||arena.Match.freeze>0)return;if(step==4){Exit();return;}step++;ResetStage();}
        void LateUpdate()
        {
            if(running&&arena.Mode!=ArenaMode.Tutorial){Cleanup();return;}
            if(!running){
                var profile=arena.network.Profile;
                if(profile!=null&&profile.nicknameSet&&profile.unlocked!=null&&profile.unlocked.Length>0&&string.IsNullOrEmpty(profile.pendingDraw?.id)&&front.home.activeInHierarchy&&!arena.InMatch&&!ui.onlinePanel.activeSelf&&!front.settings.activeSelf){
                    if(accountKey!=profile.id){accountKey=profile.id;if(PlayerPrefs.GetInt(SeenKey,0)==0)Offer(true);}
                }
                return;
            }
            var m=arena.Match;
            ui.timer.text="튜토리얼";ui.modeLabel.text="선택형 조작 연습";
            if(step==0&&Vector2.Distance(start,new Vector2(m.players[0].x,m.players[0].y))>100)CompleteStep();
            if(step==1&&charged)foreach(var effect in m.effects)if(effect.type=="bump_hit"&&effect.side==0)CompleteStep();
            if(step==2&&m.score[0]>startingGoals)CompleteStep();
            next.interactable=achieved&&m.freeze<=0&&m.goalDelay<=0;
        }
    }
}

