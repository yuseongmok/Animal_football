using System;
using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball
{
    [Serializable] public class BananaState
    {
        public int id,side;public string owner,phase="flight";public bool volley;
        public float x,y,fromX,fromY,tx,ty,fx,fy,t,duration,life=7,arm=.3f;
    }
    public sealed partial class ArenaSimulation
    {
        void ThrowBanana(PlayerState p,bool volley=false,int index=0){var own=State.bananas.FindAll(b=>b.owner==p.id);if(own.Count>=16)State.bananas.Remove(own[0]);
            float tx=volley?210+(index%4)*325+UnityEngine.Random.Range(-70f,70f):Mathf.Clamp(p.x+p.fx*300,115,1285),ty=volley?160+(index/4)*220+UnityEngine.Random.Range(-45f,45f):Mathf.Clamp(p.y+p.fy*300,90,670);
            float dx=tx-p.x,dy=ty-p.y,d=Mathf.Max(.001f,new Vector2(dx,dy).magnitude);State.bananas.Add(new BananaState{id=++State.eventId,owner=p.id,side=p.side,x=p.x,y=p.y,fromX=p.x,fromY=p.y,tx=tx,ty=ty,fx=dx/d,fy=dy/d,duration=volley?.65f:Mathf.Max(.18f,d/780),volley=volley});
        }
        void BananaHit(PlayerState p,BananaState b,PlayerState q,bool trap){var dir=trap?new Vector2(q.vx+q.input.x*q.runSpeed,q.vy+q.input.y*q.runSpeed):new Vector2(b.fx,b.fy);if(dir.magnitude<1)dir=new Vector2(b.fx,b.fy);dir.Normalize();float power=trap?850:700;q.vx=dir.x*power;q.vy=dir.y*power;q.stun=trap?.5f:.18f;q.tumble=trap?.5f:.18f;q.knockGuard=trap?.6f:.35f;q.runSpeed=0;q.impactId=++State.eventId;if(q.mode!="charge"){q.mode="";q.modeTime=0;}BananaEffect(p,q.x,q.y);}
        void BananaEffect(PlayerState p,float x,float y){Effect("banana_hit",x,y);var e=State.effects[State.effects.Count-1];e.side=p.side;e.life=.35f;}
        bool BananaContact(PlayerState p,BananaState b,bool trap){float radius=trap?22:18;
            foreach(var q in State.players){if(!Hostile(p,q)||q.forfeited||!AvailableForElephant(q)||Distance(q.x,q.y,b.x,b.y)>radius+24)continue;BananaHit(p,b,q,trap);return true;}
            var ball=State.ball;if(ball.z>0||!string.IsNullOrEmpty(ball.held)||ball.flight!=null||Distance(ball.x,ball.y,b.x,b.y)>radius+28)return false;
            var dir=trap?new Vector2(ball.vx,ball.vy):new Vector2(b.fx,b.fy);if(dir.magnitude<1)dir=new Vector2(b.fx,b.fy);dir.Normalize();ball.vx=dir.x*1050;ball.vy=dir.y*1050;ball.lastTouch=p.side;BananaEffect(p,ball.x,ball.y);return true;
        }
        void UpdateMonkeys(float dt){
            foreach(var p in State.players){if(p.animal!="monkey"||p.forfeited)continue;
                if(p.mode=="banana_throw"){if(p.stun>0){p.mode="";continue;}p.vx=p.vy=0;p.modeTime-=dt;if(!p.bananaFired&&p.modeTime<=.24f){ThrowBanana(p);p.bananaFired=true;}if(p.modeTime<=0)p.mode="";}
                else if(p.mode=="banana_storm"){p.vx=p.vy=0;p.modeTime-=dt;float age=1.2f-p.modeTime;while(p.bananaShots<12&&age>=.15f+p.bananaShots*.065f)ThrowBanana(p,true,p.bananaShots++);if(p.modeTime<=0)p.mode="";}
            }
            foreach(var b in State.bananas){var p=State.players.Find(p=>p.id==b.owner&&!p.forfeited);if(p==null){b.life=0;continue;}
                if(b.phase=="flight"){float before=b.t;b.t=Mathf.Min(b.duration,b.t+dt);int steps=Mathf.Max(1,Mathf.CeilToInt(Distance(b.tx,b.ty,b.fromX,b.fromY)*(b.t-before)/b.duration/10));
                    for(int i=1;i<=steps&&b.phase=="flight";i++){float k=(before+(b.t-before)*i/steps)/b.duration;b.x=Mathf.Lerp(b.fromX,b.tx,k);b.y=Mathf.Lerp(b.fromY,b.ty,k);if(!b.volley&&BananaContact(p,b,false))b.phase="trap";}
                    if(b.t>=b.duration)b.phase="trap";
                }else{b.life-=dt;b.arm=Mathf.Max(0,b.arm-dt);if(b.life<=0||b.arm>0)continue;if(BananaContact(p,b,true))b.life=0;}
            }State.bananas.RemoveAll(b=>b.life<=0);
        }
    }
}
