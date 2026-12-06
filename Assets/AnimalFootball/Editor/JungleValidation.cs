using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad] public static class JungleValidation
    {
        const string Key="JungleValidation";static int step;static double start;
        static JungleValidation(){EditorApplication.update+=Tick;}
        static void Check(bool ok,string message){if(!ok)throw new Exception("Jungle: "+message);}
        public static void Run(){Rules();ArenaSceneBuilder.BuildAll();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        public static void Rules()
        {
            var sim=new ArenaSimulation(AnimalKind.Goat,AnimalKind.Penguin);var normal=new ArenaSimulation(AnimalKind.Goat,AnimalKind.Penguin);var g=sim.State;g.mapId="jungle";
            foreach(var s in new[]{sim,normal}){s.State.players[0].x=400;s.State.players[0].y=250;s.Input(0,Vector2.right);s.State.ball.x=1000;s.State.ball.y=500;s.State.ball.vx=600;s.State.ball.lastTouch=1;}
            g.jungleWebs.Add(new JungleWebState{x=400,y=250,age=3});g.jungleWebs.Add(new JungleWebState{x=1000,y=500,age=3});sim.Tick(.05f);normal.Tick(.05f);
            Check(Mathf.Abs((g.players[0].x-400)/(normal.State.players[0].x-400)-.5f)<.001f,"web halves walking speed");Check(g.ball.vx<normal.State.ball.vx*.9f&&g.ball.lastTouch==1,"ball drag preserves owner");
            var p=g.players[0];p.x=400;p.y=250;p.mode="charge";p.bumpCharge=.8f;g.junglePeels.Add(new JunglePeelState{x=400,y=250,age=2});sim.Tick(.02f);
            Check(p.stun>0&&p.tumble>0&&p.mode=="charge"&&p.bumpCharge>=.8f&&g.junglePeels.Count==0,"neutral trap slip preserves charge");
            p.x=400;p.y=250;p.vx=p.vy=p.stun=p.tumble=p.knockGuard=0;p.mode="spin";p.modeTime=1;p.ultGuard=1;g.junglePeels.Add(new JunglePeelState{x=400,y=250,age=2});sim.Tick(.02f);Check(p.stun==0&&p.mode=="spin"&&g.junglePeels.Count==1,"ultimate protected");
            float age=g.jungleWebs[0].age;g.freeze=.5f;sim.Tick(.05f);Check(g.jungleWebs[0].age==age,"cutin freezes hazards");g.freeze=0;g.goalDelay=.01f;sim.Tick(.02f);Check(g.jungleWebs.Count==0&&g.junglePeels.Count==0&&g.kickoff==3,"score resets hazards");
            var prediction=new OnlineMovement();g.goalDelay=g.kickoff=0;p=g.players[0];p.x=400;p.y=250;p.mode="";p.ultGuard=0;p.inputAck=0;g.jungleWebs.Add(new JungleWebState{x=400,y=250,age=3});prediction.Receive(g,0,0,0,true);prediction.Submit(1,Vector2.right,.033f);Check(prediction.Predicting&&prediction.Position.x<=405,"prediction uses slow zone");
            Debug.Log("JUNGLE_RULES_PASS: movement/ball slow, charge, ultimate immunity, freeze, goal reset, prediction");
        }
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            if(start==0)start=EditorApplication.timeSinceStartup;
            try{
                if(EditorApplication.timeSinceStartup-start>60)throw new Exception("Jungle preview timeout");
                var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a==null)return;var map=a.GetComponent<JunglePresentation>();if(map==null)return;
                if(step==0){AudioListener.volume=0;a.StartJunglePractice();step=1;return;}
                if(!map.ArtworkLoaded)return;
                var f=a.GetComponent<ArenaFrontEnd>();f.enabled=false;f.opening.SetActive(false);f.account.SetActive(false);f.home.SetActive(false);f.store.SetActive(false);a.enabled=false;
                var g=a.Match;g.clock=8;g.kickoff=g.freeze=g.goalDelay=0;g.remaining=112;
                g.players[0].x=530;g.players[0].y=380;g.players[1].x=870;g.players[1].y=380;
                g.jungleWebs.Clear();g.jungleWebs.Add(new JungleWebState{id=1,x=390,y=240,age=1.15f});g.jungleWebs.Add(new JungleWebState{id=2,x=1020,y=320,age=1.15f});g.jungleWebs.Add(new JungleWebState{id=3,x=560,y=550,age=1.15f});
                g.junglePeels.Clear();g.junglePeels.Add(new JunglePeelState{id=6,x=650,y=260,age=.8f});g.junglePeels.Add(new JunglePeelState{id=7,x=750,y=500,age=2});
                void Present(){typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);a.ui.UpdateHud(g,a.scenePlayers);a.ui.hud.transform.Find("Center kickoff countdown").gameObject.SetActive(false);map.Render();}
                void Capture(string name,int w=1400,int h=760){a.ui.GetComponent<CanvasScaler>().matchWidthOrHeight=(float)w/h>=1400f/760?1:0;Present();ArenaValidation.CaptureRuntime(a,name,w,h);}
                Capture("Jungle-Spiders-Descending");foreach(var w in g.jungleWebs)w.age=2.15f;Capture("Jungle-Web-Weaving");foreach(var w in g.jungleWebs)w.age=4;g.junglePeels[0].age=2;
                Capture("Jungle-Arena-PC");Capture("Jungle-Arena-Mobile",844,390);
                g.mode="royale";g.score=new int[4];g.conceded=new int[4];for(int i=2;i<4;i++)g.players.Add(new PlayerState{id="preview"+i,animal=i==2?"rabbit":"giraffe",side=i,name=i==2?"정글토끼":"숲속기린",x=700,y=i==2?170:590});
                typeof(ArenaController).GetMethod("SpawnPlayers",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);typeof(FourPlayerPresentation).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a.GetComponent<FourPlayerPresentation>(),null);
                Capture("Jungle-Royale-PC");Capture("Jungle-Royale-Mobile",844,390);
                var intro=a.ui.GetComponent<IdentityAndMatchIntro>();typeof(IdentityAndMatchIntro).GetMethod("Receive",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(intro,new object[]{new NetworkEnvelope{type="prepare",mapId="jungle",mode="royale",roster=g.players.ToArray(),introSeconds=3.6f}});intro.RenderIntro(1.2f);Capture("Jungle-Matching");intro.ClosePreview();
                Debug.Log("JUNGLE_PRESENTATION_PASS: downloaded artwork, descending/weaving spiders, webs/bananas, mobile/PC/four-goal renders and matching map label");SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
