using System;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalFootball
{
    // Reuses the game's portraits and fonts: no video download or extra texture atlas.
    public sealed class IdentityAndMatchIntro : MonoBehaviour
    {
        ArenaController arena;
        ArenaUI ui;
        GameObject nicknameScreen, versusScreen;
        public bool IsShowing => versusScreen != null && versusScreen.activeInHierarchy;
        InputField nickname;
        Button save, signOut;
        Text nicknameNotice, title, caption, versus;
        Image progress;
        readonly RectTransform[] cards = new RectTransform[4];
        readonly RectTransform[] portraits = new RectTransform[4];
        readonly Text[] names = new Text[4], labels = new Text[4];
        readonly Image[] art = new Image[4], plates = new Image[4];
        readonly Vector2[] destinations = new Vector2[4];
        readonly Image[] frames=new Image[4], backdrops=new Image[4];
        readonly Text[] badges=new Text[4];
        readonly CanvasGroup[] cardAlpha=new CanvasGroup[4];
        readonly RectTransform[] streaks=new RectTransform[12];
        Text eyebrow,sideLeft,sideRight; RectTransform seal; GameObject previewControls;
        bool preview; string previewMode="teams"; int lastBeat=-1;
        string editingId,mapHint="";
        bool saving, impact;
        MapArrivalPanel mapArrival;string introMap="stadium";bool introStarted;float waitingSince;
        public bool PresentationComplete=>!IsShowing||(introStarted&&Time.unscaledTime-began>=duration+MapArrivalPanel.Seconds);
        float began, duration;
        int participants;
        static readonly Color Ink = new Color(.10f, .13f, .23f);
        static readonly Color Cream = new Color(1, .98f, .89f);
        static readonly Color[] SeatColors = { new Color(.08f,.64f,.51f), new Color(1,.35f,.25f), new Color(.61f,.30f,.95f), new Color(.18f,.53f,.94f) };

        public void Build(ArenaController controller)
        {
            arena = controller; ui = arena.ui;
            nicknameScreen = Cover("Choose nickname", new Color(.84f,.95f,.90f));
            var panel = Box(nicknameScreen.transform, "Nickname card", Vector2.zero, new Vector2(1000,690), Cream);
            Text(panel, "나의 선수 이름", 46, new Vector2(0,255), new Vector2(900,80), Ink);
            Text(panel, "경기에서 친구와 상대에게 보일 닉네임이에요", 30, new Vector2(0,175), new Vector2(900,65), Ink);
            nickname = Instantiate(ui.username, panel); nickname.name = "Nickname input"; nickname.text = "";
            nickname.onValueChanged = new InputField.OnChangeEvent(); nickname.onEndEdit = new InputField.EndEditEvent();
            nickname.contentType = InputField.ContentType.Standard; nickname.characterLimit = 10;
            Place((RectTransform)nickname.transform, new Vector2(0,65), new Vector2(860,100));
            foreach (var t in nickname.GetComponentsInChildren<Text>(true)) { t.fontSize=36; t.resizeTextForBestFit=false; t.supportRichText=false; Stretch(t.rectTransform, 20); }
            ((Text)nickname.placeholder).text = "닉네임 · 2~10자";
            save = Button(panel, "이 이름으로 시작", new Vector2(0,-65), new Vector2(860,100), SaveNickname);
            nicknameNotice = Text(panel, "한글·영문·숫자·밑줄 사용 가능\n설정한 닉네임은 계정에 저장돼요", 28, new Vector2(0,-180), new Vector2(880,100), Ink);
            signOut = Button(panel, "다른 계정으로 로그인", new Vector2(0,-285), new Vector2(500,65), () => arena.GetComponent<ArenaFrontEnd>().SignOut());
            signOut.GetComponent<Image>().color = new Color(.78f,.89f,.83f);
            signOut.GetComponentInChildren<Text>().fontSize=26;

            versusScreen = Cover("Match versus introduction", Ink);
            for(int i=0;i<4;i++){
                var band=Box(versusScreen.transform,"Arena color lane "+i,new Vector2(-540+i*360,0),new Vector2(420,1500),SeatColors[i]);band.localRotation=Quaternion.Euler(0,0,-9);backdrops[i]=band.GetComponent<Image>();
            }
            for(int i=0;i<12;i++){streaks[i]=Box(versusScreen.transform,"Moving stadium light "+i,Vector2.zero,new Vector2(220+i%3*100,3+i%2*3),new Color(1,1,1,.09f));streaks[i].localRotation=Quaternion.Euler(0,0,12);}
            Box(versusScreen.transform,"Header shade",new Vector2(0,310),new Vector2(2400,150),new Color(.03f,.06f,.12f,.65f));
            eyebrow=Text(versusScreen.transform,"MATCH FOUND",20,new Vector2(0,350),new Vector2(900,36),new Color(1,.85f,.35f));
            title=Text(versusScreen.transform,"매칭 완료",46,new Vector2(0,296),new Vector2(1000,75),Cream);title.fontStyle=FontStyle.Bold;
            sideLeft=Text(versusScreen.transform,"민트 팀",24,new Vector2(-365,221),new Vector2(570,40),Cream);
            sideRight=Text(versusScreen.transform,"코랄 팀",24,new Vector2(365,221),new Vector2(570,40),Cream);
            for(int i=0;i<4;i++){
                var card=new GameObject("Player introduction "+i,typeof(RectTransform),typeof(CanvasGroup));cards[i]=(RectTransform)card.transform;cards[i].SetParent(versusScreen.transform,false);cards[i].sizeDelta=new Vector2(240,420);cardAlpha[i]=card.GetComponent<CanvasGroup>();cardAlpha[i].blocksRaycasts=false;
                var frame=Box(cards[i],"Player color frame",new Vector2(0,-5),new Vector2(244,420),Cream);frames[i]=frame.GetComponent<Image>();var shadow=frame.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(5,-8);shadow.effectColor=new Color(0,0,0,.3f);
                Box(cards[i],"Portrait backdrop",new Vector2(0,27),new Vector2(232,340),new Color(.05f,.10f,.17f,.92f));
                var accent=Box(cards[i],"Portrait accent",new Vector2(0,10),new Vector2(215,170),new Color(1,1,1,.06f));accent.localRotation=Quaternion.Euler(0,0,-18);
                var picture=Box(cards[i],"Chosen animal",new Vector2(0,35),new Vector2(265,280),Color.white);art[i]=picture.GetComponent<Image>();art[i].preserveAspect=true;portraits[i]=picture;
                badges[i]=Text(cards[i],"PLAYER",20,new Vector2(0,178),new Vector2(225,34),Cream);badges[i].fontStyle=FontStyle.Bold;
                var plate=Box(cards[i],"Nameplate",new Vector2(0,-160),new Vector2(232,96),Cream);plates[i]=plate.GetComponent<Image>();
                names[i]=Text(plate,"선수",28,new Vector2(0,17),new Vector2(216,42),Ink);names[i].fontStyle=FontStyle.Bold;names[i].resizeTextForBestFit=true;names[i].resizeTextMinSize=20;names[i].resizeTextMaxSize=28;
                labels[i]=Text(plate,"",20,new Vector2(0,-22),new Vector2(220,32),Ink);
            }
            seal=Box(versusScreen.transform,"Versus impact seal",new Vector2(0,25),new Vector2(100,100),new Color(1,.78f,.15f));seal.localRotation=Quaternion.Euler(0,0,45);
            versus=Text(versusScreen.transform,"VS",72,new Vector2(0,25),new Vector2(160,130),Ink);versus.fontStyle=FontStyle.BoldAndItalic;
            caption=Text(versusScreen.transform,"선수 입장!",28,new Vector2(0,-283),new Vector2(1000,52),Cream);
            var track=Box(versusScreen.transform,"Ready track",new Vector2(0,-335),new Vector2(460,8),new Color(0,0,0,.3f));
            progress=Box(track,"Progress",Vector2.zero,new Vector2(460,8),new Color(1,.82f,.2f)).GetComponent<Image>();progress.rectTransform.pivot=new Vector2(0,.5f);progress.rectTransform.anchoredPosition=new Vector2(-230,0);
            mapArrival=new MapArrivalPanel(arena,versusScreen.transform);
            previewControls=new GameObject("Preview controls",typeof(RectTransform));previewControls.transform.SetParent(versusScreen.transform,false);Stretch((RectTransform)previewControls.transform,0);
            var close=Button(previewControls.transform,"닫기",new Vector2(625,320),new Vector2(120,55),ClosePreview);close.GetComponentInChildren<Text>().fontSize=23;
            var replay=Button(previewControls.transform,"다시 보기",new Vector2(-460,-335),new Vector2(210,52),()=>ShowMapPreview(previewMode,introMap));replay.GetComponentInChildren<Text>().fontSize=23;
            var change=Button(previewControls.transform,"모드 바꾸기",new Vector2(460,-335),new Vector2(210,52),()=>ShowMapPreview(previewMode=="teams"?"royale":"teams",introMap));change.GetComponentInChildren<Text>().fontSize=23;
            var nextMap=Button(previewControls.transform,"다음 맵",new Vector2(0,-335),new Vector2(190,52),()=>{var ids=new[]{"stadium","jungle","glacier","mushroom","beach"};ShowMapPreview(previewMode,ids[(Array.IndexOf(ids,introMap)+1)%ids.Length]);});nextMap.GetComponentInChildren<Text>().fontSize=23;
            previewControls.SetActive(false);
            nicknameScreen.SetActive(false);versusScreen.SetActive(false);
            arena.network.Received+=Receive;arena.network.Failed+=Fail;
        }
        public string MobileNicknameStatus => nicknameNotice!=null?nicknameNotice.text:"닉네임을 입력해주세요.";
        public bool MobileNicknameBusy => saving;
        public void SubmitMobileNickname(string value)
        {
            if(arena.network.Profile==null||arena.network.Profile.nicknameSet||saving)return;
            nickname.text=value;SaveNickname();
        }
        void SaveNickname()
        {
            if(saving)return;
            saving=true;save.interactable=signOut.interactable=false;nicknameNotice.text="닉네임을 저장하고 있어요…";
            arena.network.SetNickname(nickname.text, result => {
                saving=false;save.interactable=signOut.interactable=true;
                if(!string.IsNullOrEmpty(result.error)){nicknameNotice.text=result.error;return;}
                nicknameScreen.SetActive(false);ui.UpdateAccount();UISound.Cue("ready");arena.GetComponent<ArenaFrontEnd>().OpenLobby();
            });
        }
        void Receive(NetworkEnvelope message)
        {
            if(message.type=="start"||message.type=="closed"||message.type=="result")versusScreen.SetActive(false);
            if(message.type!="prepare"||message.roster==null||message.roster.Length<2)return;
            preview=false;previewControls.SetActive(false);eyebrow.text="MATCH FOUND · "+ArenaSimulation.MapName(message.mapId);lastBeat=-1;
            mapHint="경기장으로 입장해요";
            introMap=string.IsNullOrEmpty(message.mapId)?"stadium":message.mapId;mapArrival.Select(introMap);introStarted=false;waitingSince=Time.unscaledTime;
            participants=Mathf.Min(4,message.roster.Length);began=Time.unscaledTime;duration=Mathf.Clamp(message.introSeconds,1,5);impact=false;
            versusScreen.SetActive(true);versusScreen.transform.SetAsLastSibling();
            previewMode=message.mode;bool teams=message.mode=="teams", royale=message.mode=="royale";
            title.text=royale?"배틀로얄":teams?"2대2 팀 대결":"친구와 1대1";
            sideLeft.text=royale?"4개의 골대":teams?"민트 팀":"PLAYER 1";sideRight.text=royale?"단 한 명의 승자":teams?"코랄 팀":"PLAYER 2";
            for(int i=0;i<4;i++)backdrops[i].color=Color.Lerp(Ink,royale?SeatColors[i]:SeatColors[i<2?0:1],.65f);
            versus.text=royale?"4P":"VS";
            for(int slot=0;slot<4;slot++) {
                cards[slot].gameObject.SetActive(slot<participants);if(slot>=participants)continue;
                int side=teams?new[]{0,2,1,3}[slot]:slot;
                var player=Array.Find(message.roster,p=>p.side==side)??message.roster[slot];
                int animal=Array.IndexOf(AnimalInfo.Ids,player.animal);if(animal<0)animal=0;
                art[slot].sprite=Resources.Load<Sprite>("Cutins/"+AnimalInfo.Ids[animal]+"-character")??ui.portraits[animal];
                bool mine=player.side==arena.LocalSide;
                names[slot].text=player.name;
                labels[slot].text=AnimalInfo.Names[animal]+(royale?" · "+new[]{"서","동","북","남"}[side]+"쪽 골대":"");
                badges[slot].text=mine?"나의 선수":teams?(side%2==0?"TEAM MINT":"TEAM CORAL"):"PLAYER "+(side+1);
                frames[slot].color=mine?new Color(1,.83f,.25f):SeatColors[teams?side%2:side];
                plates[slot].color=mine?new Color(1,.94f,.70f):Cream;
                destinations[slot]=new Vector2(participants==2?(slot==0?-330:330):new[]{-505f,-240f,240f,505f}[slot],-15);

            }
            UISound.Cue("swing");AnimateIntro();
        }
        void Fail(string message){if(versusScreen!=null)versusScreen.SetActive(false);}
        void Update()
        {
            if(arena==null)return;
            var profile=arena.network.Profile;var front=arena.GetComponent<ArenaFrontEnd>();
            bool needsName=profile!=null&&!profile.nicknameSet&&!arena.InMatch&&front.Screen==FrontScreen.Account;
            nicknameScreen.SetActive(needsName);
            if(needsName){
                nicknameScreen.transform.SetAsLastSibling();
                if(editingId!=profile.id){editingId=profile.id;nickname.text="";nicknameNotice.text="한글·영문·숫자·밑줄 사용 가능\n설정한 닉네임은 계정에 저장돼요";}
            }
            if(versusScreen.activeSelf)AnimateIntro();
        }
        public void ShowPreview(string mode){ShowMapPreview(mode,"stadium");}
        public void ShowMapPreview(string mode,string mapId)
        {
            if(arena.InMatch||ui.GetComponent<MatchmakingUI>().IsSearching)return;
            previewMode=mode;var roster=new PlayerState[4];string[] sample={"나의 선수","빙판질주","번개토끼","회오리기린"};
            for(int i=0;i<4;i++)roster[i]=new PlayerState{id="preview"+i,side=i,name=sample[i],animal=AnimalInfo.Ids[i]};
            roster[arena.LocalSide].name=arena.network.Profile?.name??"나의 선수";roster[arena.LocalSide].animal=AnimalInfo.Ids[(int)arena.selectedAnimal];
            Receive(new NetworkEnvelope{type="prepare",mode=mode,mapId=mapId,introSeconds=3.6f,roster=roster});
            preview=true;eyebrow.text="연출 미리보기 · 예시 선수";previewControls.SetActive(true);RenderIntro(0,false);
        }
        public void ClosePreview(){if(!preview)return;preview=false;versusScreen.SetActive(false);}
        void AnimateIntro(){
            if(!introStarted){if(!mapArrival.ArtworkReady&&Time.unscaledTime-waitingSince<8){RenderIntro(0,false);return;}introStarted=true;began=Time.unscaledTime;}
            RenderIntro(Time.unscaledTime-began,true);
        }
        public void RenderIntro(float t,bool sound=false)
        {
            mapArrival.Render(t,sound);t=Mathf.Max(0,t-MapArrivalPanel.Seconds);
            for(int i=0;i<participants;i++){
                float arrival=Mathf.Clamp01((t-i*.07f)/.5f),ease=1-Mathf.Pow(1-arrival,3),direction=Mathf.Sign(destinations[i].x);
                cards[i].anchoredPosition=destinations[i]+new Vector2(direction*850*(1-ease),Mathf.Sin(arrival*Mathf.PI)*12);
                cards[i].localRotation=Quaternion.Euler(0,0,direction*(2+10*(1-ease)));cardAlpha[i].alpha=Mathf.Clamp01(arrival*3);
                portraits[i].localScale=Vector3.one*(1+.014f*Mathf.Sin(t*2+i)+.1f*(1-ease));portraits[i].anchoredPosition=new Vector2(0,35+Mathf.Sin(t*1.8f+i)*3);
            }
            for(int i=0;i<streaks.Length;i++)streaks[i].anchoredPosition=new Vector2(Mathf.Repeat(i*183+t*(70+i*3),2000)-1000,-360+i*65);
            float pop=Mathf.Clamp01((t-.48f)/.3f),size=pop==0?0:1+Mathf.Sin(pop*Mathf.PI)*.35f;
            seal.localScale=versus.transform.localScale=Vector3.one*size;
            int beat=0;
            versus.text=t<.85f?(participants==4&&previewMode=="royale"?"4P":"VS"):beat>0?beat.ToString():"VS";
            if(beat>0){float pulse=1+Mathf.Exp(-((duration-t)%1)*8)*.08f;versus.transform.localScale=Vector3.one*pulse;}
            if(sound&&t>.55f&&!impact){impact=true;UISound.Cue("heavy");}
            if(sound&&beat>0&&beat!=lastBeat){lastBeat=beat;UISound.Cue("ready");}
            caption.text=t<.85f?"선수 입장!":t<duration?(preview?"선수 확인 완료 · 경기장으로!":mapHint):preview?"미리보기 완료 · 실제 대전은 모두 준비되면 시작해요":"다른 선수의 준비를 기다리는 중…";
            progress.rectTransform.sizeDelta=new Vector2(460*Mathf.Clamp01(t/duration),8);
        }
        GameObject Cover(string name,Color color)
        { var r=Box(ui.transform,name,Vector2.zero,Vector2.zero,color);Stretch(r,0);r.GetComponent<Image>().raycastTarget=true;return r.gameObject; }
        RectTransform Box(Transform parent,string name,Vector2 at,Vector2 size,Color color)
        {var go=new GameObject(name,typeof(RectTransform),typeof(Image));var r=(RectTransform)go.transform;r.SetParent(parent,false);Place(r,at,size);go.GetComponent<Image>().color=color;go.GetComponent<Image>().raycastTarget=false;return r;}
        Text Text(Transform parent,string value,int font,Vector2 at,Vector2 size,Color color)
        {var go=new GameObject(value,typeof(RectTransform),typeof(Text));var r=(RectTransform)go.transform;r.SetParent(parent,false);Place(r,at,size);var text=go.GetComponent<Text>();text.font=ui.onlineStatus.font;text.fontSize=font;text.text=value;text.color=color;text.alignment=TextAnchor.MiddleCenter;text.supportRichText=false;text.raycastTarget=false;return text;}
        Button Button(Transform parent,string value,Vector2 at,Vector2 size,UnityEngine.Events.UnityAction action)
        {
            var r=Box(parent,value,at,size,new Color(1,.81f,.18f));var image=r.GetComponent<Image>();image.raycastTarget=true;
            var button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
            var text=Text(r,value,30,Vector2.zero,size-new Vector2(14,8),Ink);text.fontStyle=FontStyle.Bold;text.resizeTextForBestFit=true;text.resizeTextMinSize=18;text.resizeTextMaxSize=30;
            return button;
        }
        static void Place(RectTransform target,Vector2 at,Vector2 size){target.anchorMin=target.anchorMax=new Vector2(.5f,.5f);target.anchoredPosition=at;target.sizeDelta=size;}
        static void Stretch(RectTransform target,float padding){target.anchorMin=Vector2.zero;target.anchorMax=Vector2.one;target.offsetMin=Vector2.one*padding;target.offsetMax=Vector2.one*-padding;}
        void OnDestroy(){if(arena!=null){arena.network.Received-=Receive;arena.network.Failed-=Fail;}}
    }
}
