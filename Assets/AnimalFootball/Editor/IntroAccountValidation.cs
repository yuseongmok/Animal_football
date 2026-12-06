using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad] public static class IntroAccountValidation
    {
        const string Key="IntroAccountValidation";static int step;static double start,next;
        static IntroAccountValidation(){EditorApplication.update+=Tick;}
        public static void Run(){ArenaSceneBuilder.BuildAll();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void Require(bool ok,string text){if(!ok)throw new Exception(text);}
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            if(start==0)start=EditorApplication.timeSinceStartup;
            try{
                if(EditorApplication.timeSinceStartup-start>60)throw new Exception("Intro/account timeout step "+step);
                if(EditorApplication.timeSinceStartup<next)return;
                var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a==null)return;
                var f=a.GetComponent<ArenaFrontEnd>();var art=a.GetComponent<IntroArtwork>();var bridge=a.GetComponentInChildren<BrowserAccountBridge>();
                if(art==null||!art.Loaded||bridge==null)return;
                void Capture(string name,int w=1400,int h=760){a.ui.GetComponent<CanvasScaler>().matchWidthOrHeight=(float)w/h>=1400f/760?1:0;ArenaValidation.CaptureRuntime(a,name,w,h);}
                if(step==0){
                    AudioListener.volume=0;f.enabled=false;f.Show(FrontScreen.Opening);
                    var opening=(OpeningPresentation)typeof(ArenaFrontEnd).GetField("openingPresentation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f);
                    opening.Render(2.9f);Require(f.openingBall.gameObject.activeSelf&&f.openingBall.localScale.x>6,"Ball rush preserved");Capture("Intro-Ball-Rush");
                    opening.Render(3.15f);Require(!f.openingBall.gameObject.activeSelf&&f.logo.gameObject.activeSelf,"Impact/title transition preserved");Capture("Intro-Title-Impact");
                    opening.Render(5f);Capture("Intro-Illustration-PC");Capture("Intro-Illustration-Mobile",844,390);Capture("Intro-Illustration-Tablet",1024,768);
                    f.Show(FrontScreen.Account);f.account.GetComponent<CanvasGroup>().alpha=1;f.account.transform.localScale=Vector3.one;Capture("Login-Illustration-PC");Capture("Login-Illustration-Mobile",844,390);
                    a.network.serverOrigin="http://127.0.0.1:8789";
                    bridge.SubmitMobileAccount("{\"action\":\"login\",\"username\":\"missing-user-test\",\"password\":\"wrong-password\"}");step=1;next=EditorApplication.timeSinceStartup+.5;return;
                }
                if(step==1){
                    if(!a.ui.login.interactable)return;
                    Require(a.network.Profile==null,"Invalid login must fail");Require(!string.IsNullOrEmpty(a.ui.AuthStatus),"Login error exposed");
                    string user="mobile"+Guid.NewGuid().ToString("N").Substring(0,10);
                    bridge.SubmitMobileAccount("{\"action\":\"register\",\"username\":\""+user+"\",\"password\":\"password123\"}");step=2;return;
                }
                if(step==2){
                    if(!a.ui.login.interactable)return;
                    Require(a.network.Profile!=null,"Mobile bridge registration");Require(a.ui.password.text=="","Password cleared on success");
                    bridge.SubmitMobileAccount("{\"action\":\"nickname\",\"nickname\":\"모바일선수\"}");step=3;return;
                }
                if(step==3){
                    if(!a.network.Profile.nicknameSet)return;
                    Require(a.network.Profile.name=="모바일선수","Nickname submitted through bridge");
                    Require(f.Screen==FrontScreen.Lobby,"Successful name reaches lobby");
                    Debug.Log("INTRO_ACCOUNT_PASS: asynchronous illustration; PC/mobile/tablet captures; original ball impact; invalid login; native bridge registration/nickname via real HTTP");
                    SessionState.SetBool(Key,false);EditorApplication.Exit(0);
                }
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
