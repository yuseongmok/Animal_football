using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 // Reuses the club artwork. Pooled UI layers animate without video or new downloads.
 public sealed class DrawCeremony:MonoBehaviour {
  Image dim,chargeRing;RectTransform orbit,stage;CanvasGroup prize;Text badge;readonly RectTransform[] stars=new RectTransform[12];
  static readonly Color Cream=new Color(1,.98f,.88f),Gold=new Color(1,.8f,.18f),Teal=new Color(.025f,.31f,.28f);
  ArenaUI ui;ArenaController arena;readonly Sprite[] stageSprites=new Sprite[2];
  public void Build(ArenaController a,RectTransform cover,RectTransform layout){arena=a;ui=a.ui;
   var bg=FlowUI.Box(cover,"Recruitment stadium",Vector2.zero,Vector2.zero,Color.white);FlowUI.Stretch(bg,0);bg.GetComponent<Image>().sprite=Resources.Load<Sprite>("Lobby/stadium");bg.SetAsFirstSibling();
   var dark=FlowUI.Box(cover,"Ceremony lighting",Vector2.zero,Vector2.zero,new Color(.015f,.13f,.16f,.84f));FlowUI.Stretch(dark,0);dim=dark.GetComponent<Image>();dark.SetSiblingIndex(1);
   stage=FlowUI.Box(layout,"Illustrated presentation podium",new Vector2(0,-95),new Vector2(470,100),Color.white);stage.GetComponent<Image>().sprite=StageArt(false);
   orbit=FlowUI.Box(layout,"Ceremony sparkles",Vector2.zero,new Vector2(900,450),Color.clear);
   var charge=FlowUI.Box(orbit,"Opening light ring",new Vector2(0,10),new Vector2(310,310),Gold);chargeRing=charge.GetComponent<Image>();chargeRing.sprite=a.ringSprite;
   for(int i=0;i<stars.Length;i++){var star=FlowUI.Label(orbit,ui,"★",28+i%3*10,Vector2.zero,new Vector2(65,65));star.color=i%2==0?Gold:Cream;star.raycastTarget=false;stars[i]=star.rectTransform;}
   var plaque=FlowUI.Box(layout,"Recruit ribbon",new Vector2(0,282),new Vector2(440,75),Color.white);plaque.GetComponent<Image>().sprite=StageArt(true);badge=FlowUI.Label(plaque,ui,"와일드 킥 · 선수 영입",21,new Vector2(35,0),new Vector2(335,44));badge.color=Teal;badge.fontStyle=FontStyle.Bold;
   var panel=FlowUI.Box(layout,"Reward nameplate",new Vector2(0,-215),new Vector2(780,132),Cream);ClubUISkin.Panel(panel.GetComponent<Image>(),true);prize=panel.gameObject.AddComponent<CanvasGroup>();
   // Insert all decoration below the existing content and controls.
   stage.SetSiblingIndex(layout.Find("Scout capsule").GetSiblingIndex());orbit.SetSiblingIndex(layout.Find("Recruit badge").GetSiblingIndex());plaque.SetSiblingIndex(layout.Find("Recruit badge").GetSiblingIndex());panel.SetSiblingIndex(layout.Find("New animal").GetSiblingIndex());
  }
  public void Style(Text heading,Text caption,Text detail,Text balance,Button action,Button close,Button skip,RectTransform oldSeal){
   oldSeal.gameObject.SetActive(false);heading.fontStyle=FontStyle.Bold;heading.fontSize=44;
   caption.color=Teal;caption.fontStyle=FontStyle.Bold;caption.fontSize=32;caption.rectTransform.sizeDelta=new Vector2(760,55);caption.rectTransform.anchoredPosition=new Vector2(0,-180);
   detail.color=Teal;detail.fontSize=23;detail.rectTransform.sizeDelta=new Vector2(750,60);detail.rectTransform.anchoredPosition=new Vector2(0,-239);
   foreach(var b in new[]{action,close,skip}){ClubUISkin.Style(b,b==action);b.GetComponentInChildren<Text>().fontSize=b==action?30:24;if(b.GetComponent<UIJuice>()==null)b.gameObject.AddComponent<UIJuice>();}
   FlowUI.Place((RectTransform)action.transform,new Vector2(0,-325),new Vector2(500,76));
   balance.fontSize=25;balance.rectTransform.sizeDelta=new Vector2(380,55);balance.rectTransform.anchoredPosition=new Vector2(470,315);
  }
  Sprite StageArt(bool ribbon){int index=ribbon?1:0;if(stageSprites[index]!=null)return stageSprites[index];var t=Resources.Load<Texture2D>("Lobby/recruit-stage-v1");if(t==null)return null;var r=ribbon?new Rect(12,90,1512,263):new Rect(72,528,1388,365);float sx=t.width/1536f,sy=t.height/1024f;return stageSprites[index]=Sprite.Create(t,new Rect(r.x*sx,r.y*sy,r.width*sx,r.height*sy),new Vector2(.5f,.5f));}
  void OnDestroy(){foreach(var sprite in stageSprites)if(sprite!=null)Destroy(sprite);}
  public void Render(float t,bool reveal,bool idle){
   float opening=idle?0:Mathf.SmoothStep(0,1,Mathf.Clamp01((t-1.1f)/.6f));
   float anticipation=Mathf.Clamp01(t/1.1f),burst=Mathf.Clamp01((t-1.15f)/.55f);
   chargeRing.color=new Color(1,.85f,.3f,idle?.15f:t<1.15f?.15f+anticipation*.5f:(1-burst)*.8f);
   chargeRing.rectTransform.localScale=Vector3.one*(idle?1.05f+Mathf.Sin(t*2)*.025f:t<1.15f?1.2f-anticipation*.2f:1+burst*1.8f);
   dim.color=new Color(.015f,.13f,.16f,idle?.76f:Mathf.Lerp(.9f,.6f,opening));
   badge.text=reveal?"새로운 우리 팀 선수!":"와일드 킥 · 선수 영입";
   prize.alpha=idle||t>=2.35f?1:0;stage.localScale=Vector3.one*(1+(!idle?Mathf.Sin(Mathf.Clamp01((t-2.35f)/.4f)*Mathf.PI)*.08f:0));
   for(int i=0;i<stars.Length;i++){float angle=i*Mathf.PI*2/stars.Length+t*.14f;float radius=idle?230:t<1.1f?Mathf.Lerp(350,200,anticipation):210+opening*150;stars[i].anchoredPosition=new Vector2(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*150+25);stars[i].localScale=Vector3.one*(.6f+.35f*Mathf.Sin(t*2+i));stars[i].localRotation=Quaternion.Euler(0,0,Mathf.Sin(t+i)*12);}
  }
 }
}


