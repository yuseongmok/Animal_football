using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad] public static class GlacierValidation
    {
        const string Key="GlacierValidation";static int step;static double start;
        static GlacierValidation(){EditorApplication.update+=Tick;}
        static void Check(bool ok,string message){if(!ok)throw new Exception("Glacier: "+message);}
        public static void Run(){Rules();JungleValidation.Rules();ArenaSceneBuilder.BuildAll();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        public static void Rules(){
            var randomState=UnityEngine.Random.state;UnityEngine.Random.InitState(124);
            for(int n=0;n<100;n++){var patches=ArenaSimulation.MakeGlacierIce();Check(patches.Count==4,"four bounded random ice patches");var state=new MatchState{mapId="glacier",glacierIce=patches};foreach(var q in patches)for(int k=0;k<40;k++){
                float theta=k*Mathf.PI/20,r=ArenaSimulation.IceRadius(theta,q.seed),dx=Mathf.Cos(theta)*q.rx*r,dy=Mathf.Sin(theta)*q.ry*r;
                float wx=dx*Mathf.Cos(q.angle)-dy*Mathf.Sin(q.angle),wy=dx*Mathf.Sin(q.angle)+dy*Mathf.Cos(q.angle);
                Check(ArenaSimulation.OnGlacier(state,q.x+wx*.99f,q.y+wy*.99f),"inside organic edge");Check(!ArenaSimulation.OnGlacier(state,q.x+wx*1.01f,q.y+wy*1.01f),"outside organic edge");
            }}UnityEngine.Random.state=randomState;

            var sim=new ArenaSimulation(AnimalKind.Goat,AnimalKind.Penguin);var normal=new ArenaSimulation(AnimalKind.Goat,AnimalKind.Penguin);var g=sim.State;g.mapId="glacier";g.glacierIce.Add(new GlacierIceState{x=430,y=240,rx=150,ry=95,seed=1});g.glacierIce.Add(new GlacierIceState{x=970,y=520,rx=150,ry=95,seed=2});var p=g.players[0];p.x=430;p.y=240;p.mode="charge";p.bumpCharge=.5f;sim.Input(0,Vector2.right);
            foreach(var s in new[]{sim,normal}){s.State.ball.x=970;s.State.ball.y=520;s.State.ball.vx=500;s.State.ball.lastTouch=1;}
            sim.Tick(.05f);normal.Tick(.05f);Check(p.vx>200&&p.glacierSliding,"entry momentum");Check(g.ball.vx>normal.State.ball.vx&&g.ball.lastTouch==1,"ball friction");
            float v=p.vx;sim.Input(0,Vector2.left);sim.Tick(.05f);Check(p.vx>0&&p.vx<v,"turning inertia");sim.Input(0,Vector2.zero);float x=p.x;sim.Tick(.05f);Check(p.x>x&&p.mode=="charge","coasting charge");
            p.x=700;p.y=380;p.vx=p.vy=0;g.icicles.Add(new IcicleState{x=700,y=380,age=1.39f});sim.Tick(.02f);Check(p.stun>.7f&&p.mode=="charge","stun preserves charge");float stun=p.stun;sim.Tick(.02f);Check(p.stun<stun,"one impact only");
            p.stun=0;p.ultGuard=1;p.mode="spin";p.modeTime=1;g.icicles.Clear();g.icicles.Add(new IcicleState{x=p.x,y=p.y,age=1.39f});sim.Tick(.02f);Check(p.stun==0&&p.mode=="spin","ultimate protected");
            var layout=g.glacierIce;float age=g.icicles[0].age;g.freeze=.5f;sim.Tick(.05f);Check(g.icicles[0].age==age,"freeze");g.freeze=0;g.goalDelay=.01f;sim.Tick(.02f);Check(g.icicles.Count==0&&g.kickoff==3&&g.glacierIce==layout,"goal reset preserves ice layout");
            g.goalDelay=g.kickoff=0;p.x=430;p.y=240;p.mode="";p.ultGuard=0;var prediction=new OnlineMovement();prediction.Receive(g,0,0,0,true);Check(!prediction.Predicting,"server inertia used on ice");
            Debug.Log("GLACIER_RULES_PASS: inertia, coasting, ball friction, charge, stun, immunity, freeze, goal reset, prediction");
        }
        static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;if(start==0)start=EditorApplication.timeSinceStartup;
            try{
                if(EditorApplication.timeSinceStartup-start>60)throw new Exception("Glacier preview timeout");var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a==null)return;var map=a.GetComponent<GlacierPresentation>();if(map==null)return;
                if(step==0){UnityEngine.Random.InitState(2718);AudioListener.volume=0;a.StartGlacierPractice();step=1;return;}if(!map.ArtworkLoaded)return;
                var f=a.GetComponent<ArenaFrontEnd>();f.enabled=false;f.opening.SetActive(false);f.account.SetActive(false);f.home.SetActive(false);f.store.SetActive(false);a.enabled=false;
                var g=a.Match;g.clock=8;g.kickoff=g.freeze=g.goalDelay=0;g.remaining=112;g.players[0].x=440;g.players[0].y=240;g.players[1].x=890;g.players[1].y=420;
                g.icicles.Clear();g.icicles.Add(new IcicleState{id=1,x=600,y=260,age=1.32f});g.icicles.Add(new IcicleState{id=2,x=1000,y=400,age=1.32f});g.icicles.Add(new IcicleState{id=3,x=780,y=560,age=1.32f});
                void Present(){typeof(ArenaController).GetMethod("Present",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);a.ui.UpdateHud(g,a.scenePlayers);a.ui.hud.transform.Find("Center kickoff countdown").gameObject.SetActive(false);a.GetComponent<JunglePresentation>().Render();map.Render();}
                void Capture(string name,int w=1400,int h=760){a.ui.GetComponent<CanvasScaler>().matchWidthOrHeight=(float)w/h>=1400f/760?1:0;Present();ArenaValidation.CaptureRuntime(a,name,w,h);}
                Capture("Glacier-Arena-PC");Capture("Glacier-Arena-Mobile",844,390);foreach(var i in g.icicles)i.age=1.65f;Capture("Glacier-Icicle-Shatter");
                g.mode="royale";g.score=new int[4];g.conceded=new int[4];for(int i=2;i<4;i++)g.players.Add(new PlayerState{id="preview"+i,animal=i==2?"rabbit":"giraffe",side=i,name=i==2?"빙하토끼":"눈꽃기린",x=700,y=i==2?170:590});
                typeof(ArenaController).GetMethod("SpawnPlayers",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a,null);typeof(FourPlayerPresentation).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(a.GetComponent<FourPlayerPresentation>(),null);Capture("Glacier-Royale-Mobile",844,390);
                Debug.Log("GLACIER_PRESENTATION_PASS: lazy artwork, ponds, icicles, shatter, mobile/PC/four-goal renders");SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
