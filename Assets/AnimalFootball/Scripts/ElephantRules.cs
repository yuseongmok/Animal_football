using UnityEngine;
namespace AnimalFootball
{
    public sealed partial class ArenaSimulation
    {
        public const float ElephantRadius=145, ElephantGrabRange=180, ElephantGrabDuration=1.45f, ElephantAimDuration=4;
        public static bool ElephantAir(PlayerState p)=>p.mode=="eleaim"||p.mode=="eledive";
        public static V2 ElephantTarget(PlayerState p,float x,float y)
        {
            return new V2(Mathf.Clamp(x,Left+24,Right-24),Mathf.Clamp(y,Top+24,Bottom-24));
        }
        void ElephantDive(PlayerState p){p.aim=ElephantTarget(p,p.aim.x,p.aim.y);p.leapX=p.x;p.leapY=p.y;p.mode="eledive";p.modeTime=.42f;p.ultGuard=.85f;Motion(p,"Kick");}
        bool AvailableForElephant(PlayerState q)=>q.ultGuard<=0&&q.knockGuard<=0&&string.IsNullOrEmpty(q.carriedBy)&&string.IsNullOrEmpty(q.pulledBy)&&string.IsNullOrEmpty(q.grabbedBy);
        void ReleaseTrunk(PlayerState p,bool launch=false)
        {
            var q=State.players.Find(q=>q.id==p.grabTarget&&q.grabbedBy==p.id);
            if(q!=null){q.grabbedBy=null;q.lift=0;q.stun=Mathf.Max(q.stun,launch?1.3f:.15f);q.vx=launch?p.fx*625:0;q.vy=launch?p.fy*625:0;
                if(launch){q.tumble=.55f;q.knockGuard=1.3f;q.thrownTime=1;q.throwOwner=p.id;q.throwX=q.x;q.throwY=q.y;q.throwHits.Clear();q.impactId=++State.eventId;q.runSpeed=0;if(q.mode!="charge")q.mode="";Motion(q,"Hit");}}
            p.grabTarget=null;
        }
        void ElephantSlam(PlayerState p)
        {
            foreach(var q in State.players){if(!Hostile(p,q)||!AvailableForElephant(q)||Distance(q.x,q.y,p.x,p.y)>ElephantRadius+25)continue;
                var delta=new Vector2(q.x-p.x,q.y-p.y);var n=delta.magnitude>1?delta.normalized:new Vector2(p.fx,p.fy);
                q.vx=n.x*1150;q.vy=n.y*1150;q.stun=1.1f;q.tumble=.55f;q.knockGuard=1.2f;q.impactId=++State.eventId;q.runSpeed=0;if(q.mode!="charge"){q.mode="";q.modeTime=0;}Motion(q,"Hit");
            }
            var b=State.ball;if(b.z<=0&&string.IsNullOrEmpty(b.held)&&b.flight==null&&Distance(b.x,b.y,p.x,p.y)<=ElephantRadius+BallRadius){var delta=new Vector2(b.x-p.x,b.y-p.y);var n=delta.magnitude>1?delta.normalized:new Vector2(p.fx,p.fy);b.vx=n.x*1050;b.vy=n.y*1050;b.lastTouch=p.side;}
            Effect("elephant_slam",p.x,p.y);var e=State.effects[State.effects.Count-1];e.side=p.side;e.life=.65f;
        }
        void UpdateElephants(float dt)
        {
            foreach(var p in State.players){
                if(p.animal!="elephant")continue;
                if(p.forfeited){ReleaseTrunk(p);p.lift=0;p.thrownTime=0;continue;}
                if(p.mode=="trunk"){
                    if(p.stun>0||!string.IsNullOrEmpty(p.grabbedBy)||!string.IsNullOrEmpty(p.pulledBy)||!string.IsNullOrEmpty(p.carriedBy)){ReleaseTrunk(p);p.mode="";p.modeTime=0;continue;}
                    float age=ElephantGrabDuration-p.modeTime;
                    if(!string.IsNullOrEmpty(p.grabTarget)&&new Vector2(p.input.x,p.input.y).magnitude>.05f){var n=Unit(p.input.x,p.input.y);p.fx=n.x;p.fy=n.y;}
                    if(!p.grabChecked&&age>=.18f){
                        p.grabChecked=true;PlayerState nearest=null;float best=ElephantGrabRange+1;
                        foreach(var q in State.players){if(!Hostile(p,q)||!AvailableForElephant(q))continue;float dx=q.x-p.x,dy=q.y-p.y,d=Distance(q.x,q.y,p.x,p.y);
                            if(d<=ElephantGrabRange&&dx*p.fx+dy*p.fy>=d*.5f&&d<best){nearest=q;best=d;}}
                        if(nearest!=null){p.grabTarget=nearest.id;p.grabHold=1;p.grabX=nearest.x;p.grabY=nearest.y;nearest.grabbedBy=p.id;nearest.stun=.1f;nearest.vx=nearest.vy=nearest.runSpeed=0;
                            if(State.ball.held==nearest.id){State.ball.held=null;State.ball.z=0;}}
                    }
                    if(!string.IsNullOrEmpty(p.grabTarget)){
                        var q=State.players.Find(q=>q.id==p.grabTarget&&q.grabbedBy==p.id);
                        if(q==null||q.forfeited||q.ultGuard>0)ReleaseTrunk(p);
                        else{float k=Mathf.Clamp01((age-.18f)/.28f),ease=k*k*(3-2*k);q.x=Mathf.Clamp(Mathf.Lerp(p.grabX,p.x+p.fx*62,ease),Left+24,Right-24);q.y=Mathf.Clamp(Mathf.Lerp(p.grabY,p.y+p.fy*62,ease),Top+24,Bottom-24);q.lift=65*Mathf.Sin(k*Mathf.PI*.5f);q.stun=.1f;q.vx=q.vy=0;
                            p.grabHold=Mathf.Max(0,p.grabHold-dt);if(p.grabHold<=0){ReleaseTrunk(p,true);Effect("elephant_throw",q.x,q.y,Mathf.Atan2(p.fy,p.fx));}}
                    }
                    p.modeTime-=dt;if(p.modeTime<=0){ReleaseTrunk(p);p.mode="";}
                }else{
                    ReleaseTrunk(p);
                    if(p.mode=="eleaim"){p.modeTime-=dt;p.aim=ElephantTarget(p,p.aim.x+p.input.x*650*dt,p.aim.y+p.input.y*650*dt);p.lift=100*Mathf.Min(1,(ElephantAimDuration-p.modeTime)/.3f);if(p.modeTime<=0)ElephantDive(p);}
                    else if(p.mode=="eledive"){p.modeTime-=dt;float k=Mathf.Clamp01(1-p.modeTime/.42f),ease=k*k;p.x=Mathf.Lerp(p.leapX,p.aim.x,ease);p.y=Mathf.Lerp(p.leapY,p.aim.y,ease);p.lift=100*(1-ease);
                        if(p.modeTime<=0){p.lift=0;p.mode="elerecover";p.modeTime=.32f;ElephantSlam(p);}}
                    else if(p.mode=="elerecover"){p.modeTime-=dt;if(p.modeTime<=0)p.mode="";}
                    else if(string.IsNullOrEmpty(p.grabbedBy)&&p.thrownTime<=0)p.lift=0;
                }
            }
            foreach(var q in State.players)if(!string.IsNullOrEmpty(q.grabbedBy)&&!q.grabbedBy.StartsWith("vortex:")&&!State.players.Exists(p=>p.id==q.grabbedBy&&!p.forfeited&&(p.mode=="trunk"||p.mode=="mawhold")&&p.grabTarget==q.id)){q.grabbedBy=null;q.lift=0;}
        }

