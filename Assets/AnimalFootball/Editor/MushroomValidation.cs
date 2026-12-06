using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad] public static class MushroomValidation
    {
        const string Key="MushroomValidation";static int step;static double start;
        static MushroomValidation(){EditorApplication.update+=Tick;}
        static void Check(bool ok,string message){if(!ok)throw new Exception("Mushroom: "+message);}
        public static void Run(){Rules();GlacierValidation.Rules();JungleValidation.Rules();ArenaSceneBuilder.BuildAll();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        public static void Rules(){
            var sim=new ArenaSimulation(AnimalKind.Goat,AnimalKind.Penguin);var g=sim.State;g.mapId="mushroom";ArenaSimulation.ResetMushroom(g);var p=g.players[0];g.ball.x=1100;g.ball.y=600;
            p.x=104;p.y=250;p.mode="charge";p.bumpCharge=.6f;p.ultGuard=1;sim.Input(0,Vector2.left);sim.Tick(.02f);Check(p.springVX>0&&p.springTime>0&&p.mode=="charge"&&p.stun==0,"wall launch preserves charge/guard");
            float at=p.x;for(int i=0;i<7;i++)sim.Tick(.05f);Check(p.x-at>200,"wall-hugging still rebounds");
            p.x=400;p.y=250;p.springTime=0;sim.Input(0,Vector2.right);g.mushrooms.Add(new MushroomState{x=400,y=250,age=.5f});sim.Tick(.02f);Check(p.springTime==0,"growth warning harmless");g.mushrooms[0].age=1.3f;sim.Tick(.02f);Check(p.springVX>1000&&p.springTime>.8f&&g.mushrooms[0].usedAt>=0,"mushroom launch once");at=p.x;for(int i=0;i<15;i++)sim.Tick(.05f);Check(p.x-at>500&&g.mushrooms.Count==0,"long flight and consumed cap");
            g.mushrooms.Add(new MushroomState{x=400,y=250,age=2});g.ball.x=400;g.ball.y=250;g.ball.vx=50;g.ball.vy=0;g.ball.lastTouch=1;sim.Tick(.02f);Check(g.ball.vx>1100&&g.ball.lastTouch==1,"ball launch attribution");
            p.x=104;p.y=250;p.mode="spin";p.modeTime=1;p.ultGuard=1;p.springTime=0;p.fx=-1;sim.Input(0,Vector2.left);sim.Tick(.02f);Check(p.mode=="spin"&&p.stun==0&&p.springTime>0,"ultimate not cancelled");
            float age=g.mushrooms[0].age,time=p.springTime;g.freeze=.5f;sim.Tick(.05f);Check(g.mushrooms[0].age==age&&p.springTime==time,"cutin pause");g.freeze=0;g.goalDelay=.01f;sim.Tick(.02f);Check(g.mushrooms.Count==0&&p.springTime==0&&g.kickoff==3,"goal reset");
            g.kickoff=0;g.ball.x=1291;g.ball.y=380;g.ball.vx=300;g.ball.vy=0;sim.Tick(.02f);Check(g.goalDelay>0,"goal mouth remains open");
            Debug.Log("MUSHROOM_RULES_PASS: walls, long launch, charge/ult protection, ball, growth, freeze, goal/reset");
        }
        static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;if(start==0)start=EditorApplication.timeSinceStartup;
            try{
                if(EditorApplication.timeSinceStartup-start>60)throw new Exception("Mushroom preview timeout");var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a==null)return;var map=a.GetComponent<MushroomPresentation>();if(map==null)return;
                if(step==0){AudioListener.volume=0;a.StartMushroomPractice();step=1;return;}if(!map.ArtworkLoaded)return;
                var f=a.GetComponent<ArenaFrontEnd>();f.enabled=false;f.opening.SetActive(false);f.account.SetActive(false);f.home.SetActive(false);f.store.SetActive(false);a.enabled=false;
                var g=a.Match;g.clock=8;g.kickoff=g.freeze=g.goalDelay=0;g.remaining=112;g.players[0].x=530;g.players[0].y=380;g.players[1].x=870;g.players[1].y=380;
                g.mushrooms.Clear();g.mushrooms.Add(new MushroomState{id=1,x=400,y=250,age=3});g.mushrooms.Add(new MushroomState{id=2,x=970,y=250,age=3});g.mushrooms.Add(new MushroomState{id=3,x=600,y=540,age=.65f});g.mushrooms.Add(new MushroomState{id=4,x=950,y=540,age=3});
                void Present(){typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);a.ui.UpdateHud(g,a.scenePlayers);a.ui.hud.transform.Find("Center kickoff countdown").gameObject.SetActive(false);a.GetComponent<JunglePresentation>().Render();map.Render();}
                void Capture(string name,int w=1400,int h=760){a.ui.GetComponent<CanvasScaler>().matchWidthOrHeight=(float)w/h>=1400f/760?1:0;Present();ArenaValidation.CaptureRuntime(a,name,w,h);}
                Capture("Mushroom-Arena-PC");Capture("Mushroom-Arena-Mobile",844,390);
                g.mushrooms[0].usedAt=2.85f;g.players[0].x=510;g.players[0].y=250;g.players[0].springDuration=.85f;g.players[0].springTime=.55f;g.players[0].springVX=1080;g.effects.Add(new EffectState{id=9,type="mushroom_wall",x=108,y=420,side=1,life=.3f});Capture("Mushroom-Launch-PC");
                g.mode="royale";g.score=new int[4];g.conceded=new int[4];for(int i=2;i<4;i++)g.players.Add(new PlayerState{id="preview"+i,animal=i==2?"rabbit":"giraffe",side=i,name=i==2?"버섯토끼":"통통기린",x=700,y=i==2?170:590});
                typeof(ArenaController).GetMethod("SpawnPlayers",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);typeof(FourPlayerPresentation).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a.GetComponent<FourPlayerPresentation>(),null);Capture("Mushroom-Royale-Mobile",844,390);
                Debug.Log("MUSHROOM_PRESENTATION_PASS: lazy background, growth, caps, spores, launch, mobile/PC/four-goal renders");SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
