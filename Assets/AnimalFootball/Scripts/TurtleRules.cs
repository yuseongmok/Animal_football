using System;
using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball
{
    [Serializable] public class ShellState
    {
        public int id,side; public string owner; public float x,y,vx,vy,life=4;
        [NonSerialized] public Dictionary<string,float> hits=new Dictionary<string,float>();
    }
    public sealed partial class ArenaSimulation
    {
        public static float HideRadius(PlayerState p)=>25+41*Mathf.Min(1,(2-p.modeTime)/.2f,p.modeTime/.15f);
        void ShellEffect(string type,float x,float y,int side){Effect(type,x,y);var e=State.effects[State.effects.Count-1];e.side=side;e.life=.3f;}
        void ShellHit(PlayerState owner,float x,float y,float radius,Dictionary<string,float> hits,bool projectile)
        {
            foreach(var q in State.players){
                if(!Hostile(owner,q)||q.forfeited||q.ultGuard>0||q.knockGuard>0||!string.IsNullOrEmpty(q.grabbedBy)||!string.IsNullOrEmpty(q.pulledBy)||!string.IsNullOrEmpty(q.carriedBy))continue;
                if(Distance(q.x,q.y,x,y)>radius+24||(hits.TryGetValue(q.id,out float until)&&until>State.clock))continue;
                hits[q.id]=State.clock+.45f;var n=Distance(q.x,q.y,x,y)>1?Unit(q.x-x,q.y-y):new Vector2(owner.fx,owner.fy);
                q.vx=n.x*(projectile?850:720);q.vy=n.y*(projectile?850:720);q.stun=projectile?.95f:.2f;q.tumble=projectile?.85f:0;q.knockGuard=.45f;q.runSpeed=0;q.impactId=++State.eventId;
                if(q.mode!="charge"){q.mode="";q.modeTime=0;}ShellEffect("turtle_hit",q.x,q.y,owner.side);
            }
            var b=State.ball;
            if(b.z>0||!string.IsNullOrEmpty(b.held)||b.flight!=null||Distance(b.x,b.y,x,y)>radius+BallRadius||(hits.TryGetValue("ball",out float wait)&&wait>State.clock))return;
            hits["ball"]=State.clock+.45f;var dir=Distance(b.x,b.y,x,y)>1?Unit(b.x-x,b.y-y):new Vector2(owner.fx,owner.fy);b.vx=dir.x*1050;b.vy=dir.y*1050;b.lastTouch=owner.side;ShellEffect("turtle_ball",b.x,b.y,owner.side);
        }
        void UpdateTurtles(float dt)
        {
            foreach(var p in State.players){
                if(p.animal!="turtle")continue;p.shellAway=Mathf.Max(0,p.shellAway-dt);if(p.forfeited){p.shellAway=0;continue;}
                if(p.mode=="hide"){p.runSpeed=0;p.modeTime-=dt;if(p.modeTime<=0)p.mode="";else ShellHit(p,p.x,p.y,HideRadius(p),p.hits,false);}
                if(p.mode=="shellthrow"){
                    p.vx=p.vy=0;p.modeTime-=dt;
                    if(!p.shellFired&&p.modeTime<=.15f){float fx=p.fx,fy=p.fy;if(Mathf.Abs(fx)<.32f)fx=(fx<0?-1:1)*.32f;if(Mathf.Abs(fy)<.32f)fy=(fy<0?-1:1)*.32f;var n=Unit(fx,fy);State.shells.Add(new ShellState{id=++State.eventId,owner=p.id,side=p.side,x=Mathf.Clamp(p.x+p.fx*60,152,1248),y=Mathf.Clamp(p.y+p.fy*60,127,633),vx=n.x*1800,vy=n.y*1800});p.shellAway=4.35f;p.shellFired=true;}
                    if(p.modeTime<=0)p.mode="";
                }
            }
            foreach(var s in State.shells){
                var owner=State.players.Find(p=>p.id==s.owner&&!p.forfeited);if(owner==null){s.life=0;continue;}
                float travel=Mathf.Min(dt,s.life);int steps=Mathf.Max(1,Mathf.CeilToInt(new Vector2(s.vx,s.vy).magnitude*travel/12));
                for(int i=0;i<steps;i++){
                    s.x+=s.vx*travel/steps;s.y+=s.vy*travel/steps;bool bounce=false;
                    if(s.x<152||s.x>1248){s.x=s.x<152?304-s.x:2496-s.x;s.vx=-s.vx;bounce=true;}
                    if(s.y<127||s.y>633){s.y=s.y<127?254-s.y:1266-s.y;s.vy=-s.vy;bounce=true;}
                    if(bounce)ShellEffect("turtle_bounce",s.x<164?80:s.x>1236?1320:s.x,s.y<139?55:s.y>621?705:s.y,s.side);ShellHit(owner,s.x,s.y,72,s.hits,true);
                }
                s.life-=dt;if(s.life<=0)owner.shellAway=.35f;
            }
            State.shells.RemoveAll(s=>s.life<=0);
        }
    }
}
