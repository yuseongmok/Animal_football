using System;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 public sealed class MailboxPresentation:MonoBehaviour {
  ArenaController arena;ArenaUI ui;Sprite round;RectTransform root,content,ticket,reward,flyingTicket;ScrollRect scroll;GameObject celebration,rewardShade;Image envelope,emptyArt;RectMask2D clip;
  Text title,body,status,total,count,rewardText,toast;Button claim,reload;MailItem[] items=Array.Empty<MailItem>();string selected,account;bool busy;float celebrateAt=-10;
  readonly System.Collections.Generic.List<Image> rows=new System.Collections.Generic.List<Image>();
  readonly RectTransform[] confetti=new RectTransform[18];
  static readonly Color Cream=new Color(1,.97f,.88f),Gold=new Color(1,.8f,.18f),Teal=new Color(.04f,.4f,.36f),Ink=new Color(.1f,.2f,.22f);
  public void Build(ArenaController a,RectTransform r,Sprite sprite){arena=a;ui=a.ui;root=r;round=sprite;ClubUISkin.Panel(r.GetComponent<Image>(),true);
   Label(r,"우편함",38,new Vector2(-350,267),new Vector2(260,60),Ink);
   total=Label(r,"",24,new Vector2(175,267),new Vector2(310,50),Teal);
   Button(r,"닫기",new Vector2(435,267),new Vector2(110,54),()=>r.parent.gameObject.SetActive(false));
   count=Label(r,"도착한 선물",25,new Vector2(-290,200),new Vector2(360,45),Teal);
   var viewport=Panel(r,"Mail list",new Vector2(-290,-20),new Vector2(370,390),Color.clear);clip=viewport.gameObject.AddComponent<RectMask2D>();clip.softness=new Vector2Int(0,14);viewport.GetComponent<Image>().raycastTarget=true;
   content=FlowUI.Box(viewport,"Mail rows",Vector2.zero,new Vector2(350,390),Color.clear);content.anchorMin=content.anchorMax=new Vector2(.5f,1);content.pivot=new Vector2(.5f,1);
   scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
   var track=Panel(r,"Mail scroll track",new Vector2(-97,-20),new Vector2(5,380),new Color(.72f,.82f,.76f));track.GetComponent<Image>().sprite=null;var handle=Panel(track,"Mail scroll handle",Vector2.zero,Vector2.zero,Teal);handle.GetComponent<Image>().sprite=null;handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.offsetMin=handle.offsetMax=Vector2.zero;handle.GetComponent<Image>().raycastTarget=true;var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle;bar.targetGraphic=handle.GetComponent<Image>();bar.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;emptyArt=Picture(viewport,MailArt.Get(2),new Vector2(0,20),new Vector2(290,225));emptyArt.gameObject.SetActive(false);
   var letter=Panel(r,"Selected letter",new Vector2(195,20),new Vector2(535,420),Color.white);
   title=Label(letter,"",31,new Vector2(0,155),new Vector2(490,70),Ink);body=Label(letter,"",23,new Vector2(0,69),new Vector2(480,100),Ink);
   reward=Panel(letter,"Ticket reward",new Vector2(0,-73),new Vector2(455,145),Color.clear);
   ticket=Picture(reward,ClubMerchArt.Get(8),new Vector2(-125,0),new Vector2(175,145)).rectTransform;ticket.localRotation=Quaternion.Euler(0,0,6);
   Label(reward,"동물 뽑기권",27,new Vector2(85,30),new Vector2(240,45),Teal);rewardText=Label(reward,"",36,new Vector2(85,-22),new Vector2(240,60),Ink);
   status=Label(r,"",21,new Vector2(195,-218),new Vector2(540,50),Teal);
   claim=Button(r,"선물 받기",new Vector2(195,-279),new Vector2(535,65),Claim);
   reload=Button(r,"새로고침",new Vector2(-290,-268),new Vector2(350,60),Load);
   celebration=Panel(r,"Gift received",Vector2.zero,new Vector2(680,510),Cream).gameObject;celebration.GetComponent<Image>().raycastTarget=true;
   Label(celebration.transform,"선물이 도착했어요!",38,new Vector2(0,185),new Vector2(610,65),Teal);toast=Label(celebration.transform,"",36,new Vector2(0,-110),new Vector2(610,70),Teal);
   envelope=Picture(celebration.transform,MailArt.Get(0),new Vector2(0,10),new Vector2(290,215));flyingTicket=Picture(celebration.transform,ClubMerchArt.Get(8),new Vector2(0,40),new Vector2(185,150)).rectTransform;Label(celebration.transform,"보상이 내 계정에 보관됐어요",21,new Vector2(0,-159),new Vector2(600,40),Teal);Button(celebration.transform,"좋아요!",new Vector2(0,-211),new Vector2(450,62),()=>celebration.SetActive(false));
   for(int i=0;i<confetti.Length;i++)confetti[i]=FlowUI.Box(celebration.transform,"Gift confetti",Vector2.zero,new Vector2(7,13),i%2==0?Gold:Teal);
   var dim=FlowUI.Box(r,"Gift dim",Vector2.zero,new Vector2(1040,650),new Color(.02f,.12f,.1f,.78f));dim.GetComponent<Image>().raycastTarget=true;celebration.transform.SetParent(dim,false);rewardShade=dim.gameObject;rewardShade.SetActive(false);celebration.SetActive(false);Canvas.willRenderCanvases+=Clip;
  }
  RectTransform Panel(Transform p,string n,Vector2 at,Vector2 size,Color c){var r=FlowUI.Box(p,n,at,size,c);var im=r.GetComponent<Image>();im.sprite=round;im.type=Image.Type.Sliced;if(n=="Selected letter"||n=="Gift received")ClubUISkin.Panel(im,n=="Gift received");return r;}
  Text Label(Transform p,string value,int size,Vector2 at,Vector2 bounds,Color color){var t=FlowUI.Label(p,ui,value,size,at,bounds);t.color=color;t.fontStyle=FontStyle.Bold;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t;}
  Button Button(Transform p,string s,Vector2 at,Vector2 size,UnityEngine.Events.UnityAction action){var r=Panel(p,s,at,size,Gold);r.GetComponent<Image>().raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();b.onClick.AddListener(action);Label(r,s,25,Vector2.zero,size-new Vector2(14,8),Ink);r.gameObject.AddComponent<UIJuice>();ClubUISkin.Style(b,s!="닫기"&&s!="새로고침");return b;}
  public void Open(){if(account!=arena.network.Profile?.id){account=arena.network.Profile?.id;items=Array.Empty<MailItem>();selected=null;busy=false;}celebration.SetActive(false);Load();}
  public void Load(){if(busy||celebration.activeSelf)return;busy=true;claim.interactable=reload.interactable=false;status.text="우편을 불러오는 중…";string user=account;arena.network.Mail(r=>{if(user!=arena.network.Profile?.id)return;busy=false;reload.interactable=true;if(!string.IsNullOrEmpty(r.error)){Select(selected);status.text=r.error;return;}Apply(r);});}
  public void Apply(ApiResult r){items=r.mail??Array.Empty<MailItem>();if(Array.Find(items,m=>m.id==selected)==null)selected=Array.Find(items,m=>!m.claimed)?.id??(items.Length>0?items[0].id:null);
   foreach(Transform c in content){c.gameObject.SetActive(false);Destroy(c.gameObject);}rows.Clear();content.sizeDelta=new Vector2(350,Mathf.Max(390,items.Length*108+8));
   for(int i=0;i<items.Length;i++){var item=items[i];var b=Button(content,"",new Vector2(0,-8-i*108-48),new Vector2(345,96),()=>{if(!busy&&!celebration.activeSelf)Select(item.id);});var rt=(RectTransform)b.transform;rt.anchorMin=rt.anchorMax=new Vector2(.5f,1);rt.pivot=new Vector2(.5f,.5f);rows.Add(b.GetComponent<Image>());
    Picture(b.transform,MailArt.Get(item.claimed?3:0),new Vector2(-125,0),new Vector2(65,65));var rowTitle=Label(b.transform,item.title,23,new Vector2(37,20),new Vector2(245,44),Ink);rowTitle.resizeTextForBestFit=true;rowTitle.resizeTextMinSize=18;rowTitle.resizeTextMaxSize=23;Label(b.transform,item.claimed?"수령 완료":"뽑기권 ×"+item.tickets+"  ·  받기 가능",18,new Vector2(37,-25),new Vector2(245,34),Teal);
   }scroll.verticalScrollbar.handleRect.gameObject.SetActive(items.Length>3);scroll.verticalScrollbar.GetComponent<Image>().color=Color.clear;scroll.vertical=items.Length>3;scroll.verticalScrollbar.gameObject.SetActive(items.Length>3);emptyArt.gameObject.SetActive(items.Length==0);count.text="우편 "+items.Length+" · 받을 선물 "+Array.FindAll(items,m=>!m.claimed).Length;total.text="보유 뽑기권  "+(arena.network.Profile?.tickets??0)+"장";Select(selected);ui.UpdateAccount();
  }
  public void Select(string id){selected=id;var item=Array.Find(items,m=>m.id==id);for(int i=0;i<rows.Count;i++){rows[i].sprite=ClubUISkin.Get(items[i].id==id?0:1);rows[i].color=Color.white;}
   title.text=item?.title??"도착한 우편이 없어요";body.text=item?.description??"새로운 구단 소식을 기다려주세요.";reward.gameObject.SetActive(item!=null);rewardText.text="× "+(item?.tickets??0);claim.interactable=!busy&&item!=null&&!item.claimed;claim.GetComponentInChildren<Text>().text=item==null?"받을 선물이 없어요":item.claimed?"수령 완료":"선물 받기";status.text=item==null?"새로고침으로 새 우편을 확인하세요":item.claimed?"보상은 보유 뽑기권에 추가됐어요.":"우편을 선택하고 선물을 받아보세요.";
  }
  public void Claim(){var item=Array.Find(items,m=>m.id==selected);if(busy||celebration.activeSelf||item==null||item.claimed)return;busy=true;claim.interactable=reload.interactable=false;status.text="선물을 받는 중…";string user=account;int amount=item.tickets;
   arena.network.ClaimMail(item.id,r=>{if(user!=arena.network.Profile?.id)return;busy=false;reload.interactable=true;if(!string.IsNullOrEmpty(r.error)){Select(selected);status.text=r.error;return;}Apply(r);if(gameObject.activeInHierarchy){celebrateAt=Time.unscaledTime;toast.text="동물 뽑기권  ×"+amount;celebration.SetActive(true);celebration.transform.SetAsLastSibling();UISound.Play(true);}});
  }
  Image Picture(Transform p,Sprite sprite,Vector2 at,Vector2 size){var r=FlowUI.Box(p,"Mail artwork",at,size,Color.white);var im=r.GetComponent<Image>();im.sprite=sprite;im.preserveAspect=true;return im;}
  void Clip(){if(clip!=null)clip.PerformClipping();}
  void OnDestroy(){Canvas.willRenderCanvases-=Clip;}
  void Update(){if(rewardShade!=null)rewardShade.SetActive(celebration.activeSelf);if(celebration==null||!celebration.activeSelf)return;float t=Time.unscaledTime-celebrateAt;envelope.sprite=MailArt.Get(t<.3f?0:1);envelope.rectTransform.localRotation=Quaternion.Euler(0,0,t<.3f?Mathf.Sin(t*55)*5:Mathf.Sin(t*2)*2);flyingTicket.gameObject.SetActive(t>=.3f);float reveal=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.3f)/.55f));flyingTicket.anchoredPosition=new Vector2(0,20+65*reveal);flyingTicket.localScale=Vector3.one*(.45f+.55f*reveal);flyingTicket.localRotation=Quaternion.Euler(0,0,-8+Mathf.Sin(t*2)*4);celebration.transform.localScale=Vector3.one*(.92f+.08f*Mathf.Clamp01(t/.22f)+Mathf.Sin(Mathf.Clamp01(t/.32f)*Mathf.PI)*.04f);for(int i=0;i<confetti.Length;i++){bool active=t>.3f&&t<1.7f;confetti[i].gameObject.SetActive(active);if(!active)continue;float age=t-.3f;confetti[i].anchoredPosition=new Vector2((i%2==0?-1:1)*(100+i*8+age*25),40+age*(90+i%4*18)-age*age*90);confetti[i].localRotation=Quaternion.Euler(0,0,i*31+age*130);confetti[i].localScale=Vector3.one*Mathf.Clamp01((1.7f-t)*2);}}
 }
}



