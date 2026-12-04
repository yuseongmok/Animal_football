using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor {
 [InitializeOnLoad] public static class RudolphValidation {
  const string Key="RudolphValidation";static int step;static double next;
  static RudolphValidation(){EditorApplication.update+=Tick;}
  public static void Run(){ArenaSceneBuilder.BuildAll();RudolphAuthoring.Rules();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
  static void Check(bool ok,string s){if(!ok)throw new Exception("Rudolph runtime: "+s);}
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
   try{var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.Match==null)return;var f=a.GetComponent<ArenaFrontEnd>();var g=a.Match;AudioListener.volume=0;var sim=(ArenaSimulation)typeof(ArenaController).GetField("simulation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a);
    void Delay(double seconds){next=EditorApplication.timeSinceStartup+seconds;}void Capture(string name,int w=1400,int h=760){ArenaValidation.CaptureRuntime(a,name,w,h);}
    switch(step){case 0:Delay(3);break;
     case 1:f.OpenLobby();f.Select(12);Check(f.selection.Length==13,"13 choices");Delay(.3);break;
     case 2:Capture("Rudolph-Lobby");f.OpenShop();f.SelectStore(12);Check(f.shopStates.Length==13,"13 shop cards");Delay(.3);break;
     case 3:Capture("Rudolph-Shop");a.opponentAnimal=AnimalKind.Goat;a.StartMatch(ArenaMode.MotionLab);a.Match.kickoff=0;Delay(.2);break;
     case 4:g.players[0].x=400;g.players[0].y=380;g.players[0].fx=1;g.players[0].fy=0;g.players[1].x=590;g.players[1].y=380;g.ball.held="parked";Check(sim.Action(0,"skill"),"tree skill");Delay(.25);break;
     case 5:Capture("Rudolph-Tree-Fall");Delay(.35);break;
     case 6:Check(g.trees.Count==1&&g.players[1].stun>0,"tree impact stun");Capture("Rudolph-Tree-Land");Capture("Rudolph-Tree-Mobile",844,390);g.mode="teams";g.players.Add(new PlayerState{id="buddy",animal="cat",name="TEAMMATE",side=2,x=1100,y=600});g.players.Add(new PlayerState{id="enemy2",animal="penguin",name="ENEMY",side=3,x=1100,y=200});typeof(ArenaController).GetMethod("SpawnPlayers",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);g.players[1].x=1100;g.players[1].y=150;g.players[0].energy=100;g.players[0].mode="";Check(sim.Action(0,"ult"),"santa ultimate");Delay(.3);break;
     case 7:Capture("Rudolph-Cutin-PC");Capture("Rudolph-Cutin-Mobile",844,390);Delay(.7);break;
     case 8:Check(g.players[0].mode=="sleigh"&&g.players[2].rideBy==g.players[0].id,"forced passenger");Check(!sim.Action(2,"dash"),"passenger action locked");Capture("Rudolph-Sleigh");Capture("Rudolph-Sleigh-Mobile",844,390);Delay(4.2);break;
     case 9:Check(string.IsNullOrEmpty(g.players[2].rideBy),"passenger released");Debug.Log("RUDOLPH_PLAY_PASS: 13 choices, shop, tree impact, cutin, forced teammate ride and release");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
    }step++;
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
 }
}
