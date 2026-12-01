using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    public static class IdentityIntroValidation
    {
        static void Call(object target,string method,params object[] args) => target.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,args);
        public static void Build(){Preview();ArenaSceneBuilder.BuildWeb();}
        public static void Preview()
        {
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            var arena=UnityEngine.Object.FindFirstObjectByType<ArenaController>();arena.ui.Bind(arena);
            var front=arena.GetComponent<ArenaFrontEnd>();front.Show(FrontScreen.Account);
            var intro=arena.ui.GetComponent<IdentityAndMatchIntro>();
            typeof(ArenaNetwork).GetProperty("Profile").SetValue(arena.network,new AccountProfile {id="qa",name="old",unlocked=new[]{"goat","penguin"}});
            Call(intro,"Update");
            var nameScreen=arena.ui.transform.Find("Choose nickname");
            if(!nameScreen.gameObject.activeSelf)throw new Exception("Missing nickname onboarding");
            ArenaValidation.CaptureRuntime(arena,"Nickname-Setup");
            nameScreen.gameObject.SetActive(false);
            foreach(string mode in new[]{"duel","teams","royale"}){
                int count=mode=="duel"?2:4;var roster=new PlayerState[count];
                for(int i=0;i<count;i++)roster[i]=new PlayerState {side=i,id="p"+i,name=new[]{"달리는염소","빙판위펭귄","하늘토끼","회오리기린"}[i],animal=AnimalInfo.Ids[i]};
                Call(intro,"Receive",new NetworkEnvelope {type="prepare",mode=mode,introSeconds=3.6f,roster=roster});
                typeof(IdentityAndMatchIntro).GetField("began",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(intro,Time.unscaledTime-1.5f);
                Call(intro,"AnimateIntro");
                var cover=arena.ui.transform.Find("Match versus introduction");
                for(int i=0;i<count;i++){
                    var card=cover.Find("Player introduction "+i);
                    if(card.Find("Chosen animal").GetComponent<Image>().sprite==null)throw new Exception("Missing roster artwork");
                    var name=card.Find("Nameplate").GetComponentInChildren<Text>().text;
                    int expected=mode=="teams"?new[]{0,2,1,3}[i]:i;
                    if(name!=roster[expected].name)throw new Exception("Wrong team/seat ordering");
                }
                intro.RenderIntro(.82f);ArenaValidation.CaptureRuntime(arena,"Match-Intro-"+mode);arena.ui.GetComponent<CanvasScaler>().matchWidthOrHeight=1;ArenaValidation.CaptureRuntime(arena,"Match-Intro-"+mode+"-Mobile",844,390);arena.ui.GetComponent<CanvasScaler>().matchWidthOrHeight=0;ArenaValidation.CaptureRuntime(arena,"Match-Intro-"+mode+"-PC",1920,1080);
                foreach(float t in new[]{.12f,.4f,1.3f,2.8f,4f}){intro.RenderIntro(t);ArenaValidation.CaptureRuntime(arena,"Match-"+mode+"-Frame-"+Mathf.RoundToInt(t*100));}

                Call(intro,"Receive",new NetworkEnvelope {type="start"});
                if(cover.gameObject.activeSelf)throw new Exception("Introduction obstructs match start");
            }
            typeof(ArenaNetwork).GetProperty("Profile").SetValue(arena.network,new AccountProfile{id="qa",name="나의 선수",nicknameSet=true});front.Show(FrontScreen.Lobby);intro.ShowPreview("teams");intro.RenderIntro(.82f);ArenaValidation.CaptureRuntime(arena,"Match-Preview-Teams");intro.ShowPreview("royale");intro.RenderIntro(.82f);ArenaValidation.CaptureRuntime(arena,"Match-Preview-Royale");intro.ClosePreview();if(arena.ui.transform.Find("Match versus introduction").gameObject.activeSelf)throw new Exception("Preview close failed");
            Debug.Log("IDENTITY_INTRO_VALIDATION_PASS: nickname onboarding, authenticated roster ordering, art, all three modes, hide on start");
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
        }
    }
}
