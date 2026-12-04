using UnityEngine;
namespace AnimalFootball
{
    public sealed partial class ArenaSimulation
    {
        public const float RoarRadius=480;
        void TrexAim(PlayerState p){var n=new Vector2(p.input.x,p.input.y);if(n.magnitude>.05f){n.Normalize();p.fx=n.x;p.fy=n.y;}}
        void SpitTrex(PlayerState p,bool launch=true){TrexAim(p);var q=State.players.Find(q=>q.id==p.grabTarget&&q.grabbedBy==p.id);
            if(q!=null){q.grabbedBy=null;q.lift=0;q.x=Mathf.Clamp(p.x+p.fx*65,104,1296);q.y=Mathf.Clamp(p.y+p.fy*65,79,681);q.vx=launch?p.fx*1140:0;q.vy=launch?p.fy*1140:0;q.stun=launch?.85f:.15f;q.tumble=launch?.7f:0;q.knockGuard=launch?.9f:.2f;q.runSpeed=0;if(launch)q.impactId=++State.eventId;}
            p.grabTarget=null;p.grabHold=0;if(launch){p.mode="mawspit";p.modeTime=.24f;}else if(p.mode=="mawhold")p.mode="";
        }
        void TrexEffect(string type,PlayerState p,float life){Effect(type,p.x,p.y);var e=State.effects[State.effects.Count-1];e.side=p.side;e.life=life;}
        void Roar(PlayerState p){
            foreach(var q in State.players){if(!Hostile(p,q)||q.forfeited||!AvailableForElephant(q))continue;float d=Distance(q.x,q.y,p.x,p.y);if(d>RoarRadius)continue;float near=1-d/RoarRadius;var n=d>1?Unit(q.x-p.x,q.y-p.y):new Vector2(p.fx,p.fy);q.vx=n.x*(350+1450*near);q.vy=n.y*(350+1450*near);q.stun=.25f+near*1.55f;q.tumble=.3f+near*.5f;q.knockGuard=1;q.runSpeed=0;q.impactId=++State.eventId;if(q.mode!="charge"){q.mode="";q.modeTime=0;}}
            var b=State.ball;float dist=Distance(b.x,b.y,p.x,p.y);if(b.z<=0&&string.IsNullOrEmpty(b.held)&&b.flight==null&&dist<=RoarRadius){var n=dist>1?Unit(b.x-p.x,b.y-p.y):new Vector2(p.fx,p.fy);float power=350+1000*(1-dist/RoarRadius);b.vx=n.x*power;b.vy=n.y*power;b.lastTouch=p.side;}TrexEffect("trex_roar",p,.7f);
        }
        void UpdateTrexes(float dt){foreach(var p in State.players){if(p.animal!="trex")continue;
            if(p.forfeited||p.stun>0||!string.IsNullOrEmpty(p.grabbedBy)||!string.IsNullOrEmpty(p.carriedBy)||!string.IsNullOrEmpty(p.pulledBy)){SpitTrex(p,false);if(p.mode.StartsWith("maw"))p.mode="";continue;}
            if(p.mode!="mawhold"&&!string.IsNullOrEmpty(p.grabTarget))SpitTrex(p,false);
            if(p.mode=="mawrun"){
                p.vx=p.vy=0;int steps=Mathf.Max(1,Mathf.CeilToInt(620*dt/10));
                for(int i=0;i<steps&&p.mode=="mawrun";i++){p.x=Mathf.Clamp(p.x+p.fx*620*dt/steps,104,1296);p.y=Mathf.Clamp(p.y+p.fy*620*dt/steps,79,681);PlayerState target=null;float best=float.MaxValue;
                    foreach(var q in State.players){float d=Distance(q.x,q.y,p.x,p.y);if(!Hostile(p,q)||q.forfeited||!AvailableForElephant(q)||Distance(q.x,q.y,p.x+p.fx*28,p.y+p.fy*28)>=55||d>=best)continue;target=q;best=d;}
                    if(target!=null){var q=target;p.grabTarget=q.id;p.grabHold=1;p.mode="mawhold";p.modeTime=1;q.grabbedBy=p.id;q.vx=q.vy=q.runSpeed=q.tumble=0;if(q.mode!="charge")q.mode="";if(State.ball.held==q.id){State.ball.held=null;State.ball.z=0;}TrexEffect("trex_bite",p,.3f);}
                }if(p.mode=="mawrun"){p.modeTime-=dt;if(p.modeTime<=0)p.mode="";}
            }
            if(p.mode=="mawhold"){p.vx=p.vy=0;TrexAim(p);var q=State.players.Find(q=>q.id==p.grabTarget&&q.grabbedBy==p.id);if(q==null||q.forfeited){SpitTrex(p,false);continue;}q.x=p.x;q.y=p.y;q.stun=.1f;q.vx=q.vy=0;p.grabHold-=dt;p.modeTime=p.grabHold;if(p.grabHold<=0)SpitTrex(p);}
            else if(p.mode=="mawspit"){p.modeTime-=dt;if(p.modeTime<=0)p.mode="";}
            else if(p.mode=="roar"){p.vx=p.vy=0;float before=p.modeTime;p.modeTime-=dt;if(before>.48f&&p.modeTime<=.48f)Roar(p);if(p.modeTime<=0)p.mode="";}
        }}
    }
}
