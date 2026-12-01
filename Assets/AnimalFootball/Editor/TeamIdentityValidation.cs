using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    public static class TeamIdentityValidation
    {
        static void Call(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,null);
        public static void Build()
        {
            foreach(string mode in new[]{"duel","teams","royale"}){
                EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
                var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();a.ui.Bind(a);
                var m=new ArenaSimulation(AnimalKind.Goat,AnimalKind.Penguin).State;m.mode=mode;
                m.players[0].name="달리는염소";m.players[1].name="빙판위펭귄";
                if(mode!="duel"){
                    m.players.Add(new PlayerState{side=2,animal="rabbit",name="토끼선수"});
                    m.players.Add(new PlayerState{side=3,animal="giraffe",name="긴닉네임열글자테스트"});
                }
                for(int i=0;i<m.players.Count;i++){m.players[i].x=i%2==0?530:870;m.players[i].y=i<2?270:490;}
                typeof(ArenaController).GetProperty("Match").SetValue(a,m);
                typeof(ArenaController).GetProperty("Mode").SetValue(a,ArenaMode.Online);
                typeof(ArenaController).GetProperty("LocalSide").SetValue(a,mode=="duel"?1:3);
                Call(a,"SpawnPlayers");for(int i=0;i<m.players.Count;i++)a.scenePlayers[i].Present(m.players[i],m,false);
                a.ui.ShowMatch(ArenaMode.Online);
                var front=a.GetComponent<ArenaFrontEnd>();front.opening.SetActive(false);front.home.SetActive(false);front.account.SetActive(false);front.store.SetActive(false);
                var view=a.gameObject.AddComponent<FourPlayerPresentation>();Call(view,"Start");Canvas.ForceUpdateCanvases();Call(view,"LateUpdate");
                var names=(Text[])typeof(FourPlayerPresentation).GetField("names",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(view);
                var goals=(SpriteRenderer[])typeof(FourPlayerPresentation).GetField("goals",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(view);
                for(int i=0;i<m.players.Count;i++){
                    if(!names[i].text.Contains(m.players[i].name))throw new Exception("Missing nickname");
                    if(names[i].color!=goals[mode=="teams"?i%2:i].color)throw new Exception("Nickname/goal color mismatch");
                }
                if(!names[a.LocalSide].text.StartsWith("나 · "))throw new Exception("Missing local identity");
                if(mode=="teams"&&(names[0].color!=names[2].color||names[1].color!=names[3].color||names[0].color==names[1].color))throw new Exception("Wrong teams");
                ArenaValidation.CaptureRuntime(a,"Team-Identity-"+mode);
            }
            Debug.Log("TEAM_IDENTITY_VALIDATION_PASS: duel/teams/royale names, local marker, matching goal colors");
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);ArenaSceneBuilder.BuildWeb();
        }
    }
}
