using System;
using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball {
 [Serializable] public class CatPawState {public int id,side;public string owner;public float x,y,fx,fy,life;public bool big;[NonSerialized]public HashSet<string> hits=new HashSet<string>();}
 public sealed partial class ArenaSimulation {
  public const float CatHuntRange=260;
  bool CatFree(PlayerState q)=>string.IsNullOrEmpty(q.grabbedBy)&&string.IsNullOrEmpty(q.carriedBy)&&string.IsNullOrEmpty(q.pulledBy);
  bool StartCatHunt(PlayerState p){PlayerState target=null;float best=CatHuntRange+.001f;foreach(var q in State.players){if(!Hostile(p,q)||q.forfeited||!CatFree(q))continue;float d=Distance(q.x,q.y,p.x,p.y);if(d<best){best=d;target=q;}}if(target==null)return false;
   p.huntTarget=target.id;p.mode="cat_hunt";p.modeTime=.36f;p.vx=p.vy=0;var n=Unit(target.x-p.x,target.y-p.y);p.fx=n.x;p.fy=n.y;return true;
  }
  static readonly float[] CatLanes={0,-48,24,48,-24};
  void EmitCatPaw(PlayerState p,bool big=false){float lane=big?0:CatLanes[p.catShots%5];State.catPaws.Add(new CatPawState{id=++State.eventId,owner=p.id,side=p.side,x=p.x+p.fx*30-p.fy*lane,y=p.y+p.fy*30+p.fx*lane,fx=p.fx,fy=p.fy,life=big?.45f:.42f,big=big});}
  void CatStun(PlayerState q,float duration){q.vx=q.vy=q.runSpeed=q.tumble=0;q.stun=Mathf.Max(q.stun,duration);if(q.mode!="charge"){q.mode="";q.modeTime=0;}}
  void CatEffect(PlayerState p,string type,float x,float y,float life){Effect(type,x,y);var e=State.effects[State.effects.Count-1];e.side=p.side;e.life=life;}
  void UpdateCats(float dt){
   foreach(var p in State.players){if(p.animal!="cat"||p.forfeited)continue;
    if(p.mode=="cat_hunt"){var q=State.players.Find(q=>q.id==p.huntTarget);if(p.stun>0||q==null||!Hostile(p,q)||q.forfeited||!CatFree(q)){p.mode="";p.huntTarget=null;continue;}p.vx=p.vy=0;p.modeTime-=dt;
     if(p.modeTime<=.28f){float d=Distance(q.x,q.y,p.x,p.y);var n=Unit(q.x-p.x,q.y-p.y);p.fx=n.x;p.fy=n.y;float move=Mathf.Min(Mathf.Max(0,d-48),1100*dt);p.x=Mathf.Clamp(p.x+n.x*move,104,1296);p.y=Mathf.Clamp(p.y+n.y*move,79,681);
      if(Distance(q.x,q.y,p.x,p.y)<=53){if(AvailableForElephant(q)){CatStun(q,.6f);q.impactId=++State.eventId;CatEffect(p,"cat_hunt",q.x,q.y,.35f);}p.mode="cat_recover";p.modeTime=.12f;p.huntTarget=null;}
     }if(p.modeTime<=0){p.mode="";p.huntTarget=null;}
    }else if(p.mode=="cat_punch"){p.vx=p.vy=0;p.modeTime-=dt;float age=1.85f-p.modeTime;while(p.catShots<30&&age>=.1f+p.catShots*.05f){EmitCatPaw(p);p.catShots++;}if(!p.catFinal&&age>=1.65f){EmitCatPaw(p,true);p.catFinal=true;}if(p.modeTime<=0)p.mode="";}
    else if(p.mode=="cat_recover"){p.vx=p.vy=0;p.modeTime-=dt;if(p.modeTime<=0)p.mode="";}
   }
   foreach(var s in State.catPaws){var p=State.players.Find(p=>p.id==s.owner&&!p.forfeited);if(p==null){s.life=0;continue;}float moveTime=Mathf.Min(dt,s.life);s.life-=dt;float speed=s.big?1200:1050;int steps=Mathf.Max(1,Mathf.CeilToInt(speed*moveTime/12));
    for(int i=0;i<steps;i++){s.x+=s.fx*speed*moveTime/steps;s.y+=s.fy*speed*moveTime/steps;
     foreach(var q in State.players){if(s.hits.Contains(q.id)||!Hostile(p,q)||q.forfeited||!AvailableForElephant(q)||Distance(q.x,q.y,s.x,s.y)>(s.big?58:28)+24)continue;s.hits.Add(q.id);
      if(s.big){CatStun(q,.85f);q.vx=s.fx*1250;q.vy=s.fy*1250;q.tumble=.85f;q.knockGuard=.95f;q.impactId=++State.eventId;}else CatStun(q,.18f);
      CatEffect(p,s.big?"cat_finish":"cat_tap",q.x,q.y,s.big?.45f:.16f);var hit=State.effects[State.effects.Count-1];hit.targetId=q.id;hit.angle=Mathf.Atan2(s.fy,s.fx);
     }
     var b=State.ball;if(!s.hits.Contains("ball")&&string.IsNullOrEmpty(b.held)&&b.flight==null&&b.z<=0&&Distance(b.x,b.y,s.x,s.y)<=(s.big?58:28)+28){s.hits.Add("ball");b.vx=s.fx*(s.big?1300:650);b.vy=s.fy*(s.big?1300:650);b.lastTouch=p.side;CatEffect(p,s.big?"cat_finish":"cat_tap",b.x,b.y,s.big?.45f:.16f);}
     if(s.x<80||s.x>1320||s.y<55||s.y>705){s.life=0;break;}
    }
   }State.catPaws.RemoveAll(s=>s.life<=0);
  }
 }
}
