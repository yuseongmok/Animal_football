using UnityEngine;
namespace AnimalFootball
{
    public sealed partial class ArenaSimulation
    {
        bool Hostile(PlayerState p,PlayerState q)=>p.id!=q.id&&!q.forfeited&&!(State.mode=="teams"&&p.side%2==q.side%2);
        void ReleaseHook(PlayerState p,bool launch=false)
        {
            if(p.hookTarget=="ball"&&State.ball.held==p.id){State.ball.held=null;State.ball.vx=launch?-p.fx*1050:0;State.ball.vy=launch?-p.fy*1050:0;State.ball.lastTouch=p.side;}
            var q=State.players.Find(v=>v.id==p.hookTarget&&v.pulledBy==p.id);if(q!=null){q.pulledBy=null;q.stun=Mathf.Max(q.stun,launch?.7f:.15f);q.vx=launch?-p.fx*850:0;q.vy=launch?-p.fy*850:0;if(launch){q.tumble=.55f;q.knockGuard=.7f;q.impactId=++State.eventId;q.runSpeed=0;if(q.mode!="charge")q.mode="";}}
            p.hookTarget=null;
        }
        bool InInk(PlayerState p,float x,float y,float radius){float dx=x-p.x,dy=y-p.y,d=Distance(x,y,p.x,p.y);return d<=300+radius&&dx*p.fx+dy*p.fy>=Mathf.Max(0,d*.6f);}
        void InkBlast(PlayerState p)
        {
            foreach(var q in State.players){if(!Hostile(p,q)||q.ultGuard>0||q.knockGuard>0||!string.IsNullOrEmpty(q.grabbedBy)||!string.IsNullOrEmpty(q.carriedBy)||!string.IsNullOrEmpty(q.pulledBy)||!InInk(p,q.x,q.y,25))continue;
                var n=Unit(q.x-p.x,q.y-p.y);q.vx=n.x*720;q.vy=n.y*720;q.ink=1.5f;q.inkId=++State.eventId;q.stun=Mathf.Max(q.stun,.35f);q.knockGuard=.55f;q.impactId=++State.eventId;q.runSpeed=0;if(q.mode!="charge")q.mode="";
            }
            var b=State.ball;if(b.z<=0&&string.IsNullOrEmpty(b.held)&&b.flight==null&&InInk(p,b.x,b.y,BallRadius)){var n=Unit(b.x-p.x,b.y-p.y);b.vx=n.x*1000;b.vy=n.y*1000;b.lastTouch=p.side;}
            Effect("ink_burst",p.x,p.y,Mathf.Atan2(p.fy,p.fx));
        }
        void UpdateOctopus(float dt)
        {
            foreach(var p in State.players){if(p.animal!="octopus")continue;
                if(p.forfeited||p.stun>0||(p.mode!="hook"&&p.mode!="ink")){ReleaseHook(p);if(p.mode=="hook"){p.mode="";p.modeTime=0;}continue;}
                if(p.mode=="ink"){p.modeTime-=dt;if(!p.inkFired&&p.modeTime<=.48f){p.inkFired=true;InkBlast(p);}if(p.modeTime<=0)p.mode="";continue;}
                float t=.65f-p.modeTime,reach=360*Mathf.Clamp01(t/.22f);
                if(string.IsNullOrEmpty(p.hookTarget)&&t<=.25f){float closest=float.PositiveInfinity;PlayerState target=null;bool ball=false;
                    bool Candidate(float x,float y,float radius){float dx=x-p.x,dy=y-p.y,along=dx*p.fx+dy*p.fy,across=Mathf.Abs(dx*p.fy-dy*p.fx);if(along>=18&&along<=reach+radius&&along<=360&&across<=radius+32&&along<closest){closest=along;return true;}return false;}
                    foreach(var q in State.players)if(Hostile(p,q)&&q.ultGuard<=0&&q.knockGuard<=0&&string.IsNullOrEmpty(q.grabbedBy)&&string.IsNullOrEmpty(q.carriedBy)&&string.IsNullOrEmpty(q.pulledBy)&&Candidate(q.x,q.y,25))target=q;
                    var b=State.ball;if(b.z<=0&&b.flight==null&&string.IsNullOrEmpty(b.held)&&Candidate(b.x,b.y,BallRadius))ball=true;
                    if(ball||target!=null){p.hookTarget=ball?"ball":target.id;p.hookX=ball?b.x:target.x;p.hookY=ball?b.y:target.y;p.hookAt=t;
                        if(ball){b.held=p.id;b.vx=b.vy=0;b.lastTouch=p.side;}else{target.pulledBy=p.id;target.stun=.1f;target.vx=target.vy=target.runSpeed=0;}
                    }
                }
                if(!string.IsNullOrEmpty(p.hookTarget)){bool ball=p.hookTarget=="ball";var q=State.players.Find(v=>v.id==p.hookTarget);var b=State.ball;
                    if(ball?b.held!=p.id:q==null||q.forfeited||q.ultGuard>0||q.pulledBy!=p.id)ReleaseHook(p);
                    else{float k=Mathf.Clamp01((t-p.hookAt)/.28f),ease=k*k*(3-2*k);float x=Mathf.Clamp(Mathf.Lerp(p.hookX,p.x-p.fx*65,ease),Left+28,Right-28),y=Mathf.Clamp(Mathf.Lerp(p.hookY,p.y-p.fy*65,ease),Top+28,Bottom-28);
                        if(ball){b.x=x;b.y=y;b.vx=b.vy=0;}else{q.x=x;q.y=y;q.vx=q.vy=0;q.stun=.1f;}
                        if(k>=1)ReleaseHook(p,true);
                    }
                }
                p.modeTime-=dt;if(p.modeTime<=0){ReleaseHook(p);p.mode="";}
            }
            foreach(var q in State.players)if(!string.IsNullOrEmpty(q.pulledBy)&&!State.players.Exists(p=>p.id==q.pulledBy&&!p.forfeited&&p.mode=="hook"&&p.hookTarget==q.id))q.pulledBy=null;
        }
    }
}
