using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    public static class RoundFlowValidation
    {
        static void Call(object o,string method)=>o.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(o,null);
        static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
        public static void Build(){Preview();ArenaSceneBuilder.BuildWeb();}
        public static void Preview()
        {
            var sim=new ArenaSimulation(AnimalKind.Goat,AnimalKind.Penguin);var s=sim.State;s.kickoff=3;sim.Input(0,Vector2.right);float x=s.players[0].x;s.players[0].energy=100;
            for(int i=0;i<149;i++){sim.Tick(.02f);Check(s.players[0].x==x&&s.remaining==120&&!sim.Action(0,"ult"),"kickoff must freeze gameplay");}
            while(s.kickoff>0)sim.Tick(.02f);sim.Tick(.02f);Check(s.players[0].x>x,"kickoff resumes");
            foreach(int side in new[]{0,1}){s.ball.x=side==0?85:1315;s.ball.y=380;s.ball.vx=side==0?-600:600;sim.Tick(.02f);Check(s.goalDelay>0,"goal event");while(s.goalDelay>0)sim.Tick(.02f);Check(s.kickoff==3&&s.ball.x==700&&s.ball.y==380&&s.players[0].x==530,"reset before countdown");while(s.kickoff>0)sim.Tick(.02f);}
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();a.ui.Bind(a);
            var presentation=a.gameObject.AddComponent<MatchPresentation>();Call(presentation,"Start");
            a.StartMatch(ArenaMode.Practice);var f=a.GetComponent<ArenaFrontEnd>();f.opening.SetActive(false);f.account.SetActive(false);f.home.SetActive(false);
            var kickoff=a.gameObject.AddComponent<KickoffPresentation>();kickoff.Build(a);Check(a.Match.kickoff==3,"initial controller kickoff");
            foreach(float time in new[]{2.85f,1.85f,.85f}){kickoff.RenderCountdown(time);ArenaValidation.CaptureRuntime(a,"Kickoff-"+Mathf.CeilToInt(time));}
            a.ui.hud.transform.Find("Center kickoff countdown").gameObject.SetActive(false);
            foreach(int side in new[]{0,1,2,3}){kickoff.Burst(side,FourPlayerPresentation.SeatColor(side));kickoff.RenderFireworks(.5f);ArenaValidation.CaptureRuntime(a,"Goal-Fireworks-"+side);}
            kickoff.RenderFireworks(2);
            var m=a.Match;m.kickoff=0;m.phase="finished";m.score=new[]{3,1};
            foreach(int winner in new[]{0,1,-1}){m.score=winner==0?new[]{3,1}:winner==1?new[]{1,3}:new[]{2,2};a.ui.ShowResult(winner,m.score,80,false);a.ui.GetComponent<RoundResults>().Render(1.2f);ArenaValidation.CaptureRuntime(a,"Result-"+(winner==0?"Victory":winner==1?"Defeat":"Draw"));}
            m.mode="teams";m.score=new[]{3,1};m.players.Add(new PlayerState{side=2,name="번개토끼",animal="rabbit"});m.players.Add(new PlayerState{side=3,name="회오리기린",animal="giraffe"});a.ui.ShowResult(0,m.score,80,false);a.ui.GetComponent<RoundResults>().Render(1.2f);a.ui.GetComponent<CanvasScaler>().matchWidthOrHeight=1;ArenaValidation.CaptureRuntime(a,"Result-Team-Mobile",844,390);
            m.mode="royale";m.score=new[]{1,3,0,2};m.ranking=new[]{new RankingEntry{side=1,rank=1,goals=3},new RankingEntry{side=3,rank=2,goals=2},new RankingEntry{side=0,rank=3,goals=1},new RankingEntry{side=2,rank=4}};a.ui.ShowResult(1,m.score,40,false);a.ui.GetComponent<RoundResults>().Render(1.2f);a.ui.GetComponent<CanvasScaler>().matchWidthOrHeight=0;ArenaValidation.CaptureRuntime(a,"Result-Royale");
            Debug.Log("ROUND_FLOW_PASS: kickoff freeze/resume, goal reset, four goal effects, win/loss/draw/team/royale results");EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
        }
    }
}

