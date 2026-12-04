using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad] public static class TrexValidation
    {
        const string Key="TrexValidation";static int step;static double next;
        static TrexValidation(){EditorApplication.update+=Tick;}
        public static void Run(){ArenaSceneBuilder.BuildAll();TrexAuthoring.Rules();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void Check(bool value,string message){if(!value)throw new Exception("Trex runtime: "+message);}
        static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
            try{var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.Match==null)return;var f=a.GetComponent<ArenaFrontEnd>();var g=a.Match;AudioListener.volume=0;var sim=(ArenaSimulation)typeof(ArenaController).GetField("simulation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a);
                void Delay(double t){next=EditorApplication.timeSinceStartup+t;}
                void Present(){typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);a.ui.UpdateHud(g,a.scenePlayers);}
                switch(step){
                    case 0:Delay(3);break;
                    case 1:f.OpenLobby();f.Select(7);Check(a.selectedAnimal==AnimalKind.Trex&&f.selection.Length==AnimalInfo.Ids.Length,"eight choices");Delay(.3);break;
                    case 2:ArenaValidation.CaptureRuntime(a,"Trex-Lobby",1400,760);f.OpenShop();f.SelectStore(7);Check(f.shopStates.Length==AnimalInfo.Ids.Length&&f.shopName.text=="티라노","shop");Delay(.3);break;
                    case 3:ArenaValidation.CaptureRuntime(a,"Trex-Shop",1400,760);a.opponentAnimal=AnimalKind.Goat;a.StartMatch(ArenaMode.MotionLab);a.Match.kickoff=0;Delay(.2);break;
                    case 4:g.players[0].x=500;g.players[0].y=380;g.players[0].fx=1;g.players[0].fy=0;g.players[1].x=640;g.players[1].y=380;g.ball.x=700;g.ball.y=150;Check(sim.Action(0,"skill"),"lunge");Delay(.24);break;
                    case 5:Check(g.players[0].mode=="mawhold"&&a.scenePlayers[0].GetComponent<TrexView>().body.sprite.name=="trex-full","full belly");Check(a.scenePlayers[1].transform.localScale==Vector3.zero,"swallowed invisible");ArenaValidation.CaptureRuntime(a,"Trex-Swallow",1400,760);sim.Input(0,Vector2.right);Check(sim.Action(0,"skill"),"manual spit");sim.Tick(.04f);Present();Check(g.players[1].tumble>0&&a.scenePlayers[1].transform.localScale==Vector3.one,"spit reveals victim");ArenaValidation.CaptureRuntime(a,"Trex-Spit",1400,760);Delay(.9);break;
                    case 6:sim.Input(0,Vector2.zero);g.players[0].energy=100;g.players[1].x=g.players[0].x+90;g.players[1].y=g.players[0].y;g.players[1].vx=g.players[1].vy=g.players[1].stun=g.players[1].knockGuard=0;Check(sim.Action(0,"ult"),"ultimate");Delay(.3);break;
                    case 7:Check(g.freeze>0&&a.ui.cutin.activeSelf,"cutin freeze");ArenaValidation.CaptureRuntime(a,"Trex-Cutin-PC",1400,760);ArenaValidation.CaptureRuntime(a,"Trex-Cutin-Mobile",844,390);Delay(.85);break;
                    default:Present();Check(g.players[0].mode=="roar"&&a.scenePlayers[0].GetComponent<TrexView>().body.sprite.name=="trex-roar","roar pose");Check(g.players[1].stun>0,"roar stun");ArenaValidation.CaptureRuntime(a,"Trex-Roar",1400,760);ArenaValidation.CaptureRuntime(a,"Trex-Roar-Mobile",844,390);Debug.Log("TREX_PLAY_PASS: eight-character lobby/shop, swallow, spit, roar and PC/mobile cutin");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
                }step++;
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
