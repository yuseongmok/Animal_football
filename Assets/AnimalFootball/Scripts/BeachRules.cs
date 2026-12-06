using System;
using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball
{
    [Serializable] public class SurfWaveState {public int id;public float x,y=-110,width=290,age;}
    [Serializable] public class CrabState {public int id;public float x,y,prevX,prevY,vx,vy,tx,ty,turn,age;[NonSerialized] public Dictionary<string,float> hits=new Dictionary<string,float>();}
    public sealed partial class ArenaSimulation
    {
        readonly Dictionary<object,Vector2> beachBefore=new Dictionary<object,Vector2>();
        public static void ResetBeach(MatchState g){g.surfWaves.Clear();g.crabs.Clear();g.nextSurf=g.clock+7;g.nextCrab=g.clock+4;foreach(var p in g.players)p.surfTime=0;}
        public static bool InSurf(MatchState g,float x,float y,float pad=0){if(g.mapId!="beach")return false;foreach(var w in g.surfWaves)if(w.age>=1.1f&&Mathf.Abs(x-w.x)<w.width/2+pad&&y>w.y-185-pad&&y<w.y+25+pad)return true;return false;}
        static bool BeachFree(PlayerState p)=>!p.forfeited&&string.IsNullOrEmpty(p.carriedBy)&&string.IsNullOrEmpty(p.pulledBy)&&string.IsNullOrEmpty(p.grabbedBy)&&string.IsNullOrEmpty(p.rideBy)&&p.lift<=0&&p.mode!="eleaim"&&p.mode!="eledive";
        void UpdateBeach(float dt){var g=State;if(g.mapId!="beach")return;beachBefore.Clear();foreach(var p in g.players)beachBefore[p]=new Vector2(p.x,p.y);beachBefore[g.ball]=new Vector2(g.ball.x,g.ball.y);
            foreach(var w in g.surfWaves){w.age+=dt;w.y=-110+360*Mathf.Max(0,w.age-1.1f);}g.surfWaves.RemoveAll(w=>w.age>=4);
            if(g.clock>=g.nextSurf){g.nextSurf=g.clock+UnityEngine.Random.Range(10f,14f);g.surfWaves.Add(new SurfWaveState{id=++g.eventId,x=UnityEngine.Random.Range(300f,1100f)});}
            foreach(var p in g.players){if(!BeachFree(p)){p.surfTime=0;continue;}p.surfTime=Mathf.Max(0,p.surfTime-dt);if(InSurf(g,p.x,p.y,24))p.surfTime=.3f;if(p.surfTime>0)p.y+=430*dt;}
            var b=g.ball;if(string.IsNullOrEmpty(b.held)&&b.flight==null&&b.z<=0&&InSurf(g,b.x,b.y,28)){b.vy=Mathf.Min(700,Mathf.Max(260,b.vy)+1300*dt);b.vx*=Mathf.Exp(-1.8f*dt);}
            foreach(var c in g.crabs){c.prevX=c.x;c.prevY=c.y;c.age+=dt;if(c.age<1.2f)continue;c.turn-=dt;if(c.turn<=0){c.tx=UnityEngine.Random.Range(180f,1220f);c.ty=UnityEngine.Random.Range(145f,615f);c.turn=UnityEngine.Random.Range(1.7f,3.7f);}var v=new Vector2(c.tx-c.x,c.ty-c.y).normalized*135;float a=Mathf.Min(1,dt*5);c.vx+=(v.x-c.vx)*a;c.vy+=(v.y-c.vy)*a;c.x=Mathf.Clamp(c.x+c.vx*dt,180,1220);c.y=Mathf.Clamp(c.y+c.vy*dt,145,615);}
            g.crabs.RemoveAll(c=>c.age>=20);
            if(g.clock>=g.nextCrab){g.nextCrab=g.clock+UnityEngine.Random.Range(6f,9f);if(g.crabs.Count<3)for(int k=0;k<40;k++){float x=UnityEngine.Random.Range(220f,1180f),y=UnityEngine.Random.Range(170f,590f);if(g.players.Exists(p=>Distance(x,y,p.x,p.y)<110)||Distance(x,y,b.x,b.y)<110||g.crabs.Exists(c=>Distance(x,y,c.x,c.y)<160))continue;g.crabs.Add(new CrabState{id=++g.eventId,x=x,y=y,prevX=x,prevY=y,tx=x,ty=y});break;}}
        }
        float CrabDistance(CrabState c,Vector2 a,Vector2 b){var start=a-new Vector2(c.prevX,c.prevY);var delta=b-new Vector2(c.x,c.y)-start;float t=Mathf.Clamp01(-Vector2.Dot(start,delta)/Mathf.Max(.001f,delta.sqrMagnitude));return (start+delta*t).magnitude;}
        void CrabEffect(float x,float y,int side,string target){Effect("crab_hit",x,y);var e=State.effects[State.effects.Count-1];e.side=side;e.targetId=target;e.life=.45f;}
        void BeachContacts(){var g=State;if(g.mapId!="beach"||g.goalDelay>0)return;
            foreach(var c in g.crabs){if(c.age<1.2f||c.age>=19.5f)continue;foreach(var p in g.players){if(!BeachFree(p)||p.ultGuard>0||p.knockGuard>0||(c.hits.TryGetValue(p.id,out var until)&&until>g.clock))continue;var at=new Vector2(p.x,p.y);if(!beachBefore.TryGetValue(p,out var start))start=at;if(CrabDistance(c,start,at)>53)continue;var d=at-new Vector2(c.x,c.y);if(d.magnitude<.1f)d=new Vector2(c.vx!=0?c.vx:1,c.vy);d.Normalize();p.vx=d.x*780;p.vy=d.y*780;p.stun=Mathf.Max(p.stun,.65f);p.tumble=Mathf.Max(p.tumble,.55f);p.knockGuard=.8f;p.runSpeed=0;p.impactId=++g.eventId;if(p.mode!="charge"){p.mode="";p.modeTime=0;}c.hits[p.id]=g.clock+1.1f;CrabEffect(p.x,p.y,p.side,p.id);}
                var b=g.ball;if(!string.IsNullOrEmpty(b.held)||b.flight!=null||b.z>0||(c.hits.TryGetValue("ball",out var next)&&next>g.clock))continue;var end=new Vector2(b.x,b.y);if(!beachBefore.TryGetValue(b,out var old))old=end;if(CrabDistance(c,old,end)>57)continue;var v=end-new Vector2(c.x,c.y);if(v.magnitude<.1f)v=new Vector2(c.vx!=0?c.vx:1,c.vy);v.Normalize();b.vx=v.x*850;b.vy=v.y*850;c.hits["ball"]=g.clock+1.1f;CrabEffect(b.x,b.y,-1,"ball");
            }
        }
    }
}
