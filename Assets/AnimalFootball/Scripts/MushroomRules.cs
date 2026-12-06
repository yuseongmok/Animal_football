using System;
using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball
{
    [Serializable] public class MushroomState {public int id;public float x,y,age,r=40,usedAt=-1;}
    public sealed partial class ArenaSimulation
    {
        readonly Dictionary<object,Vector2> mushroomBefore=new Dictionary<object,Vector2>();
        public static void ResetMushroom(MatchState g){g.mushrooms.Clear();g.nextMushroom=g.clock+4;foreach(var p in g.players)p.springTime=p.springDuration=p.springVX=p.springVY=0;}
        void UpdateMushroom(float dt){var g=State;if(g.mapId!="mushroom")return;
            mushroomBefore.Clear();foreach(var p in g.players)mushroomBefore[p]=new Vector2(p.x,p.y);mushroomBefore[g.ball]=new Vector2(g.ball.x,g.ball.y);
            foreach(var p in g.players){if(!MushroomFree(p)){p.springTime=0;continue;}if(p.springTime>0){p.x+=p.springVX*dt;p.y+=p.springVY*dt;p.springVX*=Mathf.Exp(-.9f*dt);p.springVY*=Mathf.Exp(-.9f*dt);p.springTime=Mathf.Max(0,p.springTime-dt);}}
            foreach(var m in g.mushrooms)m.age+=dt;g.mushrooms.RemoveAll(m=>m.age>=11||(m.usedAt>=0&&m.age-m.usedAt>=.45f));
            if(g.clock>=g.nextMushroom){g.nextMushroom=g.clock+UnityEngine.Random.Range(6f,9f);for(int attempt=0,count=0;attempt<60&&count<2&&g.mushrooms.Count<4;attempt++){
                float x=UnityEngine.Random.Range(240f,1160f),y=UnityEngine.Random.Range(170f,590f);
                if(Distance(x,y,700,380)<100||g.mushrooms.Exists(m=>Distance(x,y,m.x,m.y)<180)||g.players.Exists(p=>Distance(x,y,p.x,p.y)<85)||Distance(x,y,g.ball.x,g.ball.y)<85)continue;
                g.mushrooms.Add(new MushroomState{id=++g.eventId,x=x,y=y});count++;
            }}
        }
        static bool MushroomFree(PlayerState p)=>!p.forfeited&&string.IsNullOrEmpty(p.carriedBy)&&string.IsNullOrEmpty(p.pulledBy)&&string.IsNullOrEmpty(p.grabbedBy)&&string.IsNullOrEmpty(p.rideBy);
        void MushroomEffect(string kind,float x,float y,int side,string target){Effect(kind,x,y);var e=State.effects[State.effects.Count-1];e.side=side;e.targetId=target;e.life=.5f;}
        void MushroomSpring(PlayerState p,Vector2 n,bool wall){float strength=wall?780:1080;p.springVX=n.x*strength;p.springVY=n.y*strength;p.springTime=p.springDuration=wall?.42f:.85f;p.vx=p.vy=0;p.impactId=++State.eventId;
            if(wall){float dot=p.fx*n.x+p.fy*n.y;if(dot<0){p.fx-=2*dot*n.x;p.fy-=2*dot*n.y;}if(p.mode=="sleigh")p.sleighAngle=Mathf.Atan2(p.fy,p.fx);}
            MushroomEffect(wall?"mushroom_wall":"mushroom_launch",p.x,p.y,p.side,p.id);
        }
        float MushroomDistance(MushroomState m,Vector2 a,Vector2 b){var d=b-a;float t=Mathf.Clamp01(Vector2.Dot(new Vector2(m.x,m.y)-a,d)/Mathf.Max(.001f,d.sqrMagnitude));return Vector2.Distance(new Vector2(m.x,m.y),a+d*t);}
        void MushroomContacts(){var g=State;if(g.mapId!="mushroom"||g.goalDelay>0)return;
            foreach(var p in g.players){if(!MushroomFree(p))continue;float nx=p.x<=104.1f?1:p.x>=1295.9f?-1:0,ny=p.y<=79.1f?1:p.y>=680.9f?-1:0;if(nx!=0||ny!=0){p.x=Mathf.Clamp(p.x,108,1292);p.y=Mathf.Clamp(p.y,83,677);MushroomSpring(p,new Vector2(nx,ny).normalized,true);}}
            var b=g.ball;bool grounded=string.IsNullOrEmpty(b.held)&&b.flight==null&&b.z<=0;
            if(grounded){bool mouthY=b.y>308&&b.y<452,mouthX=g.mode=="royale"&&b.x>628&&b.x<772;float nx=!mouthY?(b.x<=108.1f?1:b.x>=1291.9f?-1:0):0,ny=!mouthX?(b.y<=83.1f?1:b.y>=676.9f?-1:0):0;
                if(nx!=0||ny!=0){if(nx!=0){b.vx=nx*Mathf.Max(750,Mathf.Abs(b.vx));b.x+=nx*2;}if(ny!=0){b.vy=ny*Mathf.Max(750,Mathf.Abs(b.vy));b.y+=ny*2;}MushroomEffect("mushroom_wall",b.x,b.y,-1,"ball");}
            }
            foreach(var m in g.mushrooms){if(m.age<1.2f||m.usedAt>=0)continue;
                foreach(var p in g.players){if(!MushroomFree(p)||p.springTime>0||p.lift>0||p.mode=="eleaim"||p.mode=="eledive")continue;var at=new Vector2(p.x,p.y);if(!mushroomBefore.TryGetValue(p,out var start))start=at;if(MushroomDistance(m,start,at)>m.r+24)continue;
                    var d=at-start;if(d.magnitude<.1f)d=new Vector2(p.vx+p.input.x*p.runSpeed,p.vy+p.input.y*p.runSpeed);if(d.magnitude<.1f)d=new Vector2(p.fx,p.fy);if(d.magnitude<.1f)d=Vector2.right;MushroomSpring(p,d.normalized,false);m.usedAt=m.age;break;
                }
                if(m.usedAt>=0||!grounded)continue;var end=new Vector2(b.x,b.y);if(!mushroomBefore.TryGetValue(b,out var a))a=end;if(MushroomDistance(m,a,end)>m.r+28)continue;var v=end-a;if(v.magnitude<.1f)v=new Vector2(b.vx,b.vy);if(v.magnitude<.1f)v=new Vector2(b.x-m.x,b.y-m.y);if(v.magnitude<.1f)v=Vector2.right;v.Normalize();b.vx=v.x*1150;b.vy=v.y*1150;MushroomEffect("mushroom_launch",b.x,b.y,-1,"ball");m.usedAt=m.age;
            }
        }
    }
}
