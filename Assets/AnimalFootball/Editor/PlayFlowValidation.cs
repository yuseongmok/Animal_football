using System;
using System.Reflection;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    public static class PlayFlowValidation
    {
        static void Call(object target,string method) => target.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,null);
        public static void Build()
        {
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            var arena=UnityEngine.Object.FindFirstObjectByType<ArenaController>();arena.ui.Bind(arena);
            var profile=new AccountProfile {id="qa",name="날쌘발",nicknameSet=true,coins=230,unlocked=new[]{"goat","penguin"}};
            typeof(ArenaNetwork).GetProperty("Profile").SetValue(arena.network,profile);
            var matching=arena.ui.GetComponent<MatchmakingUI>();Call(matching,"Start");
            var mobile=arena.ui.GetComponent<MobileCombatUI>();Call(mobile,"Start");
            var presentation=arena.gameObject.AddComponent<MatchPresentation>();Call(presentation,"Start");
            var front=arena.GetComponent<ArenaFrontEnd>();front.Show(FrontScreen.Lobby);
            if(arena.ui.online.transform.Find("Mode title").GetComponent<Text>().text!="빠른 매칭")throw new Exception("Missing primary quick-match action");
            if(front.home.transform.Find("친구와 1대1")==null||!front.home.transform.Find("친구와 1대1").gameObject.activeSelf)throw new Exception("Private duel inaccessible");
            ArenaValidation.CaptureRuntime(arena,"Flow-Lobby");
            var tutorial=arena.ui.GetComponent<OptionalTutorial>();
            tutorial.OpenPractice();ArenaValidation.CaptureRuntime(arena,"Tutorial-Choice");
            tutorial.Begin();front.home.SetActive(false);
            arena.Match.players[0].x+=120;Call(tutorial,"LateUpdate");tutorial.Next();
            if(tutorial.Step!=1)throw new Exception("Tutorial movement did not advance");
            arena.Match.players[0].bumpCharge=.5f;tutorial.ActionAccepted("bump_release");
            arena.Match.effects.Add(new EffectState{type="bump_hit",side=0});Call(tutorial,"LateUpdate");tutorial.Next();
            if(tutorial.Step!=2)throw new Exception("Tutorial charged contact did not advance");
            arena.Match.score[0]++;Call(tutorial,"LateUpdate");tutorial.Next();
            if(tutorial.Step!=3)throw new Exception("Tutorial goal did not advance");
            tutorial.ActionAccepted("skill");tutorial.Next();
            if(tutorial.Step!=4)throw new Exception("Tutorial skill did not advance");
            tutorial.ActionAccepted("ult");Call(tutorial,"LateUpdate");
            ArenaValidation.CaptureRuntime(arena,"Tutorial-Complete");
            Call(tutorial,"Cleanup");
            if(tutorial.Running)throw new Exception("Tutorial cleanup failed");
            Debug.Log("OPTIONAL_TUTORIAL_VALIDATION_PASS: movement, charged contact, goal, skill, ultimate, cleanup");
            arena.StartMatch(ArenaMode.Practice);front.home.SetActive(false);
            mobile.Apply(true);arena.ui.controlsHint.gameObject.SetActive(false);
            var small=((RectTransform)arena.ui.skill.transform).sizeDelta.x;
            if(small<100||small>140)throw new Exception("Compact touch targets outside expected bounds");
            mobile.Open();if(!arena.ui.BlocksInput)throw new Exception("Settings must block gameplay input");mobile.Close();
            if(arena.ui.ControlsOpen)throw new Exception("Settings leave controls blocked");
            ArenaValidation.CaptureRuntime(arena,"Flow-Compact-HUD");
            mobile.Apply(false);if(((RectTransform)arena.ui.skill.transform).sizeDelta.x!=125)throw new Exception("Desktop controls not restored");
            var m=arena.Match;m.mode="teams";m.phase="finished";m.score=new[]{1,3};
            m.players.Add(new PlayerState {side=2,name="하늘토끼",animal="rabbit"});m.players.Add(new PlayerState {side=3,name="회오리기린",animal="giraffe"});
            arena.ui.ShowResult(1,m.score,40,false);
            var results=arena.ui.GetComponent<RoundResults>();results.RefreshProgress(true);
            if(arena.ui.hud.activeSelf)throw new Exception("Match controls obscure results");
            typeof(RoundResults).GetField("began",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(results,Time.unscaledTime-2);
            Call(results,"LateUpdate");
            ArenaValidation.CaptureRuntime(arena,"Flow-Team-Result");
            m.mode="royale";m.score=new[]{1,3,0,2};m.conceded=new[]{2,0,3,1};
            m.ranking=new[]{new RankingEntry {side=1,rank=1,name=m.players[1].name,goals=3},new RankingEntry {side=3,rank=2,name=m.players[3].name,goals=2,conceded=1},new RankingEntry {side=0,rank=3,name=m.players[0].name,goals=1,conceded=2},new RankingEntry {side=2,rank=4,name=m.players[2].name,conceded=3}};
            arena.ui.ShowResult(1,m.score,40,false);typeof(RoundResults).GetField("began",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(results,Time.unscaledTime-2);Call(results,"LateUpdate");
            ArenaValidation.CaptureRuntime(arena,"Flow-Royale-Result");
            arena.ui.ShowLobby();Call(results,"LateUpdate");
            if(arena.ui.transform.Find("Result backdrop").gameObject.activeSelf)throw new Exception("Result backdrop obstructs lobby");
            Debug.Log("PLAY_FLOW_VALIDATION_PASS: direct-match entry, private duel, compact targets/restoration, input blocking, team/royale result cards, cleanup");
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);ArenaSceneBuilder.BuildWeb();
        }
    }
}
