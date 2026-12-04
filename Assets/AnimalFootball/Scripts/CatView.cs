using UnityEngine;
namespace AnimalFootball {
 public sealed class CatView:MonoBehaviour {
  public Sprite[] poses;public Sprite paw;public SpriteRenderer body;
  ArenaController arena;PlayerState player;MatchState match;readonly SpriteRenderer[] punches=new SpriteRenderer[16],trails=new SpriteRenderer[16];readonly int[] ids=new int[16];SpriteRenderer targetRing;TurtleImpactFX impacts;int shotId,eventId;float lastHitSound=-10,lastHitFeel=-10;int hitCount;float lastClock=-1;string previous;
  Vector3 scale=new Vector3(.8f,.8f,1),position;float rotation;
  void Ensure(){if(arena!=null)return;arena=FindFirstObjectByType<ArenaController>();
   SpriteRenderer Make(string name,Sprite s,int order){var go=new GameObject(name);go.transform.SetParent(arena.effectsRoot,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=s;r.sharedMaterial=arena.spriteMaterial;r.sortingOrder=order;r.enabled=false;return r;}
   for(int i=0;i<16;i++){punches[i]=Make("Cat paw projectile",paw,810);trails[i]=Make("Cat punch streak",arena.circleSprite,805);}targetRing=Make("Cat hunt target",arena.ringSprite,40);
   var fx=new GameObject("Cat contact pool");fx.transform.SetParent(arena.effectsRoot,false);impacts=fx.AddComponent<TurtleImpactFX>();impacts.Init(arena);
  }
  public void Present(PlayerState p,MatchState m){player=p;match=m;Render();}
  void LateUpdate(){if(player!=null)Render();}
  void OnDestroy(){foreach(var list in new[]{punches,trails})foreach(var r in list)if(r!=null)Destroy(r.gameObject);if(targetRing!=null)Destroy(targetRing.gameObject);if(impacts!=null)Destroy(impacts.gameObject);}
  void Render(){Ensure();var p=player;var m=match;bool active=arena.InMatch&&m.phase=="playing"&&m.goalDelay<=0;
   bool reset=lastClock<0||m.clock<lastClock;float dt=reset?0:Mathf.Clamp(m.clock-lastClock,0,.05f);lastClock=m.clock;if(reset){shotId=eventId=hitCount=0;lastHitSound=lastHitFeel=-10;scale=new Vector3(.8f,.8f,1);position=Vector3.zero;rotation=0;previous=null;}
   int pose=0;float sx=.8f,sy=.8f,x=0,y=0,angle=0;
   if(p.mode=="cat_hunt"){float age=.36f-p.modeTime;pose=age<.08f?1:2;if(pose==1){sx*=1.07f;sy*=.9f;angle=Mathf.Sin(age*70)*2;}else{float k=Mathf.Clamp01((age-.08f)/.28f);y=Mathf.Sin(k*Mathf.PI)*.28f;angle=-5;sx*=1.06f;}}
   else if(p.mode=="cat_recover"){pose=1;float k=Mathf.Clamp01(p.modeTime/.12f);sx*=1+.08f*k;sy*=1-.1f*k;}
   else if(p.mode=="cat_punch"){float age=1.85f-p.modeTime;pose=age<1.58f?3+(p.catShots%2):age<1.65f?1:5;float pulse=Mathf.Sin(age*Mathf.PI*40);x=pose==5?.1f:.035f*pulse;angle=pose==5?-9:pose==1?8:-3*pulse;sx*=pose==5?1.1f:1+.025f*pulse;sy*=pose==5?.94f:1-.035f*pulse;}
   else if(p.runSpeed>0&&p.stun<=0){float step=Mathf.Sin(m.clock*15);y=Mathf.Abs(step)*.06f;angle=step*2;}
   var motion=body.transform.parent;motion.localScale=Vector3.one;motion.localPosition=Vector3.zero;motion.localRotation=Quaternion.identity;body.sprite=poses[pose];float blend=reset?1:1-Mathf.Exp(-35*dt);scale=Vector3.Lerp(scale,new Vector3(sx,sy,1),blend);position=Vector3.Lerp(position,new Vector3(x,y,0),blend);rotation=Mathf.LerpAngle(rotation,angle,blend);body.transform.localScale=scale;body.transform.localPosition=position;body.transform.localRotation=Quaternion.Euler(0,0,rotation);
   var target=p.mode=="cat_hunt"?m.players.Find(q=>q.id==p.huntTarget):null;targetRing.enabled=active&&target!=null&&p.side==arena.LocalSide;if(targetRing.enabled){targetRing.transform.position=ArenaSimulation.World(target.x,target.y);targetRing.transform.localScale=Vector3.one*1.15f/arena.ringSprite.bounds.size.x;targetRing.color=new Color(1,.5f,.7f,.7f);}
   int slot=0;if(active)foreach(var s in m.catPaws){if(s.owner!=p.id||slot>=16)continue;int i=slot++;var at=ArenaSimulation.World(s.x,s.y)+Vector3.up*.2f;float degrees=Mathf.Atan2(-s.fy,s.fx)*Mathf.Rad2Deg;
    punches[i].enabled=trails[i].enabled=true;punches[i].transform.position=ids[i]!=s.id?at:Vector3.Lerp(punches[i].transform.position,at,1-Mathf.Exp(-40*Time.unscaledDeltaTime));ids[i]=s.id;
    punches[i].transform.localScale=Vector3.one*(s.big?2.2f:1.05f)/paw.bounds.size.x;punches[i].transform.localRotation=Quaternion.Euler(0,0,degrees-90);punches[i].color=new Color(1,1,1,Mathf.Clamp01(s.life/.08f));
    trails[i].transform.position=punches[i].transform.position-new Vector3(s.fx,-s.fy,0)*.55f;trails[i].transform.localScale=new Vector3(s.big?1.5f:.85f,s.big?.28f:.12f,1);trails[i].transform.localRotation=Quaternion.Euler(0,0,degrees);trails[i].color=new Color(1,.55f,.72f,.3f*Mathf.Clamp01(s.life/.08f));
    if(s.id>shotId){shotId=s.id;UISound.Cue(s.big?"cat_finish":"cat_paw");}
   }for(int i=slot;i<16;i++)punches[i].enabled=trails[i].enabled=false;
   if(active)foreach(var e in m.effects)if(e.side==p.side&&e.id>eventId&&(e.type=="cat_hunt"||e.type=="cat_tap"||e.type=="cat_finish")){eventId=e.id;bool tap=e.type=="cat_tap",finish=e.type=="cat_finish";float offset=tap?(e.id%3-1)*10:0;impacts.Burst(e.x+offset,e.y-22+(tap?(e.id%2)*12:0),finish,m.clock,tap?.42f:1.3f);
     if(tap&&m.clock-lastHitSound>=.065f){lastHitSound=m.clock;UISound.Cue("cat_hit"+(hitCount++%3));}
     bool involved=p.side==arena.LocalSide||m.players.Exists(q=>q.id==e.targetId&&q.side==arena.LocalSide);
     if(involved&&(finish||tap&&m.clock-lastHitFeel>=.2f)){lastHitFeel=m.clock;arena.GetComponent<ArenaFeel>().Impact(true,finish?.25f:.035f,finish?85:12);}
     if(finish)UISound.Cue("cat_finish");}
   impacts.Render(m.clock,active);if(active&&p.mode=="cat_hunt"&&previous!=p.mode)UISound.Cue("cat_hunt");previous=p.mode;
  }
 }
}
