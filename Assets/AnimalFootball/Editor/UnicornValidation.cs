using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor {
 [InitializeOnLoad] public static class UnicornValidation {
  const string Key="UnicornValidation";static int step;static double next;
  static UnicornValidation(){EditorApplication.update+=Tick;}
  public static void Run(){ArenaSceneBuilder.BuildAll();UnicornAuthoring.Rules();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
  static void Check(bool v,string s){if(!v)throw new Exception("Unicorn runtime: "+s);}
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
   try{var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.Match==null)return;var front=a.GetComponent<ArenaFrontEnd>();var g=a.Match;AudioListener.volume=0;var sim=(ArenaSimulation)typeof(ArenaController).GetField("simulation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a);
    void Delay(double t){next=EditorApplication.timeSinceStartup+t;}
    void Capture(string name,int w=1400,int h=760){ArenaValidation.CaptureRuntime(a,name,w,h);}
    switch(step){
     case 0:Delay(3);break;
     case 1:front.OpenLobby();front.Select(11);Check(front.selection.Length==AnimalInfo.Ids.Length,"twelve choices");Delay(.3);break;
     case 2:Capture("Unicorn-Lobby");front.OpenShop();front.SelectStore(11);Check(front.shopStates.Length==AnimalInfo.Ids.Length,"twelve shop cards");Delay(.3);break;
     case 3:Capture("Unicorn-Shop");a.opponentAnimal=AnimalKind.Goat;a.StartMatch(ArenaMode.MotionLab);a.Match.kickoff=0;Delay(.2);break;
     case 4:g.players[0].x=400;g.players[0].y=300;g.players[0].fx=1;g.players[0].fy=0;g.players[1].x=570;g.players[1].y=300;g.ball.held="parked";Check(sim.Action(0,"skill"),"star cast");Delay(.25);break;
     case 5:Capture("Unicorn-Star-Cast");Delay(.15);break;
     case 6:Check(g.players[1].grabbedBy!=null,"enemy held");Capture("Unicorn-Star-Capture");Capture("Unicorn-Star-Mobile",844,390);Delay(.65);break;
     case 7:Check(g.players[1].grabbedBy==null,"enemy ejected");Capture("Unicorn-Star-Release");g.players[0].x=350;g.players[0].y=400;g.players[0].fx=1;g.players[0].fy=0;g.players[0].mode="";g.players[0].energy=100;Check(sim.Action(0,"ult"),"ultimate");Delay(.3);break;
     case 8:Capture("Unicorn-Cutin-PC");Capture("Unicorn-Cutin-Mobile",844,390);Delay(.9);break;
     case 9:Check(g.rainbows.Count==1,"rainbow road");Capture("Unicorn-Rainbow");Capture("Unicorn-Rainbow-Mobile",844,390);Check(ArenaSimulation.OnRainbow(g,g.players[0]),"self buff");Delay(.4);break;
     case 10:Check(g.starMeteors.Count>0,"falling star");Capture("Unicorn-Meteors");Capture("Unicorn-Meteors-Mobile",844,390);Delay(.4);break;
     case 11:Capture("Unicorn-Meteor-Impact");Debug.Log("UNICORN_PLAY_PASS: twelve-character lobby/shop, star cast/capture/release, PC/mobile cutin, rainbow ground and buff");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
    }step++;
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
 }
}
