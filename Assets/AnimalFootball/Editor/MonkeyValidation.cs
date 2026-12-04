using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad] public static class MonkeyValidation
    {
        const string Key="MonkeyValidation";static int step;static double next;
        static MonkeyValidation(){EditorApplication.update+=Tick;}
        public static void Run(){ArenaSceneBuilder.BuildAll();MonkeyAuthoring.Rules();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void Check(bool v,string message){if(!v)throw new Exception("Monkey runtime: "+message);}
        static void CheckMovement(ArenaController a,ArenaSimulation sim){
            var g=sim.State;var p=g.players[0];var view=a.scenePlayers[0].GetComponent<MonkeyView>();
            Check(view.poses.Length==6,"six registered poses");sim.Input(0,Vector2.right);bool down=false,up=false;
            for(int i=0;i<45;i++){sim.Tick(.02f);view.Present(p,g);
                if(!down&&view.body.sprite.name=="monkey-run-down"){down=true;ArenaValidation.CaptureRuntime(a,"Monkey-Run-Down",1400,760);}
                if(!up&&view.body.sprite.name=="monkey-run-up"){up=true;ArenaValidation.CaptureRuntime(a,"Monkey-Run-Up",1400,760);}
            }
            Check(down&&up,"alternating hop poses");var position=view.body.transform.localPosition;var rotation=view.body.transform.localRotation;var sprite=view.body.sprite;
            g.freeze=.2f;sim.Tick(.02f);view.Present(p,g);Check(position==view.body.transform.localPosition&&rotation==view.body.transform.localRotation&&sprite==view.body.sprite,"hop freezes during cutin");g.freeze=0;
            sim.Input(0,Vector2.zero);sim.Tick(.1f);view.Present(p,g);Check(view.body.sprite.name=="monkey-idle","idle after movement");
            Debug.Log("MONKEY_MOTION_PASS: six poses, alternating hop and cutin freeze");
        }
        static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
            try{var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.Match==null)return;var f=a.GetComponent<ArenaFrontEnd>();var g=a.Match;AudioListener.volume=0;var sim=(ArenaSimulation)typeof(ArenaController).GetField("simulation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a);
                void Delay(double t){next=EditorApplication.timeSinceStartup+t;}
                void Present(){typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);a.ui.UpdateHud(g,a.scenePlayers);}
                switch(step){
                    case 0:Delay(3);break;
                    case 1:f.OpenLobby();f.Select(8);Check(a.selectedAnimal==AnimalKind.Monkey&&f.selection.Length==AnimalInfo.Ids.Length,"nine choices");Delay(.3);break;
                    case 2:ArenaValidation.CaptureRuntime(a,"Monkey-Lobby",1400,760);f.OpenShop();f.SelectStore(8);Check(f.shopStates.Length==AnimalInfo.Ids.Length&&f.shopName.text=="원숭이","shop");Delay(.3);break;
                    case 3:ArenaValidation.CaptureRuntime(a,"Monkey-Shop",1400,760);a.opponentAnimal=AnimalKind.Goat;a.StartMatch(ArenaMode.MotionLab);a.Match.kickoff=0;Delay(.2);break;
                    case 4:CheckMovement(a,sim);g.players[0].x=500;g.players[0].y=380;g.players[0].fx=1;g.players[0].fy=0;g.players[1].x=1200;g.players[1].y=650;g.ball.x=1100;g.ball.y=650;Check(sim.Action(0,"skill"),"throw");Delay(.25);break;
                    case 5:Check(g.bananas.Count==1&&g.bananas[0].phase=="flight","flying peel");ArenaValidation.CaptureRuntime(a,"Monkey-Throw",1400,760);Delay(.45);break;
                    case 6:Check(g.bananas.Count==1&&g.bananas[0].phase=="trap","landed peel");ArenaValidation.CaptureRuntime(a,"Monkey-Trap",1400,760);var b=g.bananas[0];var q=g.players[1];q.x=b.x;q.y=b.y;q.vx=q.vy=q.stun=q.knockGuard=0;for(int i=0;i<20;i++)sim.Tick(.02f);Present();Check(g.bananas.Count==0&&q.stun>0,"trap activates");ArenaValidation.CaptureRuntime(a,"Monkey-Slip",1400,760);q.x=1296;q.y=79;q.vx=q.vy=q.stun=q.knockGuard=0;g.ball.held="parked";g.players[0].energy=100;Check(sim.Action(0,"ult"),"storm cast");Delay(.3);break;
                    case 7:Check(g.freeze>0&&a.ui.cutin.activeSelf,"cutin");ArenaValidation.CaptureRuntime(a,"Monkey-Cutin-PC",1400,760);ArenaValidation.CaptureRuntime(a,"Monkey-Cutin-Mobile",844,390);Delay(.65);break;
                    case 8:Check(g.players[0].mode=="banana_storm"&&g.bananas.Count>0,"storm animation");ArenaValidation.CaptureRuntime(a,"Monkey-Storm",1400,760);Delay(1.4);break;
                    case 9:Check(g.bananas.Count==12&&g.bananas.TrueForAll(v=>v.phase=="trap"),"twelve ground traps");ArenaValidation.CaptureRuntime(a,"Monkey-Field",1400,760);ArenaValidation.CaptureRuntime(a,"Monkey-Field-Mobile",844,390);for(int i=0;i<400;i++)sim.Tick(.02f);Present();Check(g.bananas.Count==0,"expiry");Debug.Log("MONKEY_PLAY_PASS: nine-character lobby/shop, throw, trap, slip, twelve-peel storm, expiry and PC/mobile cutin");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
                }step++;
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
