using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor {
 [InitializeOnLoad] public static class PaymentValidation {
  const string Key="ClubPaymentValidation";static int step;static double next,start;static ApiResult reply;static bool wait;
  static PaymentValidation(){EditorApplication.update+=Tick;}
  public static void Run(){EditorSceneManager.OpenScene("Assets/AnimalFootball/Scenes/AnimalFootball.unity");SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
  static void Check(bool value,string message){if(!value)throw new Exception(message);}
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
   if(start==0)start=EditorApplication.timeSinceStartup;
   try{if(EditorApplication.timeSinceStartup-start>100)throw new Exception("Payment validation timeout "+step);if(wait||EditorApplication.timeSinceStartup<next)return;
    var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();var p=a?.ui.GetComponent<ClubPurchaseUI>();if(p==null)return;var front=a.GetComponent<ArenaFrontEnd>();
    void Done(ApiResult r){reply=r;wait=false;}void Invoke(string method,params object[] args){typeof(ClubPurchaseUI).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(p,args);}void Capture(string s,int w=1400,int h=760){ArenaValidation.CaptureRuntime(a,s,w,h);}
    switch(step){
     case 0:a.network.serverOrigin="http://127.0.0.1:8793";AudioListener.volume=0;wait=true;a.network.Login("pay"+Guid.NewGuid().ToString("N").Substring(0,10),"password123",true,Done);break;
     case 1:Check(reply.error==null,"login");a.network.Profile.nicknameSet=true;a.network.Profile.unlocked=new[]{"goat"};PlayerPrefs.SetInt("tutorial.offer.v1."+a.network.Profile.id,1);front.OpenShop();p.Open();next=EditorApplication.timeSinceStartup+1;break;
     case 2:Capture("Payment-Catalog-PC");Capture("Payment-Catalog-Mobile",844,390);var products=(ShopProduct[])typeof(ClubPurchaseUI).GetField("products",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);Check(products?.Length==7,"catalog");Invoke("Select",Array.Find(products,x=>x.id=="coin_300"));next=EditorApplication.timeSinceStartup+.3;break;
     case 3:Capture("Payment-Confirm-Mobile",844,390);var toggle=(UnityEngine.UI.Button)typeof(ClubPurchaseUI).GetField("modeButton",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);var options=(GameObject)typeof(ClubPurchaseUI).GetField("testOptions",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);Check(!options.activeSelf,"test options start folded");toggle.onClick.Invoke();Check(options.activeSelf,"test options expand");Capture("Payment-Test-Options-Mobile",844,390);Invoke("Confirm");Check(!options.activeSelf,"test options hidden on submit");next=EditorApplication.timeSinceStartup+1.2;break;
     case 4:Check(a.network.Profile.coins==450,"coin grant");Capture("Payment-Reward-PC");Invoke("Close");p.Open();next=EditorApplication.timeSinceStartup+.5;break;
     case 5:var list=(ShopProduct[])typeof(ClubPurchaseUI).GetField("products",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);Invoke("SwitchTab",1);Capture("Payment-Packages-Mobile",844,390);Invoke("SwitchTab",2);Capture("Payment-Items-Mobile",844,390);Invoke("SwitchTab",1);Invoke("Select",Array.Find(list,x=>x.id=="club_supporter"));Invoke("Confirm");next=EditorApplication.timeSinceStartup+1.2;break;
     case 6:Check(a.network.Profile.supporter,"supporter");Capture("Payment-Supporter-Mobile",844,390);Invoke("Close");front.OpenShop();next=EditorApplication.timeSinceStartup+1.5;break;
     case 7:Capture("Shop-Coin-Fix-PC");Capture("Shop-Coin-Fix-Mobile",844,390);p.Open();next=EditorApplication.timeSinceStartup+.5;break;
     case 8:var all=(ShopProduct[])typeof(ClubPurchaseUI).GetField("products",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);Invoke("Select",Array.Find(all,x=>x.id=="starter_pack"));Invoke("Confirm");next=EditorApplication.timeSinceStartup+1;break;
     case 9:Check(a.network.Profile.starterOwned&&a.network.Profile.coins==750&&a.network.Profile.tickets==1,"starter grant");Invoke("Close");p.Open();next=EditorApplication.timeSinceStartup+.5;break;
     case 10:var items=(ShopProduct[])typeof(ClubPurchaseUI).GetField("products",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);Invoke("Select",Array.Find(items,x=>x.id=="nickname_ticket"));Invoke("Confirm");next=EditorApplication.timeSinceStartup+1;break;
     case 11:Check(a.network.Profile.nicknameTickets==1,"name ticket grant");Invoke("ShowRename");var input=(UnityEngine.UI.InputField)typeof(ClubPurchaseUI).GetField("nickname",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(p);input.text="구단새이름";Capture("Payment-Rename-Mobile",844,390);Invoke("Confirm");next=EditorApplication.timeSinceStartup+1;break;
     case 12:Check(a.network.Profile.nicknameTickets==0&&a.network.Profile.name=="구단새이름","name ticket use");Invoke("Close");front.OpenLobby();next=EditorApplication.timeSinceStartup+2;break;
     case 13:Capture("Lobby-Refined-PC");Capture("Lobby-Refined-Mobile",844,390);var lobby=a.GetComponent<StadiumLobby>();var picker=(GameObject)typeof(StadiumLobby).GetField("picker",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(lobby);a.network.Profile.unlocked=(string[])AnimalInfo.Ids.Clone();picker.SetActive(true);a.GetComponent<RosterPicker>().OpenPreview(0);next=EditorApplication.timeSinceStartup+.3;break;
     case 14:Capture("Roster-Refined-PC");Capture("Roster-Refined-Mobile",844,390);var roster=a.GetComponent<RosterPicker>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;var scroller=(UnityEngine.UI.ScrollRect)typeof(RosterPicker).GetField("scroll",flags).GetValue(roster);Check(scroller.content.rect.height>scroller.viewport.rect.height,"roster scroll range");scroller.verticalNormalizedPosition=0;roster.Preview(12);next=EditorApplication.timeSinceStartup+.3;break;
     case 15:var rosterLast=a.GetComponent<RosterPicker>();Capture("Roster-Last-Player-Mobile",844,390);var action=(UnityEngine.UI.Button)typeof(RosterPicker).GetField("choose",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(rosterLast);action.onClick.Invoke();Check(a.selectedAnimal==AnimalKind.Rudolph,"owned player selected");a.network.Profile.unlocked=new[]{"goat","penguin"};front.OpenLobby();var ownedPicker=(GameObject)typeof(StadiumLobby).GetField("picker",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a.GetComponent<StadiumLobby>());ownedPicker.SetActive(true);rosterLast.OpenPreview(0);next=EditorApplication.timeSinceStartup+.3;break;
     case 16:Capture("Roster-Owned-PC");Capture("Roster-Owned-Mobile",844,390);var ownedRoster=a.GetComponent<RosterPicker>();var cardImages=(UnityEngine.UI.Image[])typeof(RosterPicker).GetField("cards",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(ownedRoster);Check(Array.FindAll(cardImages,x=>x.gameObject.activeSelf).Length==2,"only owned cards shown");var ownedScroll=(UnityEngine.UI.ScrollRect)typeof(RosterPicker).GetField("scroll",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(ownedRoster);Check(!ownedScroll.verticalScrollbar.gameObject.activeSelf,"small collection hides scrollbar");a.network.Profile.unlocked=new string[0];ownedRoster.Refresh();Check(Array.FindAll(cardImages,x=>x.gameObject.activeSelf).Length==0,"empty collection has no cards");a.network.Profile.unlocked=new[]{"goat","penguin"};front.Select(0);front.OpenShop();a.ui.GetComponent<CharacterDrawUI>().Open();next=EditorApplication.timeSinceStartup+.5;break;
     case 17:Capture("Capsule-Illustrated-Mobile",844,390);typeof(CharacterDrawUI).GetMethod("Act",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a.ui.GetComponent<CharacterDrawUI>(),null);next=EditorApplication.timeSinceStartup+1;break;
     case 18:var draw=a.ui.GetComponent<CharacterDrawUI>();draw.Render(1.65f);Capture("Capsule-Illustrated-Opening");draw.Render(3.5f);Capture("Capsule-Illustrated-Reveal");Debug.Log("PAYMENT_UI_PASS: catalog mobile/PC, confirmation, real local HTTP grants, coin300, supporter reward");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
    }step++;
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
 }
}




