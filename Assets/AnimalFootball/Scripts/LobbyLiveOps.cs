using System;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 public sealed class LobbyLiveOps:MonoBehaviour {
  ArenaController arena;ArenaFrontEnd front;ArenaUI ui;Sprite round;RectTransform root,teaser,eventsLayout,mailLayout;
  GameObject events,mailWindow,badge;Text teaserTitle,teaserCaption,badgeText,eventTitle,eventCopy,eventTag,page;
  MailboxPresentation mailbox;
  Button eventCta;Image banner;FestivalBanner festival,giftFestival;readonly Image[] actors=new Image[3],tiny=new Image[3];int slide;float nextSlide;
  static readonly Color Ink=new Color(.1f,.16f,.25f),Cream=new Color(1,.97f,.88f),Gold=new Color(1,.8f,.18f),Teal=new Color(.05f,.44f,.42f),Coral=new Color(.92f,.32f,.26f);
  public void Build(ArenaController a,RectTransform parent,Sprite rounded){arena=a;front=a.GetComponent<ArenaFrontEnd>();ui=a.ui;root=parent;round=rounded;
   front.hero.rectTransform.anchoredPosition=new Vector2(-350,85);front.hero.rectTransform.sizeDelta=new Vector2(350,350);
   ((RectTransform)root.Find("Selected player name")).anchoredPosition=new Vector2(-350,-110);
   ((RectTransform)root.Find("Selected player abilities")).anchoredPosition=new Vector2(-350,-159);
   ((RectTransform)root.Find("<")).anchoredPosition=new Vector2(-580,-110);((RectTransform)root.Find(">")).anchoredPosition=new Vector2(-120,-110);
   var eventButton=Button(root,"이벤트",new Vector2(-620,150),new Vector2(105,82),OpenEvents);Text(eventButton.transform,"★",28,new Vector2(0,20),new Vector2(70,30),Teal);eventButton.GetComponentInChildren<Text>().rectTransform.anchoredPosition=new Vector2(0,-18);
   var mailButton=Button(root,"우편함",new Vector2(-620,45),new Vector2(105,82),OpenMail);Envelope(mailButton.transform,new Vector2(0,18),.55f);mailButton.GetComponentInChildren<Text>().rectTransform.anchoredPosition=new Vector2(0,-18);
   var b=Panel(mailButton.transform,"Reward notification",new Vector2(43,35),new Vector2(34,34),Coral);badge=b.gameObject;badgeText=Text(b,"1",20,Vector2.zero,new Vector2(34,34),Color.white);
   teaser=Panel(root,"Event billboard",new Vector2(-350,-230),new Vector2(550,90),Teal);teaser.GetComponent<Image>().raycastTarget=true;var tap=teaser.gameObject.AddComponent<Button>();tap.onClick.AddListener(OpenEvents);teaser.gameObject.AddComponent<UIJuice>();
   teaserTitle=Text(teaser,"",25,new Vector2(-100,14),new Vector2(320,36),Cream);teaserCaption=Text(teaser,"",17,new Vector2(-100,-20),new Vector2(320,28),Gold);
   for(int i=0;i<3;i++)tiny[i]=Picture(teaser,new Vector2(95+i*62,0),new Vector2(70,78));
   events=Modal("Event window",out eventsLayout);Text(eventsLayout,"이벤트",37,new Vector2(-410,267),new Vector2(180,60),Ink);Button(eventsLayout,"닫기",new Vector2(435,267),new Vector2(110,54),()=>events.SetActive(false));
   var panel=Panel(eventsLayout,"Featured update",new Vector2(0,25),new Vector2(930,390),Teal);banner=panel.GetComponent<Image>();
   eventTag=Text(panel,"",21,new Vector2(-260,145),new Vector2(340,44),Gold);eventTitle=Text(panel,"",40,new Vector2(-260,55),new Vector2(370,145),Cream);eventCopy=Text(panel,"",23,new Vector2(-260,-104),new Vector2(370,110),Cream);
   for(int i=0;i<3;i++){var stage=Panel(panel,"Player stage",new Vector2(30+i*135,-90),new Vector2(125,25),new Color(0,0,0,.2f));actors[i]=Picture(panel,new Vector2(30+i*135,5),new Vector2(165,220));}
   var festivalRoot=FlowUI.Box(panel,"Festival banner",Vector2.zero,new Vector2(960,480),Color.clear);festival=festivalRoot.gameObject.AddComponent<FestivalBanner>();festival.Build(a,round,()=>{events.SetActive(false);front.OpenShop();front.SelectStore(10);});
   var giftRoot=FlowUI.Box(panel,"Gift festival banner",Vector2.zero,new Vector2(960,480),Color.clear);giftFestival=giftRoot.gameObject.AddComponent<FestivalBanner>();giftFestival.Build(a,round,()=>{events.SetActive(false);OpenMail();},true);
   Button(eventsLayout,"<",new Vector2(-430,-283),new Vector2(70,48),()=>ShowSlide(1-slide));Button(eventsLayout,">",new Vector2(430,-283),new Vector2(70,48),()=>ShowSlide(1-slide));
   eventCta=Button(eventsLayout,"",new Vector2(0,-223),new Vector2(520,76),()=>{events.SetActive(false);if(slide==0)OpenMail();else{front.OpenShop();front.SelectStore(12);}});
   page=Text(eventsLayout,"",20,new Vector2(0,-283),new Vector2(300,35),Ink);
   mailWindow=Modal("Mailbox",out mailLayout);mailbox=mailLayout.gameObject.AddComponent<MailboxPresentation>();mailbox.Build(a,mailLayout,round);
   ShowSlide(0);Canvas.willRenderCanvases+=Fit;RefreshBadge();
  }
  RectTransform Panel(Transform p,string name,Vector2 at,Vector2 size,Color color){var r=FlowUI.Box(p,name,at,size,color);var im=r.GetComponent<Image>();im.sprite=round;im.type=Image.Type.Sliced;return r;}
  Text Text(Transform p,string s,int font,Vector2 at,Vector2 size,Color c){var t=FlowUI.Label(p,ui,s,font,at,size);t.color=c;t.fontStyle=FontStyle.Bold;return t;}
  Button Button(Transform p,string s,Vector2 at,Vector2 size,UnityEngine.Events.UnityAction click){var r=Panel(p,s,at,size,Gold);r.GetComponent<Image>().raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();b.onClick.AddListener(click);Text(r,s,24,Vector2.zero,size-new Vector2(14,10),Ink);r.gameObject.AddComponent<UIJuice>();return b;}
  Image Picture(Transform p,Vector2 at,Vector2 size){var r=FlowUI.Box(p,"Featured animal",at,size,Color.white);var im=r.GetComponent<Image>();im.preserveAspect=true;return im;}
  void Envelope(Transform p,Vector2 at,float scale){var r=Panel(p,"Envelope",at,new Vector2(90,60)*scale,Cream);for(int i=0;i<2;i++){var line=FlowUI.Box(r,"Envelope fold",new Vector2((i==0?-18:18)*scale,9*scale),new Vector2(45,4)*scale,Teal);line.localRotation=Quaternion.Euler(0,0,i==0?-28:28);}}
  GameObject Modal(string name,out RectTransform layout){var shade=FlowUI.Box(ui.transform,name,Vector2.zero,Vector2.zero,new Color(.02f,.06f,.12f,.82f));FlowUI.Stretch(shade,0);shade.GetComponent<Image>().raycastTarget=true;layout=Panel(shade,"Safe panel",Vector2.zero,new Vector2(1040,650),Cream);shade.gameObject.SetActive(false);return shade.gameObject;}
  void Fit(){foreach(var r in new[]{eventsLayout,mailLayout})if(r!=null){var p=(RectTransform)r.parent;r.localScale=Vector3.one*Mathf.Min(1,p.rect.width/1100,p.rect.height/710);}}
  void OnDestroy(){Canvas.willRenderCanvases-=Fit;}
  public void OpenEvents(){events.SetActive(true);events.transform.SetAsLastSibling();ShowSlide(slide);}
  public void OpenMail(){if(arena.network.Profile==null){ui.Notify("로그인 후 우편을 확인해주세요.");return;}mailWindow.SetActive(true);mailWindow.transform.SetAsLastSibling();mailbox.Open();}
  void ShowSlide(int n){slide=n;nextSlide=Time.unscaledTime+6;int[] ids=n==0?new[]{0,1,10}:new[]{10,11,12};for(int i=0;i<3;i++)actors[i].sprite=tiny[i].sprite=ui.portraits[ids[i]];
   foreach(Transform child in banner.transform)if(child!=festival.transform&&child!=giftFestival.transform)child.gameObject.SetActive(false);
   banner.rectTransform.sizeDelta=new Vector2(960,480);banner.rectTransform.anchoredPosition=new Vector2(0,-10);
   eventCta.gameObject.SetActive(false);festival.Show(n==1&&events.activeInHierarchy);giftFestival.Show(n==0&&events.activeInHierarchy);
   banner.color=teaser.GetComponent<Image>().color=n==0?Teal:new Color(.32f,.20f,.54f);teaserTitle.text=n==0?"동물 뽑기 OPEN!":"새로운 선수들이 왔어요!";teaserCaption.text=n==0?"우편함에 뽑기권 1장이 도착했어요":"고양이 · 유니콘 · 루돌프";
   eventTag.text=n==0?"WELCOME GIFT  ·  모두에게 선물":"NEW PLAYERS  ·  신규 라인업";eventTitle.text=n==0?"나의 다음 선수는\n누구일까요?":"새로운 친구와\n함께 킥오프!";eventCopy.text=n==0?"중복도 꽝도 없는 동물 뽑기\n미보유 동물 모두 같은 확률\n신규·기존 유저 모두 뽑기권 1장":"냥냥펀치! 무지개길! 산타!\n다양한 스킬의 동물 13종\n상점에서 선수들을 만나보세요";eventCta.GetComponentInChildren<Text>().text=n==0?"우편함에서 뽑기권 받기":"신규 선수 살펴보기";page.text=n==0?"●  ○   1 / 2":"○  ●   2 / 2";
  }
  public void Claim(){mailbox.Claim();}
  void RefreshBadge(){var p=arena.network.Profile;badge.SetActive(p!=null&&p.unreadMail>0);badgeText.text=(p?.unreadMail??0).ToString();}
  void Update(){if(arena==null)return;if(arena.InMatch||front.Screen!=FrontScreen.Lobby){events.SetActive(false);mailWindow.SetActive(false);return;}RefreshBadge();if(Time.unscaledTime>=nextSlide&&!events.activeSelf)ShowSlide(1-slide);for(int i=0;i<3;i++)actors[i].rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.unscaledTime*1.6f+i)*3);if(arena.network.Profile==null)mailWindow.SetActive(false);}
 }
}



