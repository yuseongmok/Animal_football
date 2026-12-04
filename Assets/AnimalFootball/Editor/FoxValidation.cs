using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor {
 [InitializeOnLoad] public static class FoxValidation {
  const string Key="FoxValidation";static int step;static double next;
  static FoxValidation(){EditorApplication.update+=Tick;}
  public static void Run(){ArenaSceneBuilder.BuildAll();FoxAuthoring.Rules();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
  static void Check(bool v,string s){if(!v)throw new Exception("Fox runtime: "+s);}
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
   try{var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.Match==null)return;var front=a.GetComponent<ArenaFrontEnd>();var g=a.Match;AudioListener.volume=0;var sim=(ArenaSimulation)typeof(ArenaController).GetField("simulation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a);
    void Delay(double t){next=EditorApplication.timeSinceStartup+t;}
    void Present(){typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);a.ui.UpdateHud(g,a.scenePlayers);}
    void Side(int side){typeof(ArenaController).GetProperty("LocalSide").SetValue(a,side);if(side<g.players.Count)Present();var fx=a.GetComponent<FoxTrickView>();if(fx!=null)typeof(FoxTrickView).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(fx,null);if(side<g.players.Count)typeof(FourPlayerPresentation).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a.GetComponent<FourPlayerPresentation>(),null);}
    void Capture(string name,int w=1400,int h=760){ArenaValidation.CaptureRuntime(a,name,w,h);}
    switch(step){
     case 0:Delay(3);break;
     case 1:front.OpenLobby();front.Select(9);Check(front.selection.Length==AnimalInfo.Ids.Length,"ten choices");Delay(.3);break;
     case 2:Capture("Fox-Lobby");front.OpenShop();front.SelectStore(9);Check(front.shopStates.Length==AnimalInfo.Ids.Length,"ten shop cards");Delay(.3);break;
     case 3:Capture("Fox-Shop");a.opponentAnimal=AnimalKind.Goat;a.StartMatch(ArenaMode.MotionLab);a.Match.kickoff=0;Delay(.2);break;
     case 4:g.players[0].x=500;g.players[0].y=200;g.players[0].fx=1;g.players[0].fy=0;g.players[1].x=1200;g.players[1].y=650;g.ball.x=1000;g.ball.y=650;Check(sim.Action(0,"skill"),"afterimage");Delay(.15);break;
     case 5:Check(g.players[0].stealth>0&&g.foxClones.Count==1,"stealth and clone");Capture("Fox-Afterimage-Ally");Side(1);Check(a.scenePlayers[0].transform.localScale==Vector3.zero,"opponent cannot see body/ring");Check(FoxView.Hidden(g,g.players[0],1),"enemy visibility");Capture("Fox-Afterimage-Enemy");Side(0);Check(a.scenePlayers[0].transform.localScale==Vector3.one,"caster sees translucent body");Delay(1.3);break;
     case 6:Check(g.players[0].stealth==0,"stealth expiry");g.players[0].energy=100;g.ball=new BallState();Check(sim.Action(0,"ult"),"ultimate");Delay(.3);break;
     case 7:Check(g.freeze>0&&a.ui.cutin.activeSelf,"cutin");Capture("Fox-Cutin-PC");Capture("Fox-Cutin-Mobile",844,390);Delay(.55);break;
     case 8:Check(g.foxTrick!=null&&g.foxTrick.mix>0,"shuffle");Capture("Fox-Shuffle");Delay(.9);break;
     case 9:Check(g.foxTrick!=null&&g.foxTrick.mix==0,"fake balls active");var fx=a.GetComponent<FoxTrickView>();var ring=(SpriteRenderer)typeof(FoxTrickView).GetField("realRing",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(fx);Side(0);Check(ring.enabled,"caster true marker");Capture("Fox-Balls-Ally");Side(1);Check(!ring.enabled,"enemy has no true marker");Capture("Fox-Balls-Enemy",844,390);g.mode="teams";Side(2);Check(ring.enabled,"teammate true marker");g.score=new int[4];g.mode="royale";Side(1);Check(!ring.enabled,"royale opponent has no marker");g.score=new int[2];g.mode="duel";Side(0);var b=g.foxTrick.fakes[0];g.players[1].x=b.x;g.players[1].y=b.y;g.players[1].knockGuard=g.players[1].ultGuard=0;sim.Tick(.02f);Present();Check(!b.active&&g.players[1].stun>0,"explosion stun");Delay(.05);break;
     case 10:Capture("Fox-Fake-Explosion");for(int i=0;i<350;i++)sim.Tick(.02f);Check(g.foxTrick==null,"expiry");Debug.Log("FOX_PLAY_PASS: lobby/shop, stealth viewpoints, clone, cutin PC/mobile, shuffle, ally/enemy/royale markers, explosion and expiry");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
    }step++;
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
 }
}
