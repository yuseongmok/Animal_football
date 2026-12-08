using System;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 // All results originate on the server; this overlay only presents the saved receipt.
 public sealed class CharacterDrawUI:MonoBehaviour {
  ArenaController arena;ArenaUI ui;ArenaFrontEnd front;GameObject screen;RectTransform ball,portrait,halo,seal;
  Image art,flash;Text heading,caption,detail,balance;Button action,close,skip,shopEntry;
  readonly RectTransform[] rays=new RectTransform[16],confetti=new RectTransform[32];
  CharacterDraw result;string requestId,accountId,drawPayment;bool busy,animating,revealed,sounded;float began;RectTransform coverRect,layoutRoot;
  bool illustratedCapsule;RectTransform lid,bowl,lockBadge,shadow,shockwave;CanvasGroup shellAlpha;bool landed;Sprite idlePose,heroPose,upperShell,lowerShell;
  readonly RectTransform[] dust=new RectTransform[12];
  DrawCeremony ceremony;
  public bool IsShowing=>screen!=null&&screen.activeSelf;
  static readonly Color Navy=new Color(.055f,.10f,.23f),Gold=new Color(1,.79f,.18f),Cream=new Color(1,.98f,.88f);
  public void Build(ArenaController a){arena=a;ui=a.ui;front=a.GetComponent<ArenaFrontEnd>();
   var cover=FlowUI.Box(ui.transform,"Character recruitment",Vector2.zero,Vector2.zero,Navy);FlowUI.Stretch(cover,0);cover.GetComponent<Image>().raycastTarget=true;screen=cover.gameObject;
   coverRect=cover;cover=FlowUI.Box(cover,"Recruitment safe layout",Vector2.zero,new Vector2(1400,760),Color.clear);layoutRoot=cover;Canvas.willRenderCanvases+=Fit;
   halo=FlowUI.Box(cover,"Spotlight",new Vector2(0,10),new Vector2(530,530),new Color(.1f,.52f,.42f,.16f));halo.GetComponent<Image>().sprite=a.circleSprite;
   for(int i=0;i<rays.Length;i++){rays[i]=FlowUI.Box(halo,"Light ray",Vector2.zero,new Vector2(8,550),new Color(1,.85f,.36f,.13f));rays[i].localRotation=Quaternion.Euler(0,0,i*22.5f);}
   seal=FlowUI.Box(cover,"Recruit badge",new Vector2(0,282),new Vector2(320,42),Gold);FlowUI.Label(seal,ui,"ANIMAL FOOTBALL  ·  SCOUT",21,Vector2.zero,new Vector2(320,40));
   heading=Label(cover,"새로운 선수를 만나세요",44,new Vector2(0,220),new Vector2(1080,70),Cream);
   shadow=FlowUI.Box(cover,"Landing shadow",new Vector2(0,-125),new Vector2(245,40),new Color(0,0,0,.3f));shadow.GetComponent<Image>().sprite=a.circleSprite;
   shockwave=FlowUI.Box(cover,"Landing ring",new Vector2(0,-125),new Vector2(230,65),Gold);shockwave.GetComponent<Image>().sprite=a.ringSprite;
   ball=FlowUI.Box(cover,"Scout capsule",new Vector2(0,10),new Vector2(270,270),Color.clear);shellAlpha=ball.gameObject.AddComponent<CanvasGroup>();
   illustratedCapsule=Resources.Load<Texture2D>("Lobby/scout-capsule-v2")!=null;lid=Shell(ball,true);bowl=Shell(ball,false);
   var shine=FlowUI.Box(lid,"Shell highlight",new Vector2(-43,78),new Vector2(65,18),Color.white);shine.localRotation=Quaternion.Euler(0,0,32);shine.GetComponent<Image>().sprite=a.circleSprite;
   var gloss=FlowUI.Box(bowl,"Lower shell sheen",new Vector2(43,-38),new Vector2(22,64),new Color(.5f,1,.86f,.5f));gloss.GetComponent<Image>().sprite=a.circleSprite;gloss.localRotation=Quaternion.Euler(0,0,-28);
   lockBadge=FlowUI.Box(ball,"Capsule lock",Vector2.zero,new Vector2(78,78),Gold);lockBadge.GetComponent<Image>().sprite=a.circleSprite;Label(lockBadge,"★",43,Vector2.zero,new Vector2(75,75),Navy);
   shine.gameObject.SetActive(!illustratedCapsule);gloss.gameObject.SetActive(!illustratedCapsule);
   for(int i=0;i<dust.Length;i++){dust[i]=FlowUI.Box(cover,"Landing puff",Vector2.zero,new Vector2(32,24),Cream);dust[i].GetComponent<Image>().sprite=a.circleSprite;dust[i].gameObject.SetActive(false);}
   portrait=FlowUI.Box(cover,"New animal",new Vector2(0,15),new Vector2(330,300),Color.white);art=portrait.GetComponent<Image>();art.preserveAspect=true;
   for(int i=0;i<confetti.Length;i++){confetti[i]=FlowUI.Box(cover,"Confetti",Vector2.zero,new Vector2(9+i%3*3,18),i%3==0?Gold:i%3==1?new Color(.1f,.85f,.7f):new Color(1,.4f,.39f));}
   caption=Label(cover,"",30,new Vector2(0,-170),new Vector2(1120,55),Cream);
   detail=Label(cover,"",23,new Vector2(0,-223),new Vector2(1140,65),new Color(.64f,.83f,.9f));
   action=FlowUI.Button(cover,ui,"",new Vector2(0,-310),new Vector2(500,86),Act);
   close=FlowUI.Button(cover,ui,"닫기",new Vector2(-575,305),new Vector2(150,62),()=>screen.SetActive(false));
   skip=FlowUI.Button(cover,ui,"연출 건너뛰기",new Vector2(520,-310),new Vector2(250,65),()=>{began=Time.unscaledTime-4.5f;Render(4.5f);});
   balance=Label(cover,"",26,new Vector2(490,305),new Vector2(300,55),Gold);
   var f=FlowUI.Box(cover,"Reveal flash",Vector2.zero,Vector2.zero,Color.clear);FlowUI.Stretch(f,0);flash=f.GetComponent<Image>();
   shopEntry=front.store.GetComponent<ShopPresentation>().draw;shopEntry.onClick.AddListener(Open);
   ceremony=screen.AddComponent<DrawCeremony>();ceremony.Build(a,coverRect,layoutRoot);ceremony.Style(heading,caption,detail,balance,action,close,skip,seal);
   screen.SetActive(false);
  }
  RectTransform Shell(Transform parent,bool top){var r=FlowUI.Box(parent,top?"Opening lid":"Opening bowl",Vector2.zero,new Vector2(270,270),Color.clear);float sign=top?1:-1;
   if(illustratedCapsule){var texture=Resources.Load<Texture2D>("Lobby/scout-capsule-v2");var cut=Sprite.Create(texture,new Rect(0,top?texture.height/2:0,texture.width,texture.height/2),new Vector2(.5f,.5f));if(top)upperShell=cut;else lowerShell=cut;var half=FlowUI.Box(r,"Painted capsule shell",new Vector2(0,sign*67.5f),new Vector2(270,135),Color.white);half.GetComponent<Image>().sprite=cut;return r;}
   var rect=arena.circleSprite.textureRect;rect.height*=.5f;if(top)rect.y+=rect.height;var sprite=Sprite.Create(arena.circleSprite.texture,rect,new Vector2(.5f,.5f),arena.circleSprite.pixelsPerUnit);if(top)upperShell=sprite;else lowerShell=sprite;
   var rim=FlowUI.Box(r,"Gold half shell",new Vector2(0,sign*67.5f),new Vector2(270,135),Gold);rim.GetComponent<Image>().sprite=sprite;
   var face=FlowUI.Box(rim,"Shell surface",new Vector2(0,-sign*5.5f),new Vector2(248,124),top?Cream:new Color(.06f,.66f,.57f));face.GetComponent<Image>().sprite=sprite;return r;}
  void ResetShell(){lid.anchoredPosition=bowl.anchoredPosition=Vector2.zero;lid.localRotation=bowl.localRotation=Quaternion.identity;shellAlpha.alpha=1;lockBadge.gameObject.SetActive(!illustratedCapsule);ball.localRotation=Quaternion.identity;ball.anchoredPosition=new Vector2(0,10);shockwave.gameObject.SetActive(false);shadow.gameObject.SetActive(false);foreach(var p in dust)p.gameObject.SetActive(false);}
  void LoadPose(string animal){idlePose=ui.portraits[AnimalInfo.Index(animal)];heroPose=idlePose;string suffix=animal switch{"octopus"=>"grab","elephant"=>"grab","turtle"=>"throw","trex"=>"roar","monkey"=>"throw","fox"=>"magic","cat"=>"finish","unicorn"=>"rear","rudolph"=>"cast",_=>null};if(suffix==null)return;string folder=char.ToUpperInvariant(animal[0])+animal.Substring(1);foreach(var s in Resources.LoadAll<Sprite>(folder+"/poses"))if(s.name==animal+"-"+suffix)heroPose=s;}
  void Fit(){if(coverRect==null||layoutRoot==null)return;layoutRoot.localScale=Vector3.one*Mathf.Min(coverRect.rect.width/1400f,coverRect.rect.height/760f);}
  void OnDestroy(){Canvas.willRenderCanvases-=Fit;if(upperShell!=null)Destroy(upperShell);if(lowerShell!=null)Destroy(lowerShell);}
  Text Label(Transform p,string s,int size,Vector2 at,Vector2 bounds,Color c){var t=FlowUI.Label(p,ui,s,size,at,bounds);t.color=c;return t;}
  int Remaining=>AnimalInfo.Ids.Length-(arena.network.Profile?.unlocked?.Length??0);
  bool First=>arena.network.Profile?.unlocked?.Length==0;
  int Cost=>arena.network.Profile?.drawCost>0?arena.network.Profile.drawCost:300;
  void Update(){if(arena==null)return;var p=arena.network.Profile;
   if(p?.id!=accountId){accountId=p?.id;requestId=null;result=null;busy=animating=revealed=false;screen.SetActive(false);}
   if(arena.InMatch)return;
   if(p!=null&&p.nicknameSet&&front.Screen!=FrontScreen.Opening){
    if(!IsShowing&&(First||!string.IsNullOrEmpty(p.pendingDraw?.id)))Open();
    if(p.unlocked.Length>0&&Array.IndexOf(p.unlocked,AnimalInfo.Ids[(int)arena.selectedAnimal])<0)arena.SelectAnimal(AnimalInfo.Index(p.unlocked[0]));
   }
   if(IsShowing){if(!animating)ceremony.Render(Time.unscaledTime,revealed,!revealed);screen.transform.SetAsLastSibling();if(animating)Render(Time.unscaledTime-began);else if(!revealed){ball.localScale=Vector3.one*(1+.025f*Mathf.Sin(Time.unscaledTime*2));halo.localRotation=Quaternion.Euler(0,0,Time.unscaledTime*5);}else{portrait.localScale=new Vector3(1,1+.012f*Mathf.Sin(Time.unscaledTime*2.5f),1);halo.localRotation=Quaternion.Euler(0,0,Time.unscaledTime*6);}}
  }
  public void Open(){var p=arena.network.Profile;if(p==null){ui.Notify("로그인 후 동물을 뽑을 수 있어요.");return;}if(IsShowing)return;
   screen.SetActive(true);screen.transform.SetAsLastSibling();result=null;revealed=animating=false;ResetShell();flash.color=Color.clear;portrait.gameObject.SetActive(false);ball.gameObject.SetActive(true);foreach(var c in confetti)c.gameObject.SetActive(false);skip.gameObject.SetActive(false);
   ceremony.Render(0,false,true);caption.fontSize=30;
   heading.text=First?"첫 번째 동물 친구를 만나세요!":"새로운 선수를 만나세요";
   caption.text=Remaining==0?"모든 동물을 모았어요!":First?"첫 뽑기는 무료 · 동물 한 마리 확정":"중복 없음 · 꽝 없음 · 새 동물 확정";
   detail.text=Remaining==0?"보유한 선수들과 경기장에서 만나요":$"미보유 {Remaining}종 · 각 동물 1/{Remaining} 확률\n모든 동물의 기본 스탯은 같아요";
   drawPayment=First?"free":p.tickets>0?"ticket":"coins";balance.text=p.coins.ToString("N0")+" C  ·  뽑기권 "+p.tickets;close.gameObject.SetActive(!First);action.gameObject.SetActive(true);action.interactable=Remaining>0&&(First||p.tickets>0||p.coins>=Cost);action.GetComponentInChildren<Text>().text=Remaining==0?"모든 동물 수집 완료":First?"무료 첫 뽑기":p.tickets>0?"뽑기권 1장 사용":p.coins<Cost?$"{Cost-p.coins} C 더 모으면 뽑기":$"동물 뽑기 · {Cost} C";
   if(!string.IsNullOrEmpty(p.pendingDraw?.id))Present(p.pendingDraw);
  }
  void Act(){if(busy)return;if(revealed){busy=true;action.interactable=false;var id=accountId;arena.network.AcknowledgeDraw(result.id,r=>{if(id!=arena.network.Profile?.id)return;busy=false;if(!string.IsNullOrEmpty(r.error)){detail.text=r.error;action.interactable=true;return;}arena.SelectAnimal(AnimalInfo.Index(result.animal));screen.SetActive(false);front.OpenLobby();ui.UpdateAccount();});return;}
   busy=true;action.interactable=false;close.gameObject.SetActive(false);detail.text="새 선수를 초대하고 있어요…";requestId??=Guid.NewGuid().ToString("N");var user=accountId;
   arena.network.Draw(requestId,r=>{if(user!=arena.network.Profile?.id)return;busy=false;if(!string.IsNullOrEmpty(r.error)||r.draw==null){detail.text=r.error??"연결을 확인하고 다시 눌러주세요.";action.interactable=true;action.GetComponentInChildren<Text>().text="다시 확인하기";close.gameObject.SetActive(!First);return;}requestId=null;ui.UpdateAccount();Present(r.draw);},drawPayment);
  }
  public void Present(CharacterDraw draw){result=draw;began=Time.unscaledTime;animating=true;revealed=sounded=landed=false;ResetShell();LoadPose(draw.animal);art.sprite=idlePose;action.gameObject.SetActive(false);close.gameObject.SetActive(false);skip.gameObject.SetActive(true);heading.text="누가 합류할까요?";caption.text="캡슐 속 친구가 깨어나고 있어요!";detail.text="";balance.text=(arena.network.Profile?.coins??0).ToString("N0")+" C";Render(0);UISound.Cue("ready");}
  public void Render(float t){
   ceremony.Render(t,t>=2.35f,false);
   float opening=Mathf.Clamp01((t-1.15f)/.6f),fly=1-Mathf.Pow(1-opening,3),jump=Mathf.Clamp01((t-1.35f)/1f),landing=Mathf.Clamp01((t-2.35f)/.28f),pose=Mathf.Clamp01((t-2.65f)/.5f);
   bool visible=t>=1.35f;ball.gameObject.SetActive(t<2.3f);portrait.gameObject.SetActive(visible);lockBadge.gameObject.SetActive(!illustratedCapsule&&t<1.15f);
   halo.localRotation=Quaternion.Euler(0,0,t*16);halo.localScale=Vector3.one*(1+opening*.12f);
   ball.localRotation=Quaternion.Euler(0,0,opening>0?0:Mathf.Sin(t*36)*t*9);ball.anchoredPosition=new Vector2(opening>0?0:Mathf.Sin(t*42)*t*3,10+Mathf.Sin(Mathf.Min(t,1.15f)*9)*8);
   ball.localScale=new Vector3(1+.06f*Mathf.Sin(t*22)*(1-opening),1-.06f*Mathf.Sin(t*22)*(1-opening),1);
   lid.anchoredPosition=new Vector2(-230*fly,55*fly);lid.localRotation=Quaternion.Euler(0,0,fly*55);
   bowl.anchoredPosition=new Vector2(170*fly,-105*fly);bowl.localRotation=Quaternion.Euler(0,0,-fly*28);shellAlpha.alpha=1-Mathf.Clamp01((t-1.85f)/.45f);
   flash.color=new Color(1,.97f,.8f,Mathf.Clamp01(1-Mathf.Abs(t-1.25f)/.12f)*.6f);
   if(t>=1.15f&&!sounded){sounded=true;if(t<1.8f)UISound.Cue("heavy");}
   shadow.gameObject.SetActive(visible);shadow.localScale=new Vector3(.75f+.25f*jump,.8f+.2f*jump,1);
   if(visible){
    float size=Mathf.Lerp(.12f,1,Mathf.SmoothStep(0,1,jump));float squash=Mathf.Sin(landing*Mathf.PI)*.2f;float flourish=Mathf.Sin(pose*Mathf.PI);
    portrait.localScale=new Vector3(size*(1+squash),size*(1-squash),1);portrait.anchoredPosition=new Vector2(Mathf.Sin(jump*Mathf.PI)*-35,15+Mathf.Sin(jump*Mathf.PI)*125+flourish*15);portrait.localRotation=Quaternion.Euler(0,0,Mathf.Sin(jump*Mathf.PI)*-14+flourish*8);
    art.color=t<1.47f?new Color(.12f,.22f,.3f):Color.white;art.sprite=t>=2.65f?heroPose:idlePose;
    heading.text=t<2.35f?"새로운 친구 등장!":"새로운 선수 합류!";caption.fontSize=40;caption.text=t<2.35f?"":AnimalInfo.Names[AnimalInfo.Index(result.animal)];detail.text=t<2.65f?"":AnimalInfo.Skills[AnimalInfo.Index(result.animal)]+"  /  "+AnimalInfo.Ultimates[AnimalInfo.Index(result.animal)];
   }
   float impact=t-2.35f;shockwave.gameObject.SetActive(impact>=0&&impact<.65f);
   if(impact>=0){shockwave.localScale=new Vector3(1+impact*3,1+impact*2,1);shockwave.GetComponent<Image>().color=new Color(1,.84f,.35f,Mathf.Clamp01(1-impact/.65f));
    if(!landed){landed=true;if(t<3.1f)UISound.Cue("bump");UISound.Play(true);}
   }
   for(int i=0;i<dust.Length;i++){var p=dust[i];p.gameObject.SetActive(impact>=0&&impact<.7f);if(impact>=0){float direction=i%2==0?-1:1;float v=(90+i*12)*impact;p.anchoredPosition=new Vector2(direction*(65+v),-125+Mathf.Sin(impact*4)*20+(i%3)*6);p.localScale=Vector3.one*(.6f+impact);p.GetComponent<Image>().color=new Color(1,.95f,.75f,Mathf.Clamp01(1-impact/.7f));}}
   float age=t-2.4f;for(int i=0;i<confetti.Length;i++){var c=confetti[i];c.gameObject.SetActive(age>=0&&age<1.8f);if(age>=0){float side=i%2==0?-1:1;c.anchoredPosition=new Vector2(side*(210+(i%8)*28+age*65),-100+age*(390+i%5*30)-age*age*210);c.localRotation=Quaternion.Euler(0,0,i*19+age*180);c.localScale=new Vector3(Mathf.Cos(age*7+i),1,1);}}
   if(t>=4.3f){animating=false;revealed=true;skip.gameObject.SetActive(false);action.gameObject.SetActive(true);action.interactable=true;action.GetComponentInChildren<Text>().text="선수 선택하고 로비로";foreach(var c in confetti)c.gameObject.SetActive(false);flash.color=Color.clear;portrait.localRotation=Quaternion.identity;}
  }
 }
}





