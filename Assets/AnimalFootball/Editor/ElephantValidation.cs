using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad]
    public static class ElephantValidation
    {
        const string Key="ElephantValidation";static double next;static int step;
        static ElephantValidation(){EditorApplication.update+=Tick;}
        public static void Run(){ArenaSceneBuilder.BuildAll();ElephantAuthoring.Rules();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        public static void RunArt(){ElephantAuthoring.ImportArt();RunRework();}
        public static void RunRework(){UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);ElephantAuthoring.Rules();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void Check(bool ok,string message){if(!ok)throw new Exception("Elephant runtime: "+message);}
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
            try{
                var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.Match==null)return;
                AudioListener.volume=0;var f=a.GetComponent<ArenaFrontEnd>();var g=a.Match;
                var sim=(ArenaSimulation)typeof(ArenaController).GetField("simulation",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(a);
                void Delay(double seconds){next=EditorApplication.timeSinceStartup+seconds;}
                switch(step){
                    case 0:Delay(3);break;
                    case 1:f.OpenLobby();f.Select(5);Check(a.selectedAnimal==AnimalKind.Elephant&&f.selection.Length==AnimalInfo.Ids.Length,"six selectable animals");Delay(.35);break;
                    case 2:ArenaValidation.CaptureRuntime(a,"Elephant-Lobby",1400,760);f.OpenShop();f.SelectStore(5);Check(f.shopName.text=="코끼리"&&f.shopStates.Length==AnimalInfo.Ids.Length,"shop");Delay(.35);break;
                    case 3:ArenaValidation.CaptureRuntime(a,"Elephant-Shop",1400,760);a.opponentAnimal=AnimalKind.Goat;a.StartMatch(ArenaMode.MotionLab);a.Match.kickoff=0;Delay(.2);break;
                    case 4:
                        var visual=a.scenePlayers[0].GetComponent<ElephantView>();
                        Check(visual.body.sharedMaterial.shader.name=="AnimalFootball/ElephantSway"&&visual.body.sharedMaterial.shader.isSupported,"sway shader supported");
                        sim.Input(0,Vector2.right);
                        for(int n=0;n<16;n++){sim.Tick(.02f);visual.Present(g.players[0],g);}
                        var strideScale=visual.body.transform.localScale;
                        typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);
                        ArenaValidation.CaptureRuntime(a,"Elephant-Baby-Run",1400,760);
                        for(int n=0;n<8;n++){sim.Tick(.02f);visual.Present(g.players[0],g);}
                        Check(Vector3.Distance(strideScale,visual.body.transform.localScale)>.001f,"running body motion");
                        var frozenScale=visual.body.transform.localScale;g.freeze=.1f;visual.Present(g.players[0],g);
                        Check(visual.body.transform.localScale==frozenScale,"cutin freezes locomotion");g.freeze=0;
                        sim.Input(0,Vector2.zero);g.players[0].runSpeed=0;
                        var p=g.players[0];var q=g.players[1];p.x=600;p.y=400;p.fx=1;p.fy=0;q.x=750;q.y=400;g.ball.x=850;g.ball.y=180;
                        Check(sim.Action(0,"skill"),"grab accepted");Delay(.4);break;
                    case 5:Check(g.players[1].grabbedBy==g.players[0].id&&g.players[1].lift>0,"opponent lifted");Check(a.scenePlayers[0].GetComponent<ElephantView>().body.sprite.name=="elephant-grab","grab artwork");sim.Input(0,Vector2.left);for(int n=0;n<10;n++)sim.Tick(.02f);sim.Input(0,Vector2.zero);typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);a.ui.UpdateHud(g,a.scenePlayers);ArenaValidation.CaptureRuntime(a,"Elephant-Rework-Hold",1400,760);Delay(.65);break;
                    case 6:Check(string.IsNullOrEmpty(g.players[1].grabbedBy)&&g.players[1].stun>0,"throw release");ArenaValidation.CaptureRuntime(a,"Elephant-Rework-Throw",1400,760);Delay(.3);break;
                    case 7:
                        var target=g.players[1];target.thrownTime=target.lift=0;target.stun=target.knockGuard=target.tumble=target.vx=target.vy=0;target.x=850;target.y=400;g.players[0].energy=100;
                        Check(sim.Action(0,"ult"),"ultimate");Delay(.3);break;
                    case 8:Check(g.freeze>0&&a.ui.cutin.activeSelf,"live cutin");ArenaValidation.CaptureRuntime(a,"Elephant-Cutin-PC",1400,760);ArenaValidation.CaptureRuntime(a,"Elephant-Cutin-Mobile",844,390);Delay(.85);break;
                    case 9:
                        Check(g.players[0].mode=="eleaim"&&g.players[0].lift>90,"airborne");
                        sim.Input(0,Vector2.right);for(int n=0;n<17;n++)sim.Tick(.02f);sim.Input(0,Vector2.zero);typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);
                        ArenaValidation.CaptureRuntime(a,"Elephant-Rework-Aim",1400,760);Check(sim.Action(0,"ult"),"landing confirmed");Delay(.20);break;
                    case 10:
                        Check(g.players[0].mode=="eledive","seated descent");
                        ArenaValidation.CaptureRuntime(a,"Elephant-Butt-Drop",1400,760);Delay(0);break;
                    default:
                        for(int n=0;n<25&&g.players[0].mode=="eledive";n++)sim.Tick(.02f);
                        typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);
                        Check(g.players[1].stun>0&&g.players[0].mode=="elerecover","slam hits");Check(a.scenePlayers[0].GetComponent<ElephantView>().body.sprite.name=="elephant-land","landing artwork");
                        ArenaValidation.CaptureRuntime(a,"Elephant-Slam",1400,760);ArenaValidation.CaptureRuntime(a,"Elephant-Slam-Mobile",844,390);
                        Check(GameObject.Find("Elephant impact flash").GetComponent<SpriteRenderer>().enabled,"landing flash");
                        Debug.Log("ELEPHANT_PLAY_PASS: live lobby/shop, grab/lift/throw, cutin PC/mobile, aiming, landing pose and enemy stun");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
                }
                step++;
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
