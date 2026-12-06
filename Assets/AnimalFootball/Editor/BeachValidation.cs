using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad] public static class BeachValidation
    {
        const string Key="BeachValidation";static int step;static double start;
        static BeachValidation(){EditorApplication.update+=Tick;}
        static void Check(bool ok,string message){if(!ok)throw new Exception("Mushroom: "+message);}
        public static void Run(){Rules();GlacierValidation.Rules();JungleValidation.Rules();ArenaSceneBuilder.BuildAll();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        public static void Rules(){
            var sim=new ArenaSimulation(AnimalKind.Goat,AnimalKind.Penguin);var g=sim.State;g.mapId="beach";ArenaSimulation.ResetBeach(g);var p=g.players[0];p.x=650;p.y=300;p.mode="charge";p.bumpCharge=.6f;g.ball.x=1100;g.ball.y=600;
            g.surfWaves.Add(new SurfWaveState{id=1,x=650,age=2.3f});sim.Input(0,Vector2.up);sim.Tick(.02f);Check(p.y>300&&p.surfTime>0&&p.mode=="charge","surf push preserves charge");
            g.surfWaves.Clear();p.surfTime=0;p.x=400;p.y=250;sim.Input(0,Vector2.zero);g.crabs.Add(new CrabState{id=2,x=400,y=250,prevX=400,prevY=250,tx=400,ty=250,turn=2,age=2});sim.Tick(.02f);Check(p.stun>0&&p.tumble>0&&p.mode=="charge","crab hit");
            p.stun=p.tumble=p.knockGuard=0;p.vx=p.vy=0;p.ultGuard=1;g.crabs[0].hits.Clear();sim.Tick(.02f);Check(p.stun==0,"ultimate protection");
            float age=g.crabs[0].age;g.freeze=.5f;sim.Tick(.05f);Check(g.crabs[0].age==age,"cutin pause");g.freeze=0;g.goalDelay=.01f;sim.Tick(.02f);Check(g.crabs.Count==0&&g.surfWaves.Count==0&&g.kickoff==3,"goal reset");
            Debug.Log("BEACH_RULES_PASS");
        }
        static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;if(start==0)start=EditorApplication.timeSinceStartup;
            try{
                if(EditorApplication.timeSinceStartup-start>60)throw new Exception("Beach preview timeout");var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a==null)return;var map=a.GetComponent<BeachPresentation>();if(map==null)return;
                if(step==0){AudioListener.volume=0;a.StartBeachPractice();step=1;return;}if(!map.ArtworkLoaded)return;
                var f=a.GetComponent<ArenaFrontEnd>();f.enabled=false;f.opening.SetActive(false);f.account.SetActive(false);f.home.SetActive(false);f.store.SetActive(false);a.enabled=false;
                var g=a.Match;g.clock=8;g.kickoff=g.freeze=g.goalDelay=0;g.remaining=112;g.players[0].x=530;g.players[0].y=380;g.players[1].x=870;g.players[1].y=380;
                g.surfWaves.Clear();g.crabs.Clear();g.surfWaves.Add(new SurfWaveState{id=1,x=650,y=430,width=290,age=2.6f});for(int i=0;i<3;i++)g.crabs.Add(new CrabState{id=2+i,x=400+i*300,y=i==1?520:250,age=3, vx=110});
                void Present(){typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);a.ui.UpdateHud(g,a.scenePlayers);a.ui.hud.transform.Find("Center kickoff countdown").gameObject.SetActive(false);a.GetComponent<JunglePresentation>().Render();map.Render();}
                void Capture(string name,int w=1400,int h=760){a.ui.GetComponent<CanvasScaler>().matchWidthOrHeight=(float)w/h>=1400f/760?1:0;Present();ArenaValidation.CaptureRuntime(a,name,w,h);}
                Capture("Beach-Arena-PC");Capture("Beach-Arena-Mobile",844,390);g.surfWaves[0].age=.6f;g.surfWaves[0].y=-110;Capture("Beach-Warning-PC");
                g.mode="royale";g.score=new int[4];g.conceded=new int[4];for(int i=2;i<4;i++)g.players.Add(new PlayerState{id="preview"+i,animal=i==2?"rabbit":"giraffe",side=i,name=i==2?"버섯토끼":"통통기린",x=700,y=i==2?170:590});
                typeof(ArenaController).GetMethod("SpawnPlayers",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);typeof(FourPlayerPresentation).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a.GetComponent<FourPlayerPresentation>(),null);Capture("Beach-Royale-Mobile",844,390);
                Debug.Log("BEACH_PRESENTATION_PASS: lazy sand art, animated shores, surf, crabs, mobile/PC/four-goal renders");SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}


