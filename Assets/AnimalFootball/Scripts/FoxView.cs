using UnityEngine;
namespace AnimalFootball {
 public sealed class FoxView:MonoBehaviour {
  public Sprite[] poses;public SpriteRenderer body;ArenaController arena;PlayerState player;MatchState match;SpriteRenderer clone;int cloneId;float lastClock;
  public static bool Ally(MatchState m,int side,int viewer)=>side==viewer||(m.mode=="teams"&&side%2==viewer%2);
  public static bool Hidden(MatchState m,PlayerState p,int viewer)=>p.stealth>0&&!Ally(m,p.side,viewer);
  void Ensure(){if(arena!=null)return;arena=FindFirstObjectByType<ArenaController>();if(arena.GetComponent<FoxTrickView>()==null)arena.gameObject.AddComponent<FoxTrickView>();var go=new GameObject("Fox physical afterimage");go.transform.SetParent(arena.effectsRoot,false);clone=go.AddComponent<SpriteRenderer>();clone.sharedMaterial=arena.spriteMaterial;clone.sprite=poses[2];clone.enabled=false;}
  public void Present(PlayerState p,MatchState m){player=p;match=m;Render();}
  void LateUpdate(){if(player!=null)Render();}
  void OnDestroy(){if(clone!=null)Destroy(clone.gameObject);}
  void Render(){Ensure();var p=player;var m=match;bool active=arena.InMatch&&m.phase=="playing"&&m.goalDelay<=0;
   var motion=body.transform.parent;motion.localScale=Vector3.one;motion.localPosition=Vector3.zero;motion.localRotation=Quaternion.identity;
   int pose=p.mode=="fox_magic"?3:p.stealth>1.04f?1:p.runSpeed>0?2:0;body.sprite=poses[pose];float step=Mathf.Sin(m.clock*16),moving=p.runSpeed>0&&p.stun<=0?1:0;
   body.transform.localScale=new Vector3(.75f*(1+step*.02f*moving),.75f*(1-step*.025f*moving),1);body.transform.localPosition=new Vector3(0,Mathf.Abs(step)*.07f*moving,0);body.transform.localRotation=Quaternion.Euler(0,0,-step*2*moving);
   body.color=new Color(1,1,1,p.stealth>0?.3f:1);
   if(m.clock<lastClock)cloneId=0;lastClock=m.clock;var c=active?m.foxClones.Find(v=>v.owner==p.id):null;clone.enabled=c!=null;
   if(c!=null){clone.transform.position=ArenaSimulation.World(c.x,c.y);clone.transform.localScale=new Vector3(c.fx<0?-.75f:.75f,.75f,1);clone.sortingOrder=100+Mathf.RoundToInt(c.y);clone.color=new Color(1,.85f,.65f,Mathf.Clamp01(c.life/.12f)*.9f);if(c.id!=cloneId){cloneId=c.id;UISound.Cue("fox_clone");}}
  }
 }
 public sealed class FoxTrickView:MonoBehaviour {
  ArenaController arena;readonly SpriteRenderer[] balls=new SpriteRenderer[2],shadows=new SpriteRenderer[2];SpriteRenderer realRing;TurtleImpactFX impacts;int eventId,trickId;float lastClock;
  void Start(){arena=GetComponent<ArenaController>();
   SpriteRenderer Make(string name,Sprite sprite,int order){var go=new GameObject(name);go.transform.SetParent(arena.effectsRoot,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sharedMaterial=arena.spriteMaterial;r.sortingOrder=order;r.enabled=false;return r;}
   for(int i=0;i<2;i++){balls[i]=Make("Illusion ball "+i,arena.ballGraphic.GetComponent<SpriteRenderer>().sprite,1200);shadows[i]=Make("Illusion shadow "+i,arena.circleSprite,3);}
   realRing=Make("Ally-only true ball",arena.ringSprite,40);var fx=new GameObject("Fox impact pool");fx.transform.SetParent(arena.effectsRoot,false);impacts=fx.AddComponent<TurtleImpactFX>();impacts.Init(arena);
  }
  void LateUpdate(){if(arena==null||realRing==null)return;var m=arena.Match;if(m==null)return;bool active=arena.InMatch&&m.phase=="playing"&&m.goalDelay<=0;var s=active?m.foxTrick:null;
   if(m.clock<lastClock){eventId=trickId=0;}lastClock=m.clock;bool changed=s!=null&&trickId!=s.id;
   for(int i=0;i<2;i++){bool show=s!=null&&i<s.fakes.Count&&s.fakes[i].active;balls[i].enabled=shadows[i].enabled=show;if(!show)continue;var f=s.fakes[i];var target=ArenaSimulation.World(f.x,f.y)+Vector3.up*.15f;
    balls[i].transform.position=changed||Vector3.Distance(balls[i].transform.position,target)>=3.6f?target:Vector3.Lerp(balls[i].transform.position,target,1-Mathf.Exp(-35*Time.unscaledDeltaTime));balls[i].transform.localScale=Vector3.one*2;balls[i].transform.localRotation=Quaternion.Euler(0,0,-(f.x+f.y)*2);balls[i].color=Color.white;
    shadows[i].transform.position=balls[i].transform.position+Vector3.down*.23f;shadows[i].transform.localScale=new Vector3(.8f,.3f,1);shadows[i].color=new Color(.1f,.2f,.13f,.4f);
   }
   realRing.enabled=s!=null&&FoxView.Ally(m,s.side,arena.LocalSide);if(realRing.enabled){realRing.transform.position=arena.ballRoot.position;realRing.transform.localScale=Vector3.one*1.45f/arena.ringSprite.bounds.size.x;realRing.color=new Color(.2f,1,.65f,.95f);}
   if(changed){trickId=s.id;UISound.Cue("fox_magic");}
   if(active)foreach(var e in m.effects)if((e.type=="fox_pop"||e.type=="fox_burst")&&e.id>eventId){eventId=e.id;impacts.Burst(e.x,e.y,e.type=="fox_burst",m.clock);UISound.Cue("fox_pop");arena.GetComponent<ArenaFeel>()?.Impact(false,.08f,35);}
   impacts.Render(m.clock,active);
  }
 }
}