        void UpdateThrownPlayers(float dt)
        {
            foreach(var body in State.players){
                if(body.thrownTime<=0)continue;
                var owner=State.players.Find(p=>p.id==body.throwOwner&&!p.forfeited);
                if(owner==null||body.forfeited||!string.IsNullOrEmpty(body.grabbedBy)||!string.IsNullOrEmpty(body.carriedBy)||!string.IsNullOrEmpty(body.pulledBy)){body.thrownTime=body.lift=0;continue;}
                var from=new Vector2(body.throwX,body.throwY);var delta=new Vector2(body.x,body.y)-from;float dd=delta.sqrMagnitude;var n=new Vector2(body.vx,body.vy);n=n.magnitude>0?n.normalized:new Vector2(owner.fx,owner.fy);
                bool Contact(float x,float y,float radius){var point=new Vector2(x,y);float t=dd>0?Mathf.Clamp01(Vector2.Dot(point-from,delta)/dd):0;return Vector2.Distance(point,from+delta*t)<=radius;}
                foreach(var q in State.players){
                    if(q==body||body.throwHits.Contains(q.id)||!Hostile(owner,q)||!AvailableForElephant(q)||!Contact(q.x,q.y,52))continue;
                    body.throwHits.Add(q.id);q.vx=n.x*1100;q.vy=n.y*1100;q.stun=Mathf.Max(q.stun,.75f);q.tumble=.55f;q.knockGuard=.9f;q.impactId=++State.eventId;q.runSpeed=0;if(q.mode!="charge"){q.mode="";q.modeTime=0;}Motion(q,"Hit");
                    Effect("elephant_collision",q.x,q.y);State.effects[State.effects.Count-1].side=owner.side;
                }
                var b=State.ball;if(!body.throwHits.Contains("ball")&&string.IsNullOrEmpty(b.held)&&b.z<=0&&b.flight==null&&Contact(b.x,b.y,56)){
                    body.throwHits.Add("ball");b.vx=n.x*1450;b.vy=n.y*1450;b.lastTouch=owner.side;Effect("elephant_collision",b.x,b.y);State.effects[State.effects.Count-1].side=owner.side;
                }
                body.throwX=body.x;body.throwY=body.y;body.thrownTime=Mathf.Max(0,body.thrownTime-dt);
                if((body.x<=Left+24&&body.vx<0)||(body.x>=Right-24&&body.vx>0)||(body.y<=Top+24&&body.vy<0)||(body.y>=Bottom-24&&body.vy>0))body.thrownTime=0;
                body.lift=body.thrownTime>0?Mathf.Sin((1-body.thrownTime)*Mathf.PI)*32:0;
            }
        }
    }
}
