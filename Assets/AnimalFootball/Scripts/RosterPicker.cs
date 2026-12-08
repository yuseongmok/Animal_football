using System;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 // Presentation only. Ownership and the selected animal remain account/game state.
 public sealed class RosterPicker:MonoBehaviour {
  ArenaController arena;ArenaFrontEnd front;ArenaUI ui;RectTransform surface,shade,content;ScrollRect scroll;RectMask2D clip;Text scrollHint;
  Image hero;Text nameLabel,count,hint,skillName,skillDetail,ultimateName,ultimateDetail;Button choose;
  readonly Image[] cards=new Image[AnimalInfo.Ids.Length];readonly Image[] portraits=new Image[AnimalInfo.Ids.Length];readonly Text[] states=new Text[AnimalInfo.Ids.Length];
  int index=-1;float selectedAt=-10;static readonly Color Ink=new Color(.23f,.13f,.07f),Teal=new Color(.04f,.4f,.35f);

  static readonly string[] Skills={"짧게 돌진해 공과 상대를 밀쳐요","배로 미끄러지며 얼음길을 남겨요","대시 버튼으로 세 번 연속 달려요","넓게 목을 휘둘러 상대를 굴려요","전방의 공과 상대를 끌어당겨요","가까운 상대를 잡아 원하는 방향으로 던져요","커진 껍질에 숨어 공과 상대를 튕겨요","앞으로 돌진해 상대를 삼킨 뒤 뱉어요","바나나 껍질을 던져 미끄럼 함정을 만들어요","분신을 날리고 잠깐 몸을 숨겨요","가까운 상대에게 달려들어 움직임을 막아요","별회오리에 가둔 뒤 무작위 방향으로 날려요","트리를 떨어뜨려 공과 상대의 길을 막아요"};
  static readonly string[] Ultimates={"좌우로 강하게 돌진하며 상대를 끝까지 밀어요","얼음 펭귄을 발사해 미끄러운 길을 만들어요","공을 차올리고 가까운 지점으로 내려꽂아요","엎드려 회전하며 공과 상대를 튕겨요","먹물을 뿜어 밀쳐내고 상대 시야를 가려요","원하는 곳으로 뛰어올라 엉덩이로 내려찍어요","커다란 껍질이 경기장을 빠르게 튕겨 다녀요","넓게 포효해 가까운 상대를 더 강하게 날려요","경기장 곳곳에 바나나 함정을 흩뿌려요","가짜 공 두 개를 섞어 상대를 속여요","연속 펀치로 붙잡고 마지막 한 방으로 날려요","무지개길로 아군을 강화하고 별 유성을 내려요","빠른 썰매를 몰아요. 아군은 앞에서 함께 달려요"};
  public GameObject Build(ArenaController a,Transform parent){arena=a;front=a.GetComponent<ArenaFrontEnd>();ui=a.ui;
   shade=FlowUI.Box(parent,"Player roster",Vector2.zero,Vector2.zero,new Color(.04f,.12f,.1f,.8f));FlowUI.Stretch(shade,0);shade.GetComponent<Image>().raycastTarget=true;
   surface=FlowUI.Box(shade,"Club player album",Vector2.zero,new Vector2(1280,670),Color.white);ClubUISkin.Panel(surface.GetComponent<Image>(),true);
   Label(surface,"우리 구단 선수들",36,new Vector2(-350,280),new Vector2(600,60));
   count=Label(surface,"",22,new Vector2(-350,235),new Vector2(600,36));count.color=Teal;
   ActionButton(surface,"닫기",new Vector2(540,280),new Vector2(120,54),()=>shade.gameObject.SetActive(false),false);
   var viewport=FlowUI.Box(surface,"Scrollable player cards",new Vector2(-282,-25),new Vector2(634,428),new Color(1,1,1,.01f));viewport.GetComponent<Image>().raycastTarget=true;clip=viewport.gameObject.AddComponent<RectMask2D>();clip.softness=new Vector2Int(0,18);
   content=FlowUI.Box(viewport,"Player cards",Vector2.zero,new Vector2(634,792),Color.clear);content.anchorMin=content.anchorMax=new Vector2(.5f,1);content.pivot=new Vector2(.5f,1);content.anchoredPosition=Vector2.zero;
   scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=42;scroll.decelerationRate=.12f;
   for(int i=0;i<cards.Length;i++){int n=i;var b=ActionButton(content,"",Vector2.zero,new Vector2(146,182),()=>Preview(n),false);b.name="Player "+AnimalInfo.Ids[i];var r=(RectTransform)b.transform;r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.anchoredPosition=new Vector2(-237+(i%4)*158,-99-(i/4)*198);cards[i]=b.GetComponent<Image>();cards[i].sprite=RosterArt.Get(0);cards[i].type=Image.Type.Sliced;cards[i].pixelsPerUnitMultiplier=2;
    portraits[i]=Picture(r,ui.portraits[i],new Vector2(0,25),new Vector2(116,108));Label(r,AnimalInfo.Names[i],24,new Vector2(0,-39),new Vector2(140,34));states[i]=Label(r,"",18,new Vector2(0,-68),new Vector2(140,28));states[i].color=Teal;
   }
   var track=FlowUI.Box(surface,"Scroll track",new Vector2(51,-25),new Vector2(6,428),new Color(.04f,.4f,.35f,.12f));var handle=FlowUI.Box(track,"Scroll thumb",Vector2.zero,Vector2.zero,Teal);FlowUI.Stretch(handle,0);handle.GetComponent<Image>().raycastTarget=true;var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle;bar.targetGraphic=handle.GetComponent<Image>();bar.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
   scrollHint=Label(surface,"",20,new Vector2(-282,-280),new Vector2(620,40));scrollHint.color=Teal;
   hero=Picture(surface,ui.portraits[0],new Vector2(340,159),new Vector2(235,190));nameLabel=Label(surface,"",34,new Vector2(340,46),new Vector2(480,50));
   Ability(false,new Vector2(340,-38),out skillName,out skillDetail);Ability(true,new Vector2(340,-149),out ultimateName,out ultimateDetail);
   hint=Label(surface,"",19,new Vector2(340,-233),new Vector2(480,30));hint.color=Teal;
   choose=ActionButton(surface,"선수 선택",new Vector2(340,-280),new Vector2(450,62),Choose,true);
   Preview((int)a.selectedAnimal);Canvas.willRenderCanvases+=Fit;shade.gameObject.SetActive(false);return shade.gameObject;
  }
  void Ability(bool ultimate,Vector2 at,out Text title,out Text description){var row=FlowUI.Box(surface,ultimate?"Ultimate preview":"Skill preview",at,new Vector2(490,100),Color.clear);Picture(row,RosterArt.Get(ultimate?3:2),new Vector2(-209,18),new Vector2(56,56));title=Label(row,"",25,new Vector2(35,27),new Vector2(390,36));title.alignment=TextAnchor.MiddleLeft;title.color=Teal;description=Label(row,"",21,new Vector2(35,-35),new Vector2(390,64));description.alignment=TextAnchor.UpperLeft;description.fontStyle=FontStyle.Normal;}
  Button ActionButton(Transform p,string text,Vector2 at,Vector2 size,UnityEngine.Events.UnityAction action,bool primary){var b=FlowUI.Button(p,ui,text,at,size,action);ClubUISkin.Style(b,primary);b.GetComponentInChildren<Text>().fontSize=25;return b;}
  Text Label(Transform p,string text,int size,Vector2 at,Vector2 bounds){var t=FlowUI.Label(p,ui,text,size,at,bounds);t.color=Ink;t.fontStyle=FontStyle.Bold;t.verticalOverflow=VerticalWrapMode.Overflow;return t;}
  Image Picture(Transform p,Sprite sprite,Vector2 at,Vector2 size){var r=FlowUI.Box(p,"Illustration",at,size,Color.white);var im=r.GetComponent<Image>();im.sprite=sprite;im.preserveAspect=true;return im;}
  bool Owned(int n)=>n>=0&&n<AnimalInfo.Ids.Length&&arena.network.Profile?.unlocked!=null&&Array.IndexOf(arena.network.Profile.unlocked,AnimalInfo.Ids[n])>=0;
  public void OpenPreview(int n){Preview(n);scroll.StopMovement();int ordinal=0;for(int i=0;i<index;i++)if(Owned(i))ordinal++;content.anchoredPosition=new Vector2(0,Mathf.Clamp((ordinal/4)*198,0,Mathf.Max(0,content.rect.height-scroll.viewport.rect.height)));}
  public void Preview(int n){if(Owned(n)&&index!=n){index=n;selectedAt=Time.unscaledTime;}Refresh();}
  public void Refresh(){
   if(!Owned(index)){index=-1;for(int i=0;i<cards.Length;i++)if(Owned(i)){index=i;break;}}
   int owned=0;for(int i=0;i<cards.Length;i++){bool has=Owned(i);cards[i].gameObject.SetActive(has);if(!has)continue;cards[i].rectTransform.anchoredPosition=new Vector2(-237+(owned%4)*158,-99-(owned/4)*198);owned++;cards[i].sprite=RosterArt.Get(i==index?1:0);cards[i].color=Color.white;states[i].text=(int)arena.selectedAnimal==i?"선택 중":"보유";}
   float height=Mathf.Max(scroll.viewport.rect.height,Mathf.Ceil(owned/4f)*198+8);if(content.sizeDelta.y!=height){content.sizeDelta=new Vector2(634,height);content.anchoredPosition=new Vector2(0,Mathf.Clamp(content.anchoredPosition.y,0,height-scroll.viewport.rect.height));}
   bool overflow=height>scroll.viewport.rect.height+1;scroll.vertical=overflow;scroll.verticalScrollbar.gameObject.SetActive(overflow);scrollHint.text=overflow?"스크롤해서 우리 선수를 골라보세요":"보유한 선수만 표시돼요";
   count.text="보유 선수  "+owned+"명";hero.gameObject.SetActive(owned>0);skillName.transform.parent.gameObject.SetActive(owned>0);ultimateName.transform.parent.gameObject.SetActive(owned>0);
   if(index<0){nameLabel.text="첫 선수를 영입해보세요";hint.text="동물 뽑기로 새로운 선수를 만나요";choose.GetComponentInChildren<Text>().text="뽑기로 영입하기";return;}
   hero.sprite=ui.portraits[index];nameLabel.text=AnimalInfo.Names[index];skillName.text="스킬 · "+AnimalInfo.Skills[index];skillDetail.text=Skills[index];ultimateName.text="궁극기 · "+AnimalInfo.Ultimates[index];ultimateDetail.text=Ultimates[index];hint.text="함께 경기할 선수를 선택하세요";choose.GetComponentInChildren<Text>().text="이 선수로 뛰기";
  }
  void Choose(){if(Owned(index)){front.Select(index);shade.gameObject.SetActive(false);}else{shade.gameObject.SetActive(false);front.OpenShop();ui.GetComponent<CharacterDrawUI>().Open();}}
  void Fit(){if(shade!=null){surface.localScale=Vector3.one*Mathf.Min(1,Mathf.Min((shade.rect.width-24)/1280,(shade.rect.height-24)/670));clip.PerformClipping();}}
  void Update(){if(shade==null||!shade.gameObject.activeInHierarchy)return;float t=Mathf.Clamp01((Time.unscaledTime-selectedAt)/.32f);float bounce=Mathf.Sin(t*Mathf.PI)*(1-t);hero.rectTransform.localScale=Vector3.one*(1+.09f*bounce);hero.rectTransform.anchoredPosition=new Vector2(340,159+12*bounce);for(int i=0;i<portraits.Length;i++)portraits[i].rectTransform.localScale=Vector3.one*(1+(i==index?.09f*bounce:0));}
  void OnDestroy(){Canvas.willRenderCanvases-=Fit;}
 }
 internal static class RosterArt {
  static readonly Sprite[] sprites=new Sprite[4];
  internal static Sprite Get(int index){if(sprites[index]!=null)return sprites[index];var t=Resources.Load<Texture2D>("Lobby/roster-cards-v1");if(t==null)return ClubUISkin.Get(index<2?2:0);Rect[] bounds={new Rect(84,554,600,380),new Rect(844,554,612,380),new Rect(222,100,320,328),new Rect(980,100,334,328)};float sx=t.width/1536f,sy=t.height/1024f;var b=bounds[index];var r=new Rect(b.x*sx,b.y*sy,b.width*sx,b.height*sy);sprites[index]=Sprite.Create(t,r,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,index<2?new Vector4(90*sx,80*sy,140*sx,120*sy):Vector4.zero);return sprites[index];}
 }
}

