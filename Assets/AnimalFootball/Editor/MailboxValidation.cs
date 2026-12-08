using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor {
 [InitializeOnLoad] public static class MailboxValidation {
  const string Key="MailboxSkinValidation";static int step,before;static double next,start;static bool wait;static ApiResult reply;
  static MailboxValidation(){EditorApplication.update+=Tick;}
  public static void Run(){foreach(var name in new[]{"mail-gifts-v1","recruit-stage-v1"}){var path="Assets/AnimalFootball/Resources/Lobby/"+name+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);Check(texture.width<=512,"UI artwork exceeds display-size budget: "+name);}EditorSceneManager.OpenScene("Assets/AnimalFootball/Scenes/AnimalFootball.unity");SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
  static void Check(bool value,string text){if(!value)throw new Exception(text);}
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;if(start==0)start=EditorApplication.timeSinceStartup;
   try{if(EditorApplication.timeSinceStartup-start>100)throw new Exception("mail timeout "+step);if(wait||EditorApplication.timeSinceStartup<next)return;var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.GetComponent<LobbyLiveOps>()==null)return;var front=a.GetComponent<ArenaFrontEnd>();var mail=a.ui.GetComponentInChildren<MailboxPresentation>(true);if(mail==null)return;void Capture(string name,int w=1400,int h=760){ArenaValidation.CaptureRuntime(a,name,w,h);}void Done(ApiResult r){reply=r;wait=false;}
    switch(step){
     case 0:a.network.serverOrigin="http://127.0.0.1:8793";AudioListener.volume=0;wait=true;a.network.Login("mail"+Guid.NewGuid().ToString("N").Substring(0,9),"password123",true,Done);break;
     case 1:Check(reply.error==null,"login");a.network.Profile.nicknameSet=true;PlayerPrefs.SetInt("tutorial.offer.v1."+a.network.Profile.id,1);front.OpenLobby();a.GetComponent<LobbyLiveOps>().OpenMail();next=EditorApplication.timeSinceStartup+.6;break;
     case 2:var singleScroll=(UnityEngine.UI.ScrollRect)typeof(MailboxPresentation).GetField("scroll",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(mail);Check(!singleScroll.verticalScrollbar.handleRect.gameObject.activeSelf,"single mail hides scroll thumb");Capture("Mailbox-Illustrated-PC");Capture("Mailbox-Illustrated-Mobile",844,390);before=a.network.Profile.tickets;mail.Claim();mail.Claim();next=EditorApplication.timeSinceStartup+.9;break;
     case 3:Check(a.network.Profile.tickets==before+1,"exactly one ticket granted");Capture("Mailbox-Gift-Received-Mobile",844,390);var celebration=(GameObject)typeof(MailboxPresentation).GetField("celebration",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(mail);celebration.SetActive(false);mail.Claim();Check(a.network.Profile.tickets==before+1,"claimed mail cannot duplicate");var mocks=new MailItem[8];for(int i=0;i<mocks.Length;i++)mocks[i]=new MailItem{id="preview-"+i,title=i==2?"우리 구단에 도착한 특별한 응원 선물":"구단 선물 "+(i+1),description="함께 뛰는 선수들을 위한 구단의 응원입니다.",tickets=i%3+1,claimed=i%3==0};mail.Apply(new ApiResult{mail=mocks});next=EditorApplication.timeSinceStartup+.3;break;
     case 4:Capture("Mailbox-Multiple-Mobile",844,390);var scroller=(UnityEngine.UI.ScrollRect)typeof(MailboxPresentation).GetField("scroll",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(mail);Check(scroller.content.rect.height>scroller.viewport.rect.height,"multiple mail scroll");scroller.verticalNormalizedPosition=0;mail.Select("preview-7");next=EditorApplication.timeSinceStartup+.3;break;
     case 5:Capture("Mailbox-Scrolled-Mobile",844,390);mail.Apply(new ApiResult{mail=Array.Empty<MailItem>()});next=EditorApplication.timeSinceStartup+.3;break;
     case 6:Capture("Mailbox-Empty-Mobile",844,390);Check(!((UnityEngine.UI.Button)typeof(MailboxPresentation).GetField("claim",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(mail)).interactable,"empty claim disabled");mail.transform.parent.gameObject.SetActive(false);Capture("Lobby-Controls-PC");Capture("Lobby-Controls-Mobile",844,390);front.OpenShop();a.ui.GetComponent<CharacterDrawUI>().Open();next=EditorApplication.timeSinceStartup+.3;break;
     case 7:Capture("Draw-Polished-Idle-PC");Capture("Draw-Polished-Idle-Mobile",844,390);typeof(CharacterDrawUI).GetMethod("Act",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a.ui.GetComponent<CharacterDrawUI>(),null);next=EditorApplication.timeSinceStartup+1;break;
     case 8:var draw=a.ui.GetComponent<CharacterDrawUI>();draw.Render(1.65f);Capture("Draw-Polished-Opening");draw.Render(3.5f);Capture("Draw-Polished-Reveal");draw.Render(4.5f);Capture("Draw-Polished-Result-Mobile",844,390);typeof(CharacterDrawUI).GetMethod("Act",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(draw,null);next=EditorApplication.timeSinceStartup+.6;break;
     case 9:Check(!a.ui.GetComponent<CharacterDrawUI>().IsShowing,"draw acknowledgement returns to lobby");Check(a.network.Profile.tickets==before,"mail ticket spent once on draw");Debug.Log("MAILBOX_UI_PASS: real local claim, duplicate guard, empty state, eight rows and scroll; lobby/draw renders");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
    }step++;
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
 }
}



