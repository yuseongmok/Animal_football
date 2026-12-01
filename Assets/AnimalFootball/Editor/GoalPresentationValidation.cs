using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public static class GoalPresentationValidation
    {
        static void Call(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,null);
        public static void Build()
        {
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();a.ui.Bind(a);
            var four=a.gameObject.AddComponent<FourPlayerPresentation>();Call(four,"Start");
            var presentation=a.gameObject.AddComponent<MatchPresentation>();Call(presentation,"Start");
            a.StartMatch(ArenaMode.Practice);a.GetComponent<ArenaFrontEnd>().home.SetActive(false);
            a.GetComponent<ArenaFrontEnd>().opening.SetActive(false);a.GetComponent<ArenaFrontEnd>().account.SetActive(false);
            var m=a.Match;m.mode="teams";m.players.Add(new PlayerState{side=2,animal="rabbit",name="득점한토끼"});m.players.Add(new PlayerState{side=3,animal="giraffe",name="기린선수"});
            Call(a,"SpawnPlayers");m.goalToucher=2;m.lastScorer=2;m.lastGoal=1;m.goalId=1;m.score=new[]{1,0};m.goalDelay=1.6f;m.clock=1;
            Call(presentation,"LateUpdate");
            if(!MatchPresentation.GoalCaption(m).Contains("득점한토끼 득점!"))throw new Exception("Wrong teammate scorer");
            ArenaValidation.CaptureRuntime(a,"Goal-Team-Scorer");
            m.goalToucher=1;if(!MatchPresentation.GoalCaption(m).Contains("자책골"))throw new Exception("Own goal not identified");
            m.goalToucher=-1;if(MatchPresentation.GoalCaption(m).Contains("득점한토끼"))throw new Exception("Unknown scorer invented");
            m.mode="royale";m.score=new[]{0,0,1,0};m.conceded=new[]{0,0,0,1};m.goalToucher=2;m.lastGoal=3;m.goalId=2;
            Call(four,"LateUpdate");Call(presentation,"LateUpdate");
            ArenaValidation.CaptureRuntime(a,"Goal-Royale-NorthScorer");
            m.mode="teams";m.score=new[]{2,0};m.phase="finished";
            a.ui.ShowResult(0,m.score,80,false);
            var results=a.ui.GetComponent<RoundResults>();typeof(RoundResults).GetField("began",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(results,Time.unscaledTime-2);Call(results,"LateUpdate");
            ArenaValidation.CaptureRuntime(a,"Goal-Winning-Team-Result");
            var sim=new ArenaSimulation(AnimalKind.Goat,AnimalKind.Penguin);sim.State.ball.x=1295;sim.State.ball.y=380;sim.State.ball.vx=800;sim.State.ball.lastTouch=0;sim.Tick(1f/60);
            if(sim.State.goalId!=1||sim.State.goalToucher!=0||sim.State.lastGoal!=1)throw new Exception("Local scoring metadata missing");
            Debug.Log("GOAL_PRESENTATION_VALIDATION_PASS: teammate/own/unknown scorer, four goals, winning team, local metadata");
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);ArenaSceneBuilder.BuildWeb();
        }
    }
}
