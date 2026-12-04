using System;
using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball {
 [Serializable] public class FoxCloneState {public int id,side;public string owner;public float x,y,fx,fy,life=.6f;[NonSerialized] public HashSet<string> hits=new HashSet<string>();}
 [Serializable] public class FoxBallState {public int id;public float x,y,vx,vy;public bool active=true;}
 [Serializable] public class FoxTrickState {public int id,side,slot;public string owner;public float life=6,mix=.75f,angle,cx,cy;public List<FoxBallState> fakes=new List<FoxBallState>();}
 public sealed partial class ArenaSimulation {
  void CastAfterimage(PlayerState p){p.stealth=1.2f;State.foxClones.Add(new FoxCloneState{id=++State.eventId,owner=p.id,side=p.side,x=p.x,y=p.y,fx=p.fx,fy=p.fy});}
  void ClearFoxTrick(){if(State.ball.held=="foxmix")State.ball.held=null;State.foxTrick=null;}
  void StartFoxTrick(PlayerState p){ClearFoxTrick();var b=State.ball;p.mode="fox_magic";p.modeTime=.8f;var s=new FoxTrickState{id=++State.eventId,owner=p.id,side=p.side,angle=UnityEngine.Random.Range(0,Mathf.PI*2),slot=UnityEngine.Random.Range(0,3),cx=Mathf.Clamp(b.x,220,1180),cy=Mathf.Clamp(b.y,195,565)};
   for(int i=0;i<2;i++)s.fakes.Add(new FoxBallState{id=i,x=b.x,y=b.y});State.foxTrick=s;b.held="foxmix";b.vx=b.vy=b.z=0;b.flight=null;
  }
  void FoxEffect(PlayerState p,string type,float x,float y){Effect(type,x,y);var e=State.effects[State.effects.Count-1];e.side=p.side;e.life=.45f;}
  void FoxHit(PlayerState p,PlayerState q,Vector2 dir,float power){if(dir.sqrMagnitude<1)dir=new Vector2(p.fx,p.fy);dir.Normalize();q.vx=dir.x*power;q.vy=dir.y*power;q.stun=q.tumble=.65f;q.knockGuard=.75f;q.runSpeed=0;q.impactId=++State.eventId;if(q.mode!="charge"){q.mode="";q.modeTime=0;}FoxEffect(p,"fox_pop",q.x,q.y);}
  void UpdateFoxes(float dt){
   foreach(var p in State.players)p.stealth=p.forfeited?0:Mathf.Max(0,p.stealth-dt);
   foreach(var c in State.foxClones){var p=State.players.Find(p=>p.id==c.owner&&!p.forfeited);if(p==null){c.life=0;continue;}c.life-=dt;int steps=Mathf.Max(1,Mathf.CeilToInt(850*dt/12));
    for(int i=0;i<steps;i++){c.x+=c.fx*850*dt/steps;c.y+=c.fy*850*dt/steps;
     foreach(var q in State.players)if(Hostile(p,q)&&!q.forfeited&&AvailableForElephant(q)&&!c.hits.Contains(q.id)&&Distance(q.x,q.y,c.x,c.y)<54){c.hits.Add(q.id);FoxHit(p,q,new Vector2(c.fx,c.fy),780);}
     var b=State.ball;if(!c.hits.Contains("ball")&&b.z<=0&&string.IsNullOrEmpty(b.held)&&b.flight==null&&Distance(b.x,b.y,c.x,c.y)<58){c.hits.Add("ball");b.vx=c.fx*1000;b.vy=c.fy*1000;b.lastTouch=p.side;FoxEffect(p,"fox_pop",b.x,b.y);}
     if(c.x<104||c.x>1296||c.y<79||c.y>681){c.life=0;break;}
    }
   }State.foxClones.RemoveAll(c=>c.life<=0);
   var s=State.foxTrick;if(s==null)return;var owner=State.players.Find(p=>p.id==s.owner&&!p.forfeited);s.life-=dt;if(owner==null||s.life<=0){ClearFoxTrick();return;}
   if(s.mix>0){s.mix=Mathf.Max(0,s.mix-dt);float age=.75f-s.mix,r=85*Mathf.Min(1,age/.18f);int j=0;
    for(int i=0;i<3;i++){float angle=s.angle+i*Mathf.PI*2/3+age*16,x=s.cx+Mathf.Cos(angle)*r,y=s.cy+Mathf.Sin(angle)*r,vx=Mathf.Cos(angle)*300,vy=Mathf.Sin(angle)*300;if(i==s.slot){State.ball.x=x;State.ball.y=y;State.ball.vx=vx;State.ball.vy=vy;}else{var f=s.fakes[j++];f.x=x;f.y=y;f.vx=vx;f.vy=vy;}}
    if(s.mix==0)State.ball.held=null;return;
   }
   foreach(var f in s.fakes){if(!f.active)continue;f.x+=f.vx*dt;f.y+=f.vy*dt;f.vx*=Mathf.Exp(-.65f*dt);f.vy*=Mathf.Exp(-.65f*dt);
    if(f.x<108||f.x>1292){f.x=Mathf.Clamp(f.x,108,1292);f.vx=f.x<=108?Mathf.Abs(f.vx)*.9f:-Mathf.Abs(f.vx)*.9f;}
    if(f.y<83||f.y>677){f.y=Mathf.Clamp(f.y,83,677);f.vy=f.y<=83?Mathf.Abs(f.vy)*.9f:-Mathf.Abs(f.vy)*.9f;}
    if(State.players.Exists(q=>Hostile(owner,q)&&!q.forfeited&&Distance(q.x,q.y,f.x,f.y)<52)){f.active=false;FoxEffect(owner,"fox_burst",f.x,f.y);foreach(var q in State.players)if(Hostile(owner,q)&&!q.forfeited&&AvailableForElephant(q)&&Distance(q.x,q.y,f.x,f.y)<90)FoxHit(owner,q,new Vector2(q.x-f.x,q.y-f.y),850);}
   }if(s.fakes.TrueForAll(f=>!f.active))ClearFoxTrick();
  }
 }
}
