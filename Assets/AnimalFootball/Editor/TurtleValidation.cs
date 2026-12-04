using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad] public static class TurtleValidation
    {
        const string Key="TurtleValidation";static double next;static int step;
        static TurtleValidation(){EditorApplication.update+=Tick;}
        public static void Run(){ArenaSceneBuilder.BuildAll();TurtleAuthoring.Rules();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        public static void RunExisting(){UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);TurtleAuthoring.Rules();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void Check(bool x,string message){if(!x)throw new Exception("Turtle runtime: "+message);}
        static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
            try{var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.Match==null)return;var f=a.GetComponent<ArenaFrontEnd>();var g=a.Match;AudioListener.volume=0;
                var sim=(ArenaSimulation)typeof(ArenaController).GetField("simulation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a);
                void Delay(double t){next=EditorApplication.timeSinceStartup+t;}
                void Present(){typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);a.ui.UpdateHud(g,a.scenePlayers);}
                switch(step){
                    case 0:Delay(3);break;
                    case 1:f.OpenLobby();f.Select(6);Check(a.selectedAnimal==AnimalKind.Turtle&&f.selection.Length==AnimalInfo.Ids.Length,"selection");Delay(.3);break;
                    case 2:ArenaValidation.CaptureRuntime(a,"Turtle-Lobby",1400,760);f.OpenShop();f.SelectStore(6);Check(f.shopStates.Length==AnimalInfo.Ids.Length&&f.shopName.text=="거북이","shop");Delay(.3);break;
                    case 3:ArenaValidation.CaptureRuntime(a,"Turtle-Shop",1400,760);a.opponentAnimal=AnimalKind.Goat;a.StartMatch(ArenaMode.MotionLab);a.Match.kickoff=0;Delay(.2);break;
                    case 4:g.players[0].x=550;g.players[0].y=380;g.players[0].fx=1;g.players[1].x=620;g.players[1].y=380;g.ball.x=550;g.ball.y=450;Check(sim.Action(0,"skill"),"hide");Delay(.3);break;
                    case 5:Check(g.players[0].mode=="hide"&&a.scenePlayers[0].GetComponent<TurtleView>().body.sprite.name=="turtle-shell","closed shell pose");ArenaValidation.CaptureRuntime(a,"Turtle-Hide",1400,760);for(int i=0;i<110;i++)sim.Tick(.02f);g.ball.vx=g.ball.vy=0;g.ball.x=700;g.ball.y=150;g.players[0].energy=100;Check(sim.Action(0,"ult"),"ultimate");Delay(.3);break;
                    case 6:Check(g.freeze>0&&a.ui.cutin.activeSelf,"cutin");ArenaValidation.CaptureRuntime(a,"Turtle-Cutin-PC",1400,760);ArenaValidation.CaptureRuntime(a,"Turtle-Cutin-Mobile",844,390);Delay(.85);break;
                    case 7:Check(g.shells.Count==1&&g.players[0].shellAway>0,"flying shell");Check(a.scenePlayers[0].GetComponent<TurtleView>().body.sprite.name=="turtle-bare","bare body");ArenaValidation.CaptureRuntime(a,"Turtle-Shell-Flight",1400,760);ArenaValidation.CaptureRuntime(a,"Turtle-Shell-Mobile",844,390);var s=g.shells[0];s.x=650;s.y=380;s.vx=1800;s.vy=0;g.players[1].x=740;g.players[1].y=380;g.players[1].knockGuard=0;g.players[1].ultGuard=0;s.hits.Clear();sim.Tick(.02f);Present();Check(g.players[1].tumble>.8f,"extended roll");sim.Tick(.04f);Present();ArenaValidation.CaptureRuntime(a,"Turtle-Impact",1400,760);s.x=1244;s.y=629;s.vx=600;s.vy=400;sim.Tick(.05f);Check(s.vx<0&&s.vy<0,"pinball corner");for(int i=0;i<175&&g.shells.Count>0;i++)sim.Tick(.02f);Delay(.1);break;
                    default:for(int i=0;i<100&&g.players[0].shellAway>0;i++)sim.Tick(.02f);Present();Check(g.shells.Count==0&&g.players[0].shellAway==0&&a.scenePlayers[0].GetComponent<TurtleView>().body.sprite.name=="turtle-idle","shell equipped again");ArenaValidation.CaptureRuntime(a,"Turtle-Returned",1400,760);Debug.Log("TURTLE_PLAY_PASS: seven-player catalog, lobby/shop, hide, cutin, bare body, corner bounce and re-equip");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
                }step++;
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
