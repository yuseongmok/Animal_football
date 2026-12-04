using System;
using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball {
 [Serializable] public class VortexState {public int id,side;public string owner;public float x,y,fx,fy,life;public bool holding;}
 [Serializable] public class StarMeteorState {public int id,side,road;public string owner;public float x,y,life;}
 [Serializable] public class RainbowState {public int id,side;public string owner;public float x,y,fx,fy,life,length,backLength,meteorTimer;}
 public sealed partial class ArenaSimulation {
  public static float RainbowLength(float x,float y,float fx,float fy){float tx=Mathf.Abs(fx)>.001f?((fx>0?1320:80)-x)/fx:float.PositiveInfinity,ty=Mathf.Abs(fy)>.001f?((fy>0?705:55)-y)/fy:float.PositiveInfinity;return Mathf.Max(0,Mathf.Min(tx,ty));}
  public static bool OnRainbow(MatchState g,PlayerState p)=>OnRainbowAt(g,p,p.x,p.y);
  public static bool OnRainbowAt(MatchState g,PlayerState p,float x,float y){if(p.forfeited)return false;foreach(var r in g.rainbows){if(r.life<=0||!g.players.Exists(o=>o.id==r.owner&&!o.forfeited)||!(r.owner==p.id||g.mode=="teams"&&r.side%2==p.side%2))continue;if(x>=80&&x<=1320&&y>=55&&y<=705&&Mathf.Abs(y-r.y)<=225)return true;}return false;}
  void UnicornEffect(string type,float x,float y,int side){Effect(type,x,y);var e=State.effects[State.effects.Count-1];e.side=side;e.life=.35f;}
  void UpdateUnicorns(float dt){var g=State;
   foreach(var p in g.players){if(p.animal!="unicorn"||p.forfeited)continue;
    if(p.mode=="star_cast"||p.mode=="rainbow_cast"){bool rainbow=p.mode=="rainbow_cast";p.modeTime-=dt;p.vx=p.vy=0;if(p.stun>0&&!rainbow){p.mode="";continue;}
     if(!p.starFired&&p.modeTime<=(rainbow?.28f:.18f)){p.starFired=true;
      if(rainbow)g.rainbows.Add(new RainbowState{id=++g.eventId,owner=p.id,side=p.side,x=p.x,y=p.y,fx=1,fy=0,length=1320-p.x,backLength=p.x-80,meteorTimer=.2f,life=6});
      else g.vortices.Add(new VortexState{id=++g.eventId,owner=p.id,side=p.side,x=Mathf.Clamp(p.x+p.fx*55,155,1245),y=Mathf.Clamp(p.y+p.fy*55,130,630),fx=p.fx,fy=p.fy,life=1.2f});
      UnicornEffect(rainbow?"rainbow_open":"star_launch",p.x,p.y,p.side);
     }if(p.modeTime<=0)p.mode="";
    }
   }
   foreach(var s in g.vortices){var owner=g.players.Find(p=>p.id==s.owner&&!p.forfeited);string key="vortex:"+s.id;s.life-=dt;
    if(owner!=null&&!s.holding&&s.life>0){int steps=Mathf.Max(1,Mathf.CeilToInt(380*dt/15));for(int k=0;k<steps&&!s.holding;k++){
     s.x=Mathf.Clamp(s.x+s.fx*380*dt/steps,155,1245);s.y=Mathf.Clamp(s.y+s.fy*380*dt/steps,130,630);
     foreach(var q in g.players){if(!Hostile(owner,q)||q.forfeited||!AvailableForElephant(q)||Distance(q.x,q.y,s.x,s.y)>98.4f)continue;q.grabbedBy=key;q.vx=q.vy=q.runSpeed=q.tumble=q.thrownTime=0;if(q.mode!="charge"){q.mode="";q.modeTime=0;}s.holding=true;}
     var b=g.ball;if(string.IsNullOrEmpty(b.held)&&b.flight==null&&b.z<=0&&Distance(b.x,b.y,s.x,s.y)<=103.2f){b.held=key;b.vx=b.vy=0;b.lastTouch=owner.side;s.holding=true;}
     if(s.holding){s.life=.7f;UnicornEffect("star_catch",s.x,s.y,s.side);}
    }}
    int slot=0;foreach(var q in g.players){if(q.grabbedBy!=key)continue;
     if(owner==null||s.life<=0||q.forfeited){q.grabbedBy=null;q.lift=0;q.stun=owner!=null?.4f:0;q.vx=q.vy=0;if(owner!=null&&!q.forfeited){float a=UnityEngine.Random.value*Mathf.PI*2;q.vx=Mathf.Cos(a)*700;q.vy=Mathf.Sin(a)*700;q.tumble=.45f;q.knockGuard=.65f;q.impactId=++g.eventId;UnicornEffect("star_release",q.x,q.y,s.side);}}
     else{float a=g.clock*13+slot++*2.1f;q.x=s.x+Mathf.Cos(a)*32;q.y=s.y+Mathf.Sin(a)*22;q.vx=q.vy=0;q.lift=20;q.stun=.1f;}
    }
    var ball=g.ball;if(ball.held==key){if(owner==null||s.life<=0){ball.held=null;ball.z=0;ball.vx=ball.vy=0;if(owner!=null){float a=UnityEngine.Random.value*Mathf.PI*2;ball.vx=Mathf.Cos(a)*950;ball.vy=Mathf.Sin(a)*950;UnicornEffect("star_release",ball.x,ball.y,s.side);}}
     else{float a=g.clock*13+slot*2.1f;ball.x=s.x+Mathf.Cos(a)*32;ball.y=s.y+Mathf.Sin(a)*22;ball.vx=ball.vy=0;}}
    if(owner==null)s.life=0;
   }
   g.vortices.RemoveAll(s=>s.life<=0);foreach(var r in g.rainbows){r.life-=dt;r.meteorTimer-=dt;if(r.life>.35f&&r.meteorTimer<=0&&g.players.Exists(p=>p.id==r.owner&&!p.forfeited)){r.meteorTimer+=.3f;for(int attempt=0;attempt<16;attempt++){float x=UnityEngine.Random.Range(108f,1292f),y=UnityEngine.Random.Range(Mathf.Max(83,r.y-200),Mathf.Min(677,r.y+200));if(x<108||x>1292||y<83||y>677)continue;g.starMeteors.Add(new StarMeteorState{id=++g.eventId,road=r.id,owner=r.owner,side=r.side,x=x,y=y,life=.32f});break;}}}
   foreach(var s in g.starMeteors){var p=g.players.Find(p=>p.id==s.owner&&!p.forfeited);if(p==null||!g.rainbows.Exists(r=>r.id==s.road&&r.life>0)){s.life=0;continue;}s.life-=dt;if(s.life>0)continue;bool hit=false;
    foreach(var q in g.players){if(!Hostile(p,q)||q.forfeited||!AvailableForElephant(q)||Distance(q.x,q.y,s.x,s.y)>89)continue;hit=true;float d=Distance(q.x,q.y,s.x,s.y),fx=d>.01f?(q.x-s.x)/d:p.fx,fy=d>.01f?(q.y-s.y)/d:p.fy;q.vx=fx*700;q.vy=fy*700;q.runSpeed=0;q.stun=Mathf.Max(q.stun,.8f);q.knockGuard=.25f;q.impactId=++g.eventId;if(q.mode!="charge"){q.mode="";q.modeTime=0;}}
    var b=g.ball;if(string.IsNullOrEmpty(b.held)&&b.flight==null&&b.z<=0&&Distance(b.x,b.y,s.x,s.y)<=93){hit=true;float d=Distance(b.x,b.y,s.x,s.y);b.vx=(d>.01f?(b.x-s.x)/d:p.fx)*900;b.vy=(d>.01f?(b.y-s.y)/d:p.fy)*900;b.lastTouch=p.side;}
    UnicornEffect("star_meteor",s.x,s.y,s.side);g.effects[g.effects.Count-1].quality=hit?"hit":"ground";
   }g.starMeteors.RemoveAll(s=>s.life<=0);g.rainbows.RemoveAll(r=>r.life<=0||!g.players.Exists(p=>p.id==r.owner&&!p.forfeited));
  }
 }
}
