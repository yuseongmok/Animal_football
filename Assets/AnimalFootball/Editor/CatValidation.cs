using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor {
 [InitializeOnLoad] public static class CatValidation {
  const string Key="CatValidation";static int step;static double next;
  static CatValidation(){EditorApplication.update+=Tick;}
  public static void Run(){ArenaSceneBuilder.BuildAll();CatAuthoring.Rules();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
  static void Check(bool v,string s){if(!v)throw new Exception("Cat runtime: "+s);}
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
   try{var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.Match==null)return;var front=a.GetComponent<ArenaFrontEnd>();var g=a.Match;AudioListener.volume=0;var sim=(ArenaSimulation)typeof(ArenaController).GetField("simulation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a);
    void Delay(double t){next=EditorApplication.timeSinceStartup+t;}
    void Present(){typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);a.ui.UpdateHud(g,a.scenePlayers);}
    void Capture(string name,int w=1400,int h=760){ArenaValidation.CaptureRuntime(a,name,w,h);}
    switch(step){
     case 0:Delay(3);break;
     case 1:front.OpenLobby();front.Select(10);Check(front.selection.Length==AnimalInfo.Ids.Length,"eleven choices");Delay(.3);break;
     case 2:Capture("Cat-Lobby");front.OpenShop();front.SelectStore(10);Check(front.shopStates.Length==AnimalInfo.Ids.Length,"eleven shop cards");Delay(.3);break;
     case 3:Capture("Cat-Shop");a.opponentAnimal=AnimalKind.Goat;a.StartMatch(ArenaMode.MotionLab);a.Match.kickoff=0;Delay(.2);break;
     case 4:g.players[0].x=500;g.players[0].y=260;g.players[0].fx=1;g.players[0].fy=0;g.players[1].x=300;g.players[1].y=260;g.ball.held="parked";Check(sim.Action(0,"skill")&&g.players[0].fx<0,"auto target behind");Delay(.11);break;
     case 5:Check(g.players[0].mode=="cat_hunt","pounce pose");Capture("Cat-Hunt-Pounce");Delay(.2);break;
     case 6:Check(g.players[1].stun>0&&g.players[1].vx==0,"root hit");Capture("Cat-Hunt-Hit");Delay(.8);break;
     case 7:g.players[0].x=430;g.players[0].y=260;g.players[0].fx=1;g.players[0].fy=0;g.players[0].mode="";g.players[0].energy=100;g.players[1].x=650;g.players[1].y=260;g.players[1].stun=g.players[1].knockGuard=g.players[1].ultGuard=0;Check(sim.Action(0,"ult"),"ultimate");Delay(.3);break;
     case 8:Check(g.freeze>0&&a.ui.cutin.activeSelf,"shared cutin");Capture("Cat-Cutin-PC");Capture("Cat-Cutin-Mobile",844,390);Delay(.9);break;
     case 9:Check(g.players[1].stun>0&&Mathf.Abs(g.players[1].x-650)<1,"continuous stationary stun");Check(g.catPaws.Count>0,"paw projectiles");Capture("Cat-Punch-Combo");Capture("Cat-Punch-Mobile",844,390);Delay(1.17);break;
     case 10:Check(g.players[0].catFinal,"large finishing swing");Capture("Cat-Finisher");Delay(.35);break;
     case 11:Check(g.players[1].x>680&&g.players[1].tumble>0,"finisher launches and rolls");Capture("Cat-Finisher-Hit");Delay(.8);break;
     case 12:Check(g.catPaws.Count==0,"pool hides expired projectiles");g.players[0].mode="";g.players[0].x=430;g.players[0].y=260;g.players[0].fx=1;g.players[0].fy=0;g.players[0].energy=100;g.players[1].x=1250;g.players[1].y=650;g.players[1].vx=g.players[1].vy=0;g.ball=new BallState{x=700,y=260,vx=-300};Check(sim.Action(0,"ult"),"defensive volley");Delay(1.2);break;
     case 13:Check(g.ball.vx>0&&g.ball.lastTouch==0,"incoming ball deflected");Capture("Cat-Ball-Defense");Debug.Log("CAT_PLAY_PASS: eleven-character lobby/shop, nearest hunt, rooted hit, PC/mobile cutin, stationary combo, finisher roll, expiry and ball defense");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
    }step++;
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
 }
}
