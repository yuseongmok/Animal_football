using System;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalFootball
{
    [DefaultExecutionOrder(120)]
    public sealed class StadiumLobby : MonoBehaviour
    {
        ArenaController arena; ArenaFrontEnd front; ArenaUI ui;
        RectTransform root; GameObject picker, extras; Sprite rounded, pill; Image avatar;
        Text record; readonly Text[] ownership=new Text[AnimalInfo.Ids.Length];
        bool built; RectTransform ball, pennantA, pennantB;
        static readonly Color Ink=new Color(.23f,.13f,.07f), Cream=new Color(1,.96f,.83f), Gold=new Color(1,.79f,.12f);
        void Start(){Build(GetComponent<ArenaController>());}
        public void Build(ArenaController controller)
        {
            if(built)return;built=true;arena=controller;ui=arena.ui;front=arena.GetComponent<ArenaFrontEnd>();rounded=Round(24);pill=Round(60);
            foreach(Transform child in front.home.transform)if(child.gameObject!=front.settings)child.gameObject.SetActive(false);
            root=FlowUI.Box(front.home.transform,"Stadium lobby",Vector2.zero,Vector2.zero,Color.clear);FlowUI.Stretch(root,0);
            var background=Picture(root,"Stadium background",Resources.Load<Sprite>("Lobby/stadium"),Vector2.zero,Vector2.zero);
            background.preserveAspect=false;FlowUI.Stretch(background.rectTransform,0);
            Picture(root,"Game wordmark",Resources.Load<Sprite>("Lobby/logo"),new Vector2(0,290),new Vector2(350,126));

            var profile=Panel(root,"Player profile",new Vector2(-465,310),new Vector2(390,88),Cream);
            avatar=Picture(profile,"Avatar",ui.portraits[0],new Vector2(-145,5),new Vector2(88,88));
            Move(front.identity,profile,new Vector2(45,15),new Vector2(270,42));front.identity.fontSize=27;front.identity.color=Ink;
            record=Text(profile,"",18,new Vector2(45,-21),new Vector2(270,30));
            var wallet=Panel(root,"Coin balance",new Vector2(460,310),new Vector2(280,76),Cream);
            var coin=Panel(wallet,"Coin",new Vector2(-105,0),new Vector2(64,64),Gold);coin.GetComponent<Image>().sprite=pill;Text(coin,"C",36,Vector2.zero,new Vector2(60,60));
            Move(front.balance,wallet,new Vector2(30,0),new Vector2(195,62));front.balance.fontSize=32;front.balance.color=Ink;
            Button(root,"설정",new Vector2(650,310),new Vector2(85,76),front.OpenSettings,23);

            front.hero.transform.SetParent(root,false);front.hero.gameObject.SetActive(true);
            FlowUI.Place(front.hero.rectTransform,new Vector2(-350,105),new Vector2(440,440));
            var ballSprite=front.openingBall.GetComponent<Image>().sprite;
            ball=Picture(root,"Lobby football",ballSprite,new Vector2(-160,-80),new Vector2(105,105)).rectTransform;
            var name=Panel(root,"Selected player name",new Vector2(-350,-177),new Vector2(340,61),Cream);
            Move(front.heroName,name,Vector2.zero,new Vector2(320,57));front.heroName.fontSize=36;front.heroName.color=Ink;
            var ability=Panel(root,"Selected player abilities",new Vector2(-350,-229),new Vector2(420,40),Cream);
            Move(front.heroSkill,ability,Vector2.zero,new Vector2(402,36));front.heroSkill.fontSize=20;front.heroSkill.color=Ink;
            Button(root,"<",new Vector2(-580,-177),new Vector2(74,66),()=>Cycle(-1),32);
            Button(root,">",new Vector2(-120,-177),new Vector2(74,66),()=>Cycle(1),32);

            var invitation=Panel(root,"Match invitation",new Vector2(390,105),new Vector2(480,270),Cream);
            invitation.localRotation=Quaternion.Euler(0,0,-2);
            Picture(invitation,"Match emblem",ballSprite,new Vector2(0,128),new Vector2(90,90));
            Text(invitation,"빠른 매칭",47,new Vector2(0,45),new Vector2(440,75));
            Text(invitation,"2대2 · 배틀로얄",27,new Vector2(0,-22),new Vector2(430,48));
            pennantA=Flag(invitation,new Vector2(-64,-90),new Color(.23f,.77f,.56f));
            pennantB=Flag(invitation,new Vector2(64,-90),new Color(1,.43f,.3f));
            var play=Button(root,"플레이",new Vector2(390,-126),new Vector2(500,122),()=>ui.GetComponent<MatchmakingUI>().QuickMatch(),52);play.GetComponent<Image>().color=Gold;
            Button(root,"친구와 1대1",new Vector2(390,-239),new Vector2(400,70),()=>ui.GetComponent<MatchmakingUI>().OpenFriends(),29);

            BuildPicker();BuildExtras();
            var characters=Button(root,"캐릭터",new Vector2(-530,-322),new Vector2(285,86),()=>{Refresh();picker.SetActive(true);picker.transform.SetAsLastSibling();},29);
            NavPortrait(characters,ui.portraits[0]);
            var shop=Button(root,"상점",new Vector2(-220,-322),new Vector2(285,86),front.OpenShop,29);ShopIcon(shop.transform);
            var practice=Button(root,"연습하기",new Vector2(90,-322),new Vector2(285,86),()=>ui.GetComponent<OptionalTutorial>().OpenPractice(),29);NavPortrait(practice,ballSprite);
            Button(root,"더 보기",new Vector2(490,-334),new Vector2(230,53),()=>{extras.SetActive(true);extras.transform.SetAsLastSibling();},23);
            front.settings.transform.SetAsLastSibling();Refresh();
            gameObject.AddComponent<LobbyLiveOps>().Build(arena,root,rounded);
            gameObject.AddComponent<LobbyPresentation>().Build(arena,root);
            gameObject.AddComponent<LobbyAmbience>().Build(front,root,ball);
        }
        void Move(Text text,Transform parent,Vector2 at,Vector2 size){text.transform.SetParent(parent,false);text.gameObject.SetActive(true);FlowUI.Place(text.rectTransform,at,size);}
        RectTransform Panel(Transform parent,string name,Vector2 at,Vector2 size,Color color)
        {
            var r=FlowUI.Box(parent,name,at,size,color);var image=r.GetComponent<Image>();image.sprite=rounded;image.type=Image.Type.Sliced;
            var shadow=r.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(.24f,.13f,.05f,.7f);shadow.effectDistance=new Vector2(0,-6);return r;
        }
        Text Text(Transform parent,string value,int size,Vector2 at,Vector2 bounds)
        {var t=FlowUI.Label(parent,ui,value,size,at,bounds);t.fontStyle=FontStyle.Bold;t.color=Ink;return t;}
        Image Picture(Transform parent,string name,Sprite sprite,Vector2 at,Vector2 size)
        {var r=FlowUI.Box(parent,name,at,size,Color.white);var image=r.GetComponent<Image>();image.sprite=sprite;image.preserveAspect=true;return image;}
        Button Button(Transform parent,string value,Vector2 at,Vector2 size,UnityEngine.Events.UnityAction action,int font=28)
        {
            var r=Panel(parent,value,at,size,Cream);r.GetComponent<Image>().raycastTarget=true;r.GetComponent<Image>().sprite=pill;
            var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();b.onClick.AddListener(action);r.gameObject.AddComponent<UIJuice>();
            Text(r,value,font,Vector2.zero,size-new Vector2(28,12));return b;
        }
        void NavPortrait(Button button,Sprite sprite)
        {
            Picture(button.transform,"Navigation icon",sprite,new Vector2(-90,4),new Vector2(74,74));
            var t=button.GetComponentInChildren<Text>();t.rectTransform.anchoredPosition=new Vector2(43,0);t.rectTransform.sizeDelta=new Vector2(180,65);
        }
        void ShopIcon(Transform parent)
        {
            var baseRect=Panel(parent,"Shop icon",new Vector2(-90,-5),new Vector2(64,52),new Color(.9f,.69f,.4f));
            for(int i=0;i<4;i++)FlowUI.Box(baseRect,"Awning",new Vector2(-24+i*16,28),new Vector2(16,20),i%2==0?new Color(1,.4f,.28f):Cream);
            FlowUI.Box(baseRect,"Door",new Vector2(14,-8),new Vector2(16,28),Ink);
            FlowUI.Box(baseRect,"Window",new Vector2(-14,-5),new Vector2(22,20),new Color(.4f,.78f,.9f));
            var t=parent.GetComponentInChildren<Text>();t.rectTransform.anchoredPosition=new Vector2(43,0);t.rectTransform.sizeDelta=new Vector2(180,65);
        }
        RectTransform Flag(Transform parent,Vector2 at,Color color)
        {
            var flag=FlowUI.Box(parent,"Team pennant",at,new Vector2(65,40),color);
            flag.localRotation=Quaternion.Euler(0,0,at.x<0?12:-12);
            FlowUI.Box(flag,"Flag pole",new Vector2(-34,-8),new Vector2(5,64),Ink);
            Picture(flag,"Football",front.openingBall.GetComponent<Image>().sprite,Vector2.zero,new Vector2(28,28));return flag;
        }
        GameObject Modal(string title,Vector2 size,out RectTransform card)
        {
            var shade=FlowUI.Box(front.home.transform,title,Vector2.zero,Vector2.zero,new Color(.12f,.16f,.1f,.75f));FlowUI.Stretch(shade,0);shade.GetComponent<Image>().raycastTarget=true;
            card=Panel(shade,"Panel",Vector2.zero,size,Cream);Text(card,title,35,new Vector2(0,size.y*.5f-52),new Vector2(size.x-150,65));
            Button(card,"닫기",new Vector2(size.x*.5f-78,size.y*.5f-50),new Vector2(110,50),()=>shade.gameObject.SetActive(false),22);
            shade.gameObject.SetActive(false);return shade.gameObject;
        }
        void BuildPicker()
        {
            picker=Modal("선수 선택",new Vector2(1100,430),out var card);front.selection=new Image[AnimalInfo.Ids.Length];
            for(int i=0;i<AnimalInfo.Ids.Length;i++){
                int index=i;var b=Button(card,"",new Vector2((i-(AnimalInfo.Ids.Length-1)*.5f)*80,-15),new Vector2(74,260),()=>{front.Select(index);Refresh();},24);front.selection[i]=b.GetComponent<Image>();
                Picture(b.transform,"Portrait",ui.portraits[i],new Vector2(0,35),new Vector2(78,135));
                Text(b.transform,AnimalInfo.Names[i],24,new Vector2(0,-61),new Vector2(130,40));ownership[i]=Text(b.transform,"",14,new Vector2(0,-100),new Vector2(80,35));
            }
            Text(card,"미보유 선수는 상점에서 해금할 수 있어요",20,new Vector2(0,-177),new Vector2(800,38));
        }
        void BuildExtras()
        {
            extras=Modal("더 즐기기",new Vector2(700,480),out var card);
            Button(card,"한 PC에서 2인 플레이",new Vector2(0,65),new Vector2(560,85),()=>{extras.SetActive(false);arena.StartMatch(ArenaMode.LocalVersus);},29);
            Button(card,"스킬 · 모션 자유 연습",new Vector2(0,-35),new Vector2(560,85),()=>{extras.SetActive(false);arena.StartMatch(ArenaMode.MotionLab);},29);
            Button(card,"매칭 연출 미리보기",new Vector2(0,-135),new Vector2(560,85),()=>{extras.SetActive(false);ui.GetComponent<IdentityAndMatchIntro>().ShowPreview("teams");},29);
        }
        void Cycle(int direction){front.Select(((int)arena.selectedAnimal+direction+AnimalInfo.Ids.Length)%AnimalInfo.Ids.Length);Refresh();}
        void Refresh()
        {
            front.Refresh();var p=arena.network.Profile;
            front.identity.text=p?.name??"나의 라커룸";record.text=p==null?"선수 프로필":p.played+"전 · "+p.wins+"승";
            front.balance.text=(p?.coins??0).ToString("N0");avatar.sprite=ui.portraits[(int)arena.selectedAnimal];
            for(int i=0;i<AnimalInfo.Ids.Length;i++)ownership[i].text=p?.unlocked!=null&&Array.IndexOf(p.unlocked,AnimalInfo.Ids[i])>=0?((int)arena.selectedAnimal==i?"선택 중":"보유"):"뽑기로 영입";
        }
        float refreshAt;
        static Sprite Round(int radius)
        {
            var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);texture.filterMode=FilterMode.Bilinear;texture.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color[128*128];
            for(int y=0;y<128;y++)for(int x=0;x<128;x++){
                float dx=Mathf.Max(Mathf.Abs(x-63.5f)-(64-radius),0),dy=Mathf.Max(Mathf.Abs(y-63.5f)-(64-radius),0);
                float d=Mathf.Sqrt(dx*dx+dy*dy);var c=d>radius-4?Ink:Color.white;c.a=Mathf.Clamp01(radius+.5f-d);pixels[y*128+x]=c;
            }
            texture.SetPixels(pixels);texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,128,128),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(radius+1,radius+1,radius+1,radius+1));
        }
        void OnDestroy(){foreach(var sprite in new[]{rounded,pill})if(sprite!=null){Destroy(sprite.texture);Destroy(sprite);}}
        void LateUpdate()
        {
            if(!built)return;
            if(!front.home.activeInHierarchy){picker.SetActive(false);extras.SetActive(false);return;}
            if(Time.unscaledTime>=refreshAt){refreshAt=Time.unscaledTime+.25f;Refresh();}
            float t=Time.unscaledTime;
            ball.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*.8f)*3);
            pennantA.localRotation=Quaternion.Euler(0,0,12+Mathf.Sin(t*1.8f)*3);
            pennantB.localRotation=Quaternion.Euler(0,0,-12+Mathf.Sin(t*1.8f+.5f)*3);
        }
    }
}




