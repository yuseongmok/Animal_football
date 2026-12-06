using System;
using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball
{
    [Serializable] public class GlacierIceState {public float x,y,rx,ry,angle,seed;}
    [Serializable] public class IcicleState {public int id;public float x,y,age;}
    public sealed partial class ArenaSimulation
    {
        public static float IceRadius(float theta,float phase)=>1+.09f*Mathf.Sin(theta*3+phase)+.045f*Mathf.Sin(theta*5-phase);
        public static List<GlacierIceState> MakeGlacierIce(){
            var patches=new List<GlacierIceState>();
            void Add(GlacierIceState p){float r=Mathf.Max(p.rx,p.ry)*1.135f;if(Distance(p.x,p.y,700,380)<r+105||patches.Exists(q=>Distance(p.x,p.y,q.x,q.y)<r+Mathf.Max(q.rx,q.ry)*1.135f+20))return;patches.Add(p);}
            for(int attempt=0;attempt<8;attempt++){
                patches.Clear();for(int n=0;n<240&&patches.Count<4;n++)Add(new GlacierIceState{x=UnityEngine.Random.Range(280f,1120f),y=UnityEngine.Random.Range(200f,560f),rx=UnityEngine.Random.Range(105f,140f),ry=UnityEngine.Random.Range(65f,90f),angle=UnityEngine.Random.Range(-.55f,.55f),seed=UnityEngine.Random.Range(0f,6.283185f)});
                if(patches.Count==4)return patches;
            }
            patches.Clear();foreach(float x in new[]{330f,1070f})foreach(float y in new[]{210f,550f})patches.Add(new GlacierIceState{x=x+UnityEngine.Random.Range(-40f,40f),y=y+UnityEngine.Random.Range(-7f,7f),rx=UnityEngine.Random.Range(105f,130f),ry=UnityEngine.Random.Range(65f,85f),angle=UnityEngine.Random.Range(-.55f,.55f),seed=UnityEngine.Random.Range(0f,6.283185f)});
            return patches;
        }
        public static bool OnGlacier(MatchState g,float x,float y,float pad=0){
            if(g==null||g.mapId!="glacier"||g.glacierIce==null)return false;
            foreach(var p in g.glacierIce){float dx=x-p.x,dy=y-p.y,c=Mathf.Cos(p.angle),s=Mathf.Sin(p.angle),nx=(dx*c+dy*s)/(p.rx+pad),ny=(-dx*s+dy*c)/(p.ry+pad);if(Mathf.Sqrt(nx*nx+ny*ny)<IceRadius(Mathf.Atan2(ny,nx),p.seed))return true;}return false;
        }
        public static void ResetGlacier(MatchState g){if(g.mapId=="glacier"&&(g.glacierIce==null||g.glacierIce.Count==0))g.glacierIce=MakeGlacierIce();else if(g.mapId!="glacier")g.glacierIce.Clear();g.icicles.Clear();g.nextIcicle=g.clock+7;foreach(var p in g.players)p.glacierSliding=false;}
        float GlacierMove(PlayerState p,float mx,float my,float speed,float dt){
            bool active=OnGlacier(State,p.x,p.y)&&(string.IsNullOrEmpty(p.mode)||p.mode=="charge");
            if(active){if(!p.glacierSliding&&p.stun<=0){p.vx+=mx*speed;p.vy+=my*speed;}
                if(p.stun<=0&&(mx!=0||my!=0)){var v=Vector2.MoveTowards(new Vector2(p.vx,p.vy),new Vector2(mx*speed,my*speed),360*dt);p.vx=v.x;p.vy=v.y;}
                p.glacierSliding=true;return 0;
            }p.glacierSliding=false;return speed;
        }
        void UpdateGlacier(float dt){
            var g=State;if(g.mapId!="glacier")return;
            foreach(var i in g.icicles){float age=i.age;i.age+=dt;if(age<1.4f&&i.age>=1.4f){
                Effect("icicle_hit",i.x,i.y);
                foreach(var p in g.players){if(p.forfeited||p.ultGuard>0||!string.IsNullOrEmpty(p.grabbedBy)||!string.IsNullOrEmpty(p.carriedBy)||!string.IsNullOrEmpty(p.pulledBy)||!string.IsNullOrEmpty(p.rideBy)||Distance(p.x,p.y,i.x,i.y)>64)continue;
                    p.stun=Mathf.Max(p.stun,.85f);p.vx=p.vy=p.runSpeed=0;p.impactId=++g.eventId;if(p.mode!="charge"){p.mode="";p.modeTime=0;}
                    Effect("icicle_stun",p.x,p.y);var e=g.effects[g.effects.Count-1];e.side=p.side;e.targetId=p.id;
                }
            }}g.icicles.RemoveAll(i=>i.age>=2.1f);
            if(g.clock>=g.nextIcicle){g.nextIcicle=g.clock+UnityEngine.Random.Range(7f,10f);
                for(int attempt=0,count=0;attempt<32&&count<3;attempt++){float x=UnityEngine.Random.Range(260f,1140f),y=UnityEngine.Random.Range(180f,580f);if(g.icicles.Exists(i=>Distance(i.x,i.y,x,y)<170))continue;g.icicles.Add(new IcicleState{id=++g.eventId,x=x,y=y});count++;}
            }
        }
    }
}
