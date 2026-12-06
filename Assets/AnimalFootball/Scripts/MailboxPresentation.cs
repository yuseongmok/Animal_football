using System;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 public sealed class MailboxPresentation:MonoBehaviour {
  ArenaController arena;ArenaUI ui;Sprite round;RectTransform root,content,ticket,reward,flyingTicket;ScrollRect scroll;GameObject celebration;
  Text title,body,status,total,count,rewardText,toast;Button claim,reload;MailItem[] items=Array.Empty<MailItem>();string selected,account;bool busy;float celebrateAt=-10;
  readonly System.Collections.Generic.List<Image> rows=new System.Collections.Generic.List<Image>();
  readonly RectTransform[] confetti=new RectTransform[18];
  static readonly Color Cream=new Color(1,.97f,.88f),Gold=new Color(1,.8f,.18f),Teal=new Color(.04f,.4f,.36f),Ink=new Color(.1f,.2f,.22f);
  public void Build(ArenaController a,RectTransform r,Sprite sprite){arena=a;ui=a.ui;root=r;round=sprite;
   Label(r,"우편함",38,new Vector2(-350,267),new Vector2(260,60),Ink);
   total=Label(r,"",24,new Vector2(175,267),new Vector2(310,50),Teal);
   Button(r,"닫기",new Vector2(435,267),new Vector2(110,54),()=>r.parent.gameObject.SetActive(false));
   count=Label(r,"도착한 선물",25,new Vector2(-290,200),new Vector2(360,45),Teal);
   var viewport=Panel(r,"Mail list",new Vector2(-290,-20),new Vector2(370,390),new Color(.83f,.9f,.85f));viewport.gameObject.AddComponent<RectMask2D>();viewport.GetComponent<Image>().raycastTarget=true;
   content=FlowUI.Box(viewport,"Mail rows",Vector2.zero,new Vector2(350,390),Color.clear);content.anchorMin=content.anchorMax=new Vector2(.5f,1);content.pivot=new Vector2(.5f,1);
   scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
   var track=Panel(r,"Mail scroll track",new Vector2(-97,-20),new Vector2(10,380),new Color(.72f,.82f,.76f));var handle=Panel(track,"Mail scroll handle",Vector2.zero,Vector2.zero,Teal);handle.anchorMin=Vector2.zero;handle.anchorMax=Vector2.one;handle.offsetMin=handle.offsetMax=Vector2.zero;handle.GetComponent<Image>().raycastTarget=true;var bar=track.gameObject.AddComponent<Scrollbar>();bar.handleRect=handle;bar.targetGraphic=handle.GetComponent<Image>();bar.direction=Scrollbar.Direction.BottomToTop;scroll.verticalScrollbar=bar;
   var letter=Panel(r,"Selected letter",new Vector2(195,20),new Vector2(535,420),Color.white);
   title=Label(letter,"",31,new Vector2(0,155),new Vector2(490,70),Ink);body=Label(letter,"",23,new Vector2(0,69),new Vector2(480,100),Ink);
   reward=Panel(letter,"Ticket reward",new Vector2(0,-73),new Vector2(455,145),Teal);
   ticket=Panel(reward,"Golden ticket",new Vector2(-125,0),new Vector2(155,90),Gold);ticket.localRotation=Quaternion.Euler(0,0,8);Label(ticket,"★",50,Vector2.zero,new Vector2(140,80),Teal);
   Label(reward,"동물 뽑기권",27,new Vector2(85,30),new Vector2(240,45),Cream);rewardText=Label(reward,"",36,new Vector2(85,-22),new Vector2(240,60),Gold);
   status=Label(r,"",21,new Vector2(195,-218),new Vector2(540,50),Teal);
   claim=Button(r,"선물 받기",new Vector2(195,-279),new Vector2(535,65),Claim);
   reload=Button(r,"새로고침",new Vector2(-290,-268),new Vector2(350,60),Load);
   celebration=Panel(r,"Gift received",Vector2.zero,new Vector2(650,300),Cream).gameObject;celebration.GetComponent<Image>().raycastTarget=true;
   Label(celebration.transform,"선물이 도착했어요!",38,new Vector2(0,85),new Vector2(610,65),Teal);toast=Label(celebration.transform,"",36,new Vector2(0,-65),new Vector2(610,70),Teal);
   flyingTicket=Panel(celebration.transform,"Received ticket",new Vector2(0,5),new Vector2(140,72),Gold);Label(flyingTicket,"★",42,Vector2.zero,new Vector2(130,65),Teal);
   for(int i=0;i<confetti.Length;i++)confetti[i]=FlowUI.Box(celebration.transform,"Gift confetti",Vector2.zero,new Vector2(7,13),i%2==0?Gold:Teal);
   celebration.SetActive(false);
  }
  RectTransform Panel(Transform p,string n,Vector2 at,Vector2 size,Color c){var r=FlowUI.Box(p,n,at,size,c);var im=r.GetComponent<Image>();im.sprite=round;im.type=Image.Type.Sliced;return r;}
  Text Label(Transform p,string value,int size,Vector2 at,Vector2 bounds,Color color){var t=FlowUI.Label(p,ui,value,size,at,bounds);t.color=color;t.fontStyle=FontStyle.Bold;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;}
  Button Button(Transform p,string s,Vector2 at,Vector2 size,UnityEngine.Events.UnityAction action){var r=Panel(p,s,at,size,Gold);r.GetComponent<Image>().raycastTarget=true;var b=r.gameObject.AddComponent<Button>();b.targetGraphic=r.GetComponent<Image>();b.onClick.AddListener(action);Label(r,s,25,Vector2.zero,size-new Vector2(14,8),Ink);r.gameObject.AddComponent<UIJuice>();return b;}
  public void Open(){if(account!=arena.network.Profile?.id){account=arena.network.Profile?.id;items=Array.Empty<MailItem>();selected=null;busy=false;}celebration.SetActive(false);Load();}
  public void Load(){if(busy)return;busy=true;claim.interactable=reload.interactable=false;status.text="우편을 불러오는 중…";string user=account;arena.network.Mail(r=>{if(user!=arena.network.Profile?.id)return;busy=false;reload.interactable=true;if(!string.IsNullOrEmpty(r.error)){Select(selected);status.text=r.error;return;}Apply(r);});}
  public void Apply(ApiResult r){items=r.mail??Array.Empty<MailItem>();if(Array.Find(items,m=>m.id==selected)==null)selected=Array.Find(items,m=>!m.claimed)?.id??(items.Length>0?items[0].id:null);
   foreach(Transform c in content){c.gameObject.SetActive(false);Destroy(c.gameObject);}rows.Clear();content.sizeDelta=new Vector2(350,Mathf.Max(390,items.Length*108+8));
   for(int i=0;i<items.Length;i++){var item=items[i];var b=Button(content,"",new Vector2(0,-8-i*108-48),new Vector2(345,96),()=>Select(item.id));var rt=(RectTransform)b.transform;rt.anchorMin=rt.anchorMax=new Vector2(.5f,1);rt.pivot=new Vector2(.5f,.5f);rows.Add(b.GetComponent<Image>());
    Label(b.transform,item.title,25,new Vector2(0,19),new Vector2(325,40),Ink);Label(b.transform,item.claimed?"수령 완료":"뽑기권 ×"+item.tickets+"  ·  받기 가능",21,new Vector2(0,-23),new Vector2(325,34),Teal);
   }count.text="도착한 우편  "+items.Length;total.text="보유 뽑기권  "+(arena.network.Profile?.tickets??0)+"장";Select(selected);ui.UpdateAccount();
  }
  public void Select(string id){selected=id;var item=Array.Find(items,m=>m.id==id);for(int i=0;i<rows.Count;i++)rows[i].color=items[i].id==id?Gold:items[i].claimed?new Color(.86f,.9f,.87f):Cream;
   title.text=item?.title??"도착한 우편이 없어요";body.text=item?.description??"새로운 구단 소식을 기다려주세요.";reward.gameObject.SetActive(item!=null);rewardText.text="× "+(item?.tickets??0);claim.interactable=!busy&&item!=null&&!item.claimed;claim.GetComponentInChildren<Text>().text=item==null?"받을 선물이 없어요":item.claimed?"수령 완료":"선물 받기";status.text=item==null?"새로고침으로 새 우편을 확인하세요":item.claimed?"보상은 보유 뽑기권에 추가됐어요.":"우편을 선택하고 선물을 받아보세요.";
  }
  public void Claim(){var item=Array.Find(items,m=>m.id==selected);if(busy||item==null||item.claimed)return;busy=true;claim.interactable=reload.interactable=false;status.text="선물을 받는 중…";string user=account;int amount=item.tickets;
   arena.network.ClaimMail(item.id,r=>{if(user!=arena.network.Profile?.id)return;busy=false;reload.interactable=true;if(!string.IsNullOrEmpty(r.error)){Select(selected);status.text=r.error;return;}Apply(r);if(gameObject.activeInHierarchy){celebrateAt=Time.unscaledTime;toast.text="동물 뽑기권  ×"+amount;celebration.SetActive(true);celebration.transform.SetAsLastSibling();UISound.Play(true);}});
  }
  void Update(){if(celebration==null||!celebration.activeSelf)return;float t=Time.unscaledTime-celebrateAt;flyingTicket.anchoredPosition=new Vector2(0,5+Mathf.Sin(Mathf.Clamp01(t/.7f)*Mathf.PI)*18);flyingTicket.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*4)*8);celebration.transform.localScale=Vector3.one*(.88f+.12f*Mathf.Clamp01(t/.25f)+Mathf.Sin(Mathf.Clamp01(t/.35f)*Mathf.PI)*.06f);for(int i=0;i<confetti.Length;i++){confetti[i].anchoredPosition=new Vector2((i%2==0?-1:1)*(100+i*9+t*20),35+t*(100+i%4*20)-t*t*95);confetti[i].localRotation=Quaternion.Euler(0,0,i*31+t*130);}if(t>1.6f)celebration.SetActive(false);}
 }
}
