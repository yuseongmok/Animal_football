using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 // Presentation only: all grants and restoration originate on the account server.
 public sealed class ClubPurchaseUI:MonoBehaviour {
  ArenaController arena;ArenaFrontEnd front;ArenaUI ui;GameObject screen,catalog,dialog;RectTransform viewport,layout,rewardIcon;
  GameObject testOptions;bool testsExpanded;Text wallet,notice,title,detail,confirmText,modeText;Button confirm,cancel,close,modeButton;ShopProduct[] products;ShopProduct selected;GameObject supporterBadge;Outline supporterFrame;
  ClubStoreVisual visuals;GameObject tabs;InputField nickname;bool renameMode,wantRename,shortcutsBound;int tabIndex;readonly Button[] tabButtons=new Button[3];
  string accountId,requestId,testMode="Normal";bool busy,pending;float pollAt,rewardAt=-100;int generation;
  readonly RectTransform[] particles=new RectTransform[24];
  static readonly Color Ink=new Color(.06f,.22f,.22f),Cream=new Color(1,.97f,.86f),Gold=new Color(1,.79f,.17f),Teal=new Color(.04f,.48f,.43f);
  public bool IsShowing=>screen!=null&&screen.activeSelf;
  public void Build(ArenaController a){arena=a;ui=a.ui;front=a.GetComponent<ArenaFrontEnd>();
   viewport=FlowUI.Box(ui.transform,"Club purchases",Vector2.zero,Vector2.zero,new Color(.035f,.20f,.17f,1));FlowUI.Stretch(viewport,0);viewport.GetComponent<Image>().raycastTarget=true;screen=viewport.gameObject;
   layout=FlowUI.Box(viewport,"Safe purchase layout",Vector2.zero,new Vector2(1400,760),Color.clear);
   visuals=new ClubStoreVisual(a);visuals.Backdrop(layout);
   Label(layout,"WILD KICK CLUB SHOP",18,new Vector2(0,310),new Vector2(500,32),Gold);
   Label(layout,"와일드 킥 구단 매점",40,new Vector2(0,268),new Vector2(950,70),Cream);
   wallet=Label(layout,"",23,new Vector2(505,282),new Vector2(330,45),Gold);
   close=Button(layout,"닫기",new Vector2(-580,282),new Vector2(68,62),Close);close.GetComponentInChildren<Text>().text="×";ClubUISkin.Style(close,false);
   tabs=FlowUI.Box(layout,"Store departments",new Vector2(0,205),new Vector2(940,62),Color.white).gameObject;ClubUISkin.Panel(tabs.GetComponent<Image>(),false);
   for(int i=0;i<3;i++){int index=i;tabButtons[i]=Button(tabs.transform,new[]{"코인","패키지","아이템"}[i],new Vector2((i-1)*305,0),new Vector2(300,52),()=>SwitchTab(index));}
   catalog=FlowUI.Box(layout,"Products",new Vector2(0,-47),new Vector2(1260,430),Color.clear).gameObject;
   notice=Label(layout,"상품을 불러오는 중…",24,new Vector2(0,-302),new Vector2(1220,38),Cream);
   Label(layout,"모의 결제 · 실제 요금이 청구되지 않습니다",23,new Vector2(0,-346),new Vector2(1000,40),new Color(.65f,.82f,.78f));
   var panel=FlowUI.Box(layout,"Checkout",new Vector2(0,-35),new Vector2(920,440),Cream);Round(panel);dialog=panel.gameObject;
   title=Label(panel,"",33,new Vector2(0,160),new Vector2(820,65),Ink);
   rewardIcon=FlowUI.Box(panel,"Reward",new Vector2(-230,0),new Vector2(210,190),Color.clear);
   detail=Label(panel,"",26,new Vector2(135,0),new Vector2(480,150),Ink);
   confirm=Button(panel,"",new Vector2(195,-156),new Vector2(360,68),Confirm);confirmText=confirm.GetComponentInChildren<Text>();
   cancel=Button(panel,"취소",new Vector2(-195,-156),new Vector2(360,68),Cancel);ClubUISkin.Style(cancel,false);
   nickname=Instantiate(ui.username,panel);nickname.name="New nickname";nickname.onValueChanged=new InputField.OnChangeEvent();nickname.onEndEdit=new InputField.EndEditEvent();nickname.text="";nickname.characterLimit=10;nickname.contentType=InputField.ContentType.Standard;nickname.shouldHideMobileInput=false;FlowUI.Place((RectTransform)nickname.transform,new Vector2(0,73),new Vector2(760,84));nickname.textComponent.fontSize=32;nickname.gameObject.SetActive(false);
   modeButton=Button(layout,"결제 테스트 옵션",new Vector2(-320,-300),new Vector2(270,38),()=>{testsExpanded=!testsExpanded;testOptions.SetActive(testsExpanded);modeText.text=testsExpanded?"테스트 옵션 닫기":"결제 테스트 옵션";});ClubUISkin.Style(modeButton,false);modeText=modeButton.GetComponentInChildren<Text>();modeText.fontSize=20;
   testOptions=FlowUI.Box(layout,"Payment test choices",new Vector2(170,-300),new Vector2(600,38),Color.clear).gameObject;
   var modes=new[]{"Normal","Pending","Failed"};var labels=new[]{"정상","대기 후 완료","실패"};for(int i=0;i<3;i++){string value=modes[i];Button choice=null;choice=Button(testOptions.transform,labels[i],new Vector2((i-1)*170,0),new Vector2(160,38),()=>{testMode=value;foreach(var option in testOptions.GetComponentsInChildren<Button>())ClubUISkin.Style(option,option==choice);});ClubUISkin.Style(choice,i==0);choice.GetComponentInChildren<Text>().fontSize=20;}SetTests(false);

   supporterFrame=front.identity.gameObject.AddComponent<Outline>();supporterFrame.effectColor=Gold;supporterFrame.effectDistance=new Vector2(1,-1);supporterFrame.enabled=false;
   var badge=FlowUI.Box(front.identity.transform,"Supporter badge",new Vector2(110,-30),new Vector2(38,38),Color.clear);Icon(badge,true,.25f);supporterBadge=badge.gameObject;supporterBadge.SetActive(false);
   for(int i=0;i<particles.Length;i++){particles[i]=FlowUI.Box(layout,"Reward spark",Vector2.zero,new Vector2(13,22),i%3==0?Gold:i%3==1?Cream:new Color(.2f,.85f,.68f));particles[i].gameObject.SetActive(false);}
   Canvas.willRenderCanvases+=Fit;screen.SetActive(false);
   ui.payment.onClick.RemoveAllListeners();ui.payment.onClick.AddListener(Open);ui.payment.GetComponentInChildren<Text>().text="코인 · 서포터 팩";
   // Existing shop entry keeps the ad demo accessible while exposing the new catalog.
   ui.shop.GetComponentInChildren<Text>().text="코인 · 서포터 팩 / 광고 체험";
   visuals.Coin(front.shopBalance.transform.parent,new Vector2(-75,0),45);
   FlowUI.Place(front.shopBalance.rectTransform,new Vector2(25,0),new Vector2(160,55));
  }
  void Round(RectTransform r){ClubUISkin.Panel(r.GetComponent<Image>(),true);}
  void SetTests(bool show){modeButton.gameObject.SetActive(show);testsExpanded=false;testOptions.SetActive(false);modeText.text="결제 테스트 옵션";}
  void DialogLayout(bool rename){foreach(var particle in particles)particle.gameObject.SetActive(false);tabs.SetActive(false);detail.rectTransform.anchoredPosition=rename?new Vector2(0,-65):new Vector2(135,0);detail.rectTransform.sizeDelta=rename?new Vector2(800,100):new Vector2(480,150);rewardIcon.anchoredPosition=new Vector2(-230,0);SetTests(false);}
  Text Label(Transform p,string s,int font,Vector2 at,Vector2 size,Color c){var t=FlowUI.Label(p,ui,s,font,at,size);t.color=c;return t;}
  Button Button(Transform p,string s,Vector2 at,Vector2 size,UnityEngine.Events.UnityAction action){var b=FlowUI.Button(p,ui,s,at,size,action);ClubUISkin.Style(b,true);return b;}
  void Fit(){if(viewport!=null)layout.localScale=Vector3.one*Mathf.Min(viewport.rect.width/1400,viewport.rect.height/760);}
  void OnDestroy(){Canvas.willRenderCanvases-=Fit;}
  void Icon(Transform parent,bool supporter,float scale=1){var r=FlowUI.Box(parent,"Gold emblem",Vector2.zero,new Vector2(126,126)*scale,Gold);r.GetComponent<Image>().sprite=arena.circleSprite;
   var inner=FlowUI.Box(r,"Emblem center",Vector2.zero,new Vector2(105,105)*scale,supporter?Teal:new Color(1,.9f,.42f));inner.GetComponent<Image>().sprite=arena.circleSprite;
   Label(inner,supporter?"★":"C",Mathf.RoundToInt(65*scale),Vector2.zero,new Vector2(110,100)*scale,supporter?Cream:Ink);
   if(supporter){var ribbon=FlowUI.Box(r,"Club ribbon",new Vector2(0,-53)*scale,new Vector2(155,28)*scale,Teal);Label(ribbon,"SUPPORTER",Mathf.RoundToInt(14*scale),Vector2.zero,new Vector2(160,30)*scale,Cream);}
  }
  public void Open(){if(arena.InMatch||arena.network.Profile==null){ui.Notify("로비에서 로그인 후 이용해주세요.");return;}
   tabIndex=0;renameMode=wantRename=false;nickname.gameObject.SetActive(false);rewardIcon.gameObject.SetActive(true);tabs.SetActive(true);accountId=arena.network.Profile.id;generation++;busy=false;pending=false;requestId=null;selected=null;rewardAt=-100;
   ui.shopPanel.SetActive(false);screen.SetActive(true);screen.transform.SetAsLastSibling();catalog.SetActive(true);dialog.SetActive(false);SetTests(false);RefreshWallet();Load();
  }
  void RefreshWallet(){wallet.text=(arena.network.Profile?.coins??0).ToString("N0")+" C";front.Refresh();}
  void Load(){int g=generation;busy=true;notice.text="상품과 구매 내역을 확인하고 있어요…";
   arena.network.PaymentCatalog(r=>{if(g!=generation)return;busy=false;if(!string.IsNullOrEmpty(r.error)){notice.text=r.error+" · 닫은 뒤 다시 시도해주세요.";return;}
    products=r.products;BuildCards();if(wantRename){ShowRename();RefreshWallet();return;}notice.text=r.paymentReady?"게임 능력치는 그대로 · 보상은 계정에 보관돼요":"Firebase 연결 준비 중 · 구매는 대기 상태로 보관됩니다";
    if(r.orders!=null)foreach(var o in r.orders)if(o.state=="Pending"){selected=Array.Find(products,p=>p.id==o.productId);requestId=o.id;ShowResult(o);break;}RefreshWallet();});
  }
  public void OpenNickname(){Open();wantRename=true;}
  void BindShortcut(Text label,UnityEngine.Events.UnityAction action){var im=label.transform.parent.GetComponent<Image>();if(im!=null)im.raycastTarget=true;var b=label.transform.parent.GetComponent<Button>()??label.transform.parent.gameObject.AddComponent<Button>();b.onClick.AddListener(action);}
  void SwitchTab(int index){if(busy)return;tabIndex=index;renameMode=false;pending=false;requestId=null;rewardAt=-100;nickname.gameObject.SetActive(false);rewardIcon.gameObject.SetActive(true);dialog.SetActive(false);SetTests(false);tabs.SetActive(true);catalog.SetActive(true);notice.text="모든 상품의 보상은 계정에 보관돼요";BuildCards();}
  void BuildCards(){foreach(Transform c in catalog.transform){c.gameObject.SetActive(false);Destroy(c.gameObject);}if(products==null)return;
   for(int i=0;i<3;i++){ClubUISkin.Style(tabButtons[i],false);tabButtons[i].GetComponent<Image>().color=i==tabIndex?Color.white:new Color(1,1,1,0);tabButtons[i].GetComponentInChildren<Text>().color=Ink;tabButtons[i].GetComponentInChildren<Text>().fontStyle=i==tabIndex?FontStyle.Bold:FontStyle.Normal;tabButtons[i].GetComponent<RectTransform>().anchoredPosition=new Vector2((i-1)*305,i==tabIndex?3:0); }
   string[] ids=tabIndex==0?new[]{"coin_120","coin_300","coin_600","coin_1000"}:tabIndex==1?new[]{"club_supporter","starter_pack"}:new[]{"nickname_ticket"};
   for(int i=0;i<ids.Length;i++){var product=Array.Find(products,p=>p.id==ids[i]);if(product==null)continue;var p=product;bool coin=tabIndex==0;bool owned=p.id=="club_supporter"?arena.network.Profile.supporter:p.id=="starter_pack"&&arena.network.Profile.starterOwned;
    Vector2 at=coin?new Vector2(i%2==0?-315:315,i<2?107:-107):new Vector2(i==0?-315:315,0);Vector2 size=new Vector2(600,coin?198:412);
    var card=visuals.Box(catalog.transform,p.id,at,size,Color.white);ClubUISkin.Panel(card.GetComponent<Image>(),false);
    if(coin){var art=visuals.Box(card,"Coin display",new Vector2(-185,5),new Vector2(200,172),Color.clear);visuals.Art(art,p.id,.85f);
     Label(card,p.title,32,new Vector2(92,57),new Vector2(360,48),Ink);Label(card,p.description,22,new Vector2(92,10),new Vector2(345,48),Teal);
     var b=Button(card,p.price,new Vector2(92,-57),new Vector2(340,60),()=>Select(p));b.GetComponentInChildren<Text>().fontSize=29;
    }else{var stage=visuals.Box(card,"Featured product",new Vector2(0,54),new Vector2(530,195),Color.clear);visuals.Art(stage,p.id,1.22f);
     Label(card,p.id=="nickname_ticket"?"필요할 때 한 장씩":p.id=="starter_pack"?"우리 구단의 첫 영입 준비":"나만의 구단 스타일",18,new Vector2(0,176),new Vector2(500,32),Teal);
     Label(card,p.title,33,new Vector2(0,-67),new Vector2(540,48),Ink);Label(card,p.description,22,new Vector2(0,-112),new Vector2(550,46),Teal);
     var b=Button(card,owned?"보유 중 · 적용 완료":p.price+(p.consumable?"":" · 계정당 1회"),new Vector2(0,-166),new Vector2(530,64),()=>Select(p));b.interactable=!owned;
    }
   }
   if(tabIndex==2){var card=visuals.Box(catalog.transform,"My name tickets",new Vector2(315,0),new Vector2(600,412),Color.white);ClubUISkin.Panel(card.GetComponent<Image>(),false);Label(card,"내 닉네임 변경권",33,new Vector2(0,133),new Vector2(540,60),Ink);Label(card,(arena.network.Profile.nicknameTickets)+"장 보유",40,new Vector2(0,46),new Vector2(500,70),Teal);Label(card,"이름 저장에 성공하면 1장 사용돼요\n취소하거나 실패하면 그대로 보관돼요",23,new Vector2(0,-45),new Vector2(530,100),Ink);Button(card,"프로필에서 사용하기",new Vector2(0,-163),new Vector2(530,65),ShowRename);}
  }
  void ShowRename(){DialogLayout(true);renameMode=true;requestId=Guid.NewGuid().ToString("N");pending=false;rewardAt=-100;catalog.SetActive(false);dialog.SetActive(true);SetTests(false);rewardIcon.gameObject.SetActive(false);nickname.gameObject.SetActive(true);nickname.text=arena.network.Profile.name;title.text="새로운 이름으로 킥오프!";detail.text="변경권 "+arena.network.Profile.nicknameTickets+"장 보유 · 저장 시 1장 사용\n한글·영문·숫자·밑줄 2~10자";confirmText.text="이 이름으로 변경";confirm.interactable=arena.network.Profile.nicknameTickets>0;cancel.interactable=true;cancel.GetComponentInChildren<Text>().text="취소";notice.text="";}
  void Rename(){busy=true;confirm.interactable=cancel.interactable=false;int g=generation;arena.network.Rename(nickname.text,requestId,r=>{if(g!=generation)return;busy=false;confirm.interactable=cancel.interactable=true;if(!string.IsNullOrEmpty(r.error)){notice.text=r.error;return;}renameMode=false;nickname.gameObject.SetActive(false);title.text="새 이름이 저장됐어요!";detail.text=r.user.name+"\n닉네임 변경권 1장 사용 완료";rewardAt=Time.unscaledTime-10;confirmText.text="좋아요!";UISound.Play(true);RefreshWallet();});}
  void Select(ShopProduct p){if(busy)return;DialogLayout(false);renameMode=false;nickname.gameObject.SetActive(false);rewardIcon.gameObject.SetActive(true);selected=p;requestId=Guid.NewGuid().ToString("N");testMode="Normal";pending=false;rewardAt=-100;catalog.SetActive(false);dialog.SetActive(true);ClearIcon();visuals.Art(rewardIcon,p.id,1.2f);title.text=p.title;detail.text=p.price+" · 모의 결제\n"+p.description;confirmText.text="구매 확인";confirm.interactable=true;cancel.interactable=true;cancel.GetComponentInChildren<Text>().text="취소";SetTests(true);var choices=testOptions.GetComponentsInChildren<Button>(true);for(int i=0;i<choices.Length;i++)ClubUISkin.Style(choices[i],i==0);
   notice.text="";
  }
  void ClearIcon(){foreach(Transform c in rewardIcon){c.gameObject.SetActive(false);Destroy(c.gameObject);}}
  void Confirm(){if(busy)return;if(renameMode){Rename();return;}if(rewardAt>-100){Close();return;}if(pending){Poll();return;}Submit(testMode);}
  void Cancel(){if(busy)return;if(renameMode){SwitchTab(2);return;}if(pending||rewardAt>-100){Close();return;}Submit("Cancelled");}
  void Submit(string mode){busy=true;SetTests(false);confirm.interactable=cancel.interactable=false;title.text="결제 처리 중…";detail.text="안전하게 구매 내역을 저장하고 있어요";int g=generation;StartCoroutine(SendPurchase(mode,g));
  }
  IEnumerator SendPurchase(string mode,int g){yield return new WaitForSecondsRealtime(.65f);if(g!=generation)yield break;
   arena.network.PurchaseProduct(selected.id,requestId,mode,r=>{if(g!=generation)return;busy=false;confirm.interactable=cancel.interactable=true;
    if(!string.IsNullOrEmpty(r.error)){title.text="구매 확인이 필요해요";detail.text=r.error;confirmText.text="다시 확인";return;}ShowResult(r.order);});
  }
  void ShowResult(PaymentOrder o){DialogLayout(false);catalog.SetActive(false);dialog.SetActive(true);ClearIcon();visuals.Art(rewardIcon,o.productId,1.2f);pending=o.state=="Pending";pollAt=Time.unscaledTime+5;
   if(o.state=="Success"||o.state=="AlreadyOwned"){title.text=o.state=="Success"?"구단 선물이 도착했어요!":"이미 보유한 구단 선물";detail.text=o.productId.StartsWith("coin_")?"코인 "+o.coins+"개 지급 완료\n상점에서 새로운 동물을 만나보세요":o.productId=="starter_pack"?"코인 300개 + 동물 뽑기권 1장 지급 완료":o.productId=="nickname_ticket"?"닉네임 변경권 1장 지급 완료\n프로필을 눌러 사용할 수 있어요":"구단 서포터 배지 · 금색 이름표 적용 완료\n로비에서 확인해보세요";confirmText.text="좋아요!";rewardAt=Time.unscaledTime;UISound.Play(true);cancel.GetComponentInChildren<Text>().text="닫기";}
   else if(pending){title.text="결제 확인 중";detail.text="아직 보상이 지급되지 않았어요\n창을 닫아도 구매 내역은 보관됩니다";confirmText.text="상태 확인";cancel.GetComponentInChildren<Text>().text="나중에 확인";}
   else {title.text=o.state=="Cancelled"?"구매를 취소했어요":"결제에 실패했어요";detail.text="코인이나 보상은 지급되지 않았어요";confirmText.text="상점으로";rewardAt=Time.unscaledTime-10;cancel.GetComponentInChildren<Text>().text="닫기";}
   notice.text=o.synced?"구매 보상이 계정에 저장됐어요":pending?"서버 연결 상태에 따라 확인이 지연될 수 있어요":"구매 내역 저장 확인 중";RefreshWallet();
  }
  void Poll(){if(busy)return;busy=true;int g=generation;arena.network.PaymentStatus(r=>{if(g!=generation)return;busy=false;pollAt=Time.unscaledTime+5;if(!string.IsNullOrEmpty(r.error)){notice.text=r.error;return;}var order=Array.Find(r.orders??new PaymentOrder[0],o=>o.id==requestId);if(order!=null)ShowResult(order);});}
  void Close(){if(busy)return;generation++;screen.SetActive(false);front.Refresh();}
  void Update(){if(arena==null)return;if(!shortcutsBound&&Time.frameCount>4){shortcutsBound=true;BindShortcut(front.balance,Open);BindShortcut(front.shopBalance,Open);BindShortcut(front.identity,OpenNickname);}bool supporter=arena.network.Profile?.supporter==true;supporterBadge.SetActive(supporter);supporterFrame.enabled=supporter;if(!IsShowing)return;if(arena.InMatch||arena.network.Profile?.id!=accountId){generation++;screen.SetActive(false);return;}
   if(pending&&!busy&&Time.unscaledTime>=pollAt)Poll();float t=Time.unscaledTime-rewardAt;
   rewardIcon.localScale=Vector3.one*(t<1?1+Mathf.Sin(t*Mathf.PI)*.18f:1);rewardIcon.localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.unscaledTime*2)*3);
   for(int i=0;i<particles.Length;i++){bool active=t>=0&&t<2.2f;particles[i].gameObject.SetActive(active);if(!active)continue;float angle=i*2.39996f;particles[i].anchoredPosition=new Vector2(-230+Mathf.Cos(angle)*t*200,-35+Mathf.Sin(angle)*t*160-t*t*70);particles[i].localRotation=Quaternion.Euler(0,0,t*180+i*30);particles[i].localScale=Vector3.one*Mathf.Clamp01(2.2f-t);}
  }
 }
}


