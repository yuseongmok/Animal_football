using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor {
 [InitializeOnLoad] public static class DrawValidation {
  const string Key="DrawValidation";static int step;static double began,next;static ApiResult response;static bool waiting,festivalOpened;
  static DrawValidation(){EditorApplication.update+=Tick;}
  public static void Run(){ArenaSceneBuilder.BuildAll();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
  static void Check(bool ok,string s){if(!ok)throw new Exception("Draw runtime: "+s);}
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
   if(began==0)began=EditorApplication.timeSinceStartup;
   try{if(EditorApplication.timeSinceStartup-began>100)throw new Exception("Draw validation timeout step "+step);if(EditorApplication.timeSinceStartup<next||waiting)return;
    var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a==null||a.ui.GetComponent<CharacterDrawUI>()==null)return;var d=a.ui.GetComponent<CharacterDrawUI>();var f=a.GetComponent<ArenaFrontEnd>();
    void Wait(){waiting=true;response=null;}void Done(ApiResult r){response=r;waiting=false;}void Delay(double t){next=EditorApplication.timeSinceStartup+t;}
    void Act(){typeof(CharacterDrawUI).GetMethod("Act",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(d,null);}
    void Capture(string name,int w=1400,int h=760){ArenaValidation.CaptureRuntime(a,name,w,h);}
    switch(step){
     case 0:AudioListener.volume=0;a.network.serverOrigin="http://127.0.0.1:8789";Wait();a.network.Login("draw"+Guid.NewGuid().ToString("N").Substring(0,10),"password123",true,Done);break;
     case 1:Check(response.error==null&&response.user.unlocked.Length==0,"new account empty");Wait();a.network.SetNickname("새로운선수",Done);break;
     case 2:Check(response.error==null,"nickname saved");PlayerPrefs.SetInt("tutorial.offer.v1."+a.network.Profile.id,1);f.OpenLobby();Delay(.5);break;
     case 3:Check(d.IsShowing,"mandatory first draw shown");Capture("Draw-First-PC");Capture("Draw-First-Mobile",844,390);Act();Delay(1);break;
     case 4:Check(a.network.Profile.unlocked.Length==1&&a.network.Profile.pendingDraw!=null,"free draw saved");Check(a.network.Profile.coins==150,"free cost zero");d.Render(.8f);Capture("Draw-Charge");d.Render(1.6f);Capture("Draw-Capsule-Open");d.Render(1.85f);Capture("Draw-Jump");d.Render(2.48f);Capture("Draw-Landing");d.Render(3.1f);Capture("Draw-Reveal-PC");Capture("Draw-Reveal-Mobile",844,390);var receiptId=a.network.Profile.pendingDraw.id;var skipButton=(UnityEngine.UI.Button)typeof(CharacterDrawUI).GetField("skip",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(d);skipButton.onClick.Invoke();skipButton.onClick.Invoke();Check(a.network.Profile.pendingDraw.id==receiptId&&a.network.Profile.coins==150,"skip preserves result and cost");Capture("Draw-Final-PC");Capture("Draw-Final-Mobile",844,390);Act();Delay(.8);break;
     case 5:Check(!d.IsShowing&&string.IsNullOrEmpty(a.network.Profile.pendingDraw?.id),"ack returns lobby");Check(AnimalInfo.Ids[(int)a.selectedAnimal]==a.network.Profile.unlocked[0],"awarded animal selected");f.OpenShop();Delay(.3);break;
     case 6:
      var shop=f.store.GetComponent<ShopPresentation>();
      for(int i=0;i<AnimalInfo.Ids.Length;i++){shop.cards[i].GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Check(f.shopName.text==AnimalInfo.Names[i],"card selection "+i);}
      int missing=Array.FindIndex(AnimalInfo.Ids,id=>Array.IndexOf(a.network.Profile.unlocked,id)<0);f.SelectStore(missing);
      Capture("Shop-Polish-PC");Capture("Shop-Polish-Mobile",844,390);Capture("Shop-Polish-Tablet",1024,768);f.SelectStore(11);Capture("Shop-Polish-Long-Text",844,390);
      f.SelectStore(AnimalInfo.Index(a.network.Profile.unlocked[0]));Capture("Shop-Polish-Owned");f.purchase.onClick.Invoke();Check(f.Screen==FrontScreen.Lobby,"owned player selection returns lobby");
      f.OpenShop();shop.draw.onClick.Invoke();Check(d.IsShowing,"shop draw entry opens recruitment");Capture("Draw-Insufficient");Wait();a.network.StartDemo("payment",Done);break;
     case 7:Check(response.error==null,"demo start");string receipt=response.receipt;Wait();a.network.CompleteDemo(receipt,Done);break;
     case 8:Check(a.network.Profile.coins==450,"test funds");typeof(CharacterDrawUI).GetField("screen",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(d).AsGameObject().SetActive(false);d.Open();Capture("Draw-Paid-Ready");Act();Delay(1);break;
     case 9:Check(a.network.Profile.unlocked.Length==2&&a.network.Profile.coins==150,"paid draw debits once");d.Render(4.5f);Act();Delay(.5);break;
     case 10:Check(string.IsNullOrEmpty(a.network.Profile.pendingDraw?.id),"paid receipt acknowledged");f.OpenLobby();Delay(.3);break;
     case 11:
      if(!a.GetComponent<LobbyPresentation>().IconsLoaded)return;
      if(!festivalOpened){a.GetComponent<LobbyAmbience>().Render(2);Capture("Lobby-Polish-PC");Capture("Lobby-Polish-Mobile",844,390);Capture("Lobby-Polish-Tablet",1024,768);
       var nav=f.home.transform.Find("Stadium lobby");nav.Find("상점").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Check(f.Screen==FrontScreen.Shop,"lobby shop icon");f.OpenLobby();nav.Find("캐릭터").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Check(f.home.transform.Find("선수 선택").gameObject.activeSelf,"character icon");f.home.transform.Find("선수 선택").gameObject.SetActive(false);nav.Find("플레이").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Check(a.ui.GetComponent<MatchmakingUI>().IsSearching,"main match button starts search");a.ui.accountClose.onClick.Invoke();Check(!a.ui.GetComponent<MatchmakingUI>().IsSearching,"search cancellation");nav.Find("설정").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Check(f.settings.activeSelf,"settings icon");f.CloseSettings();nav.Find("친구와 1대1").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Check(a.ui.onlinePanel.activeSelf,"friends menu");a.ui.onlinePanel.SetActive(false);nav.Find("이벤트").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();Capture("LiveOps-Lobby");a.GetComponent<LobbyLiveOps>().OpenEvents();typeof(LobbyLiveOps).GetMethod("ShowSlide",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a.GetComponent<LobbyLiveOps>(),new object[]{0});festivalOpened=true;return;}
      var festival=a.ui.GetComponentInChildren<FestivalBanner>();if(festival==null||!festival.Loaded)return;
      festival.Render(1);Capture("Gift-Banner-PC");Capture("Gift-Banner-Mobile",844,390);festival.Render(2.2f);Capture("Gift-Banner-Motion");
      festival.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();Check(f.Screen==FrontScreen.Lobby,"gift CTA stays in lobby");Delay(.5);break;
     case 12:
      var mailbox=a.ui.GetComponentInChildren<MailboxPresentation>();var letters=new MailItem[8];for(int i=0;i<letters.Length;i++)letters[i]=new MailItem{id="preview-"+i,title=i==0?"신규 선수 환영 선물":"구단 이벤트 선물 "+i,description="선수님을 위한 구단의 선물이에요!",tickets=i%3+1,claimed=i==3};
      mailbox.Apply(new ApiResult{mail=letters});Capture("Mailbox-List-PC");Capture("Mailbox-List-Mobile",844,390);
      var list=mailbox.GetComponentInChildren<UnityEngine.UI.ScrollRect>();Check(list.content.rect.height>list.viewport.rect.height,"multiple mail list scrolls");list.verticalNormalizedPosition=0;mailbox.Select("preview-7");Capture("Mailbox-List-Scrolled");
      mailbox.Apply(new ApiResult{mail=Array.Empty<MailItem>()});Capture("Mailbox-Empty");
      mailbox.Apply(new ApiResult{mail=new[]{new MailItem{id="welcome-draw-ticket-v1",title="신규 보상",description="동물 뽑기와 새로운 선수들을 만나보세요!",tickets=1,claimed=false}}});list.verticalNormalizedPosition=1;
      Capture("LiveOps-Mail");a.GetComponent<LobbyLiveOps>().Claim();a.GetComponent<LobbyLiveOps>().Claim();Delay(.5);break;
     case 13:Check(a.network.Profile.tickets==1&&a.network.Profile.unreadMail==0,"mail ticket received once");Capture("Mailbox-Reward");Capture("LiveOps-Mail-Claimed");Capture("LiveOps-Mail-Mobile",844,390);f.OpenShop();Capture("Shop-Polish-Ticket");Check(f.store.GetComponent<ShopPresentation>().drawHint.text.Contains("뽑기권 1장"),"ticket price shown");d.Open();Capture("LiveOps-Ticket-Draw");Act();Delay(.8);break;
     case 14:Check(a.network.Profile.tickets==0&&a.network.Profile.coins==150&&a.network.Profile.pendingDraw.ticketUsed,"ticket draw no coin debit");d.Render(4.5f);Act();Delay(.5);break;
     case 15:
      var saved=a.network.Profile.unlocked;a.network.Profile.unlocked=(string[])AnimalInfo.Ids.Clone();f.OpenShop();Check(!f.store.GetComponent<ShopPresentation>().draw.interactable,"collection complete disables draw");Capture("Shop-Polish-Complete");a.network.Profile.unlocked=saved;f.Refresh();
      Debug.Log("SHOP_PRESENTATION_PASS: 13 card buttons, owned selection, draw CTA, ticket price, collection complete, PC/mobile/tablet captures");Check(string.IsNullOrEmpty(a.network.Profile.pendingDraw?.id),"ticket receipt acknowledged");Debug.Log("MAIL_PLAY_PASS: event banners, mail claim, badge and ticket draw verified via real HTTP");Debug.Log("DRAW_PLAY_PASS: real HTTP registration/nickname, mandatory free draw, PC/mobile reveal, selected reward, insufficient coins, paid300 draw and acknowledgement");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
    }step++;
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
  static GameObject AsGameObject(this object o)=>(GameObject)o;
 }
}





