using UnityEngine;
namespace AnimalFootball
{
    public sealed class TrexView:MonoBehaviour
    {
        public Sprite[] poses;public SpriteRenderer body;
        ArenaController arena;PlayerState player;MatchState match;string previous;
        readonly SpriteRenderer[] waves=new SpriteRenderer[3];SpriteRenderer aim;TurtleImpactFX impact;int lastEvent;float lastClock;
        void Ensure(){if(arena!=null)return;arena=FindFirstObjectByType<ArenaController>();
            SpriteRenderer Make(string name,Sprite sprite){var go=new GameObject(name);go.transform.SetParent(arena.effectsRoot,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sharedMaterial=arena.spriteMaterial;r.sortingOrder=40;r.enabled=false;return r;}
            for(int i=0;i<3;i++)waves[i]=Make("Roar shockwave",arena.ringSprite);aim=Make("Spit aim",arena.circleSprite);
            var fx=new GameObject("Trex contact pool");fx.transform.SetParent(arena.effectsRoot,false);impact=fx.AddComponent<TurtleImpactFX>();impact.Init(arena);
        }
        public void Present(PlayerState p,MatchState m){player=p;match=m;Render();}
        void LateUpdate(){if(player!=null)Render();}
        void OnDestroy(){foreach(var r in waves)if(r!=null)Destroy(r.gameObject);if(aim!=null)Destroy(aim.gameObject);if(impact!=null)Destroy(impact.gameObject);}
        void Render(){Ensure();var p=player;var g=match;bool active=arena.InMatch&&g.phase=="playing"&&g.goalDelay<=0;var at=ArenaSimulation.World(p.x,p.y);
            var motion=body.transform.parent;motion.localRotation=Quaternion.identity;motion.localScale=Vector3.one;motion.localPosition=Vector3.zero;
            int pose=p.mode=="mawhold"?2:p.mode=="mawrun"||p.mode=="mawspit"?1:p.mode=="roar"&&p.modeTime<=.48f?3:0;body.sprite=poses[pose];
            float sx=.79f,sy=.79f,angle=0,y=0,t=g.clock;
            if(p.mode=="mawrun"){sx*=1.1f;sy*=.9f;angle=-8;y=.025f*Mathf.Sin(t*40);}
            else if(p.mode=="mawhold"){float pulse=Mathf.Sin(t*15);float inflate=Mathf.Clamp01((1-p.grabHold)/.12f);sx*=(.86f+.14f*inflate)*(1+.035f*pulse);sy*=(1.08f-.08f*inflate)*(1-.025f*pulse);angle=pulse*2;}
            else if(p.mode=="mawspit"){float k=1-p.modeTime/.24f;sx*=1+.18f*Mathf.Sin(k*Mathf.PI);sy*=1-.12f*Mathf.Sin(k*Mathf.PI);angle=-8*(1-k);}
            else if(p.mode=="roar"){float age=.85f-p.modeTime;if(age<.37f){float k=age/.37f;sx*=1+.12f*k;sy*=1-.12f*k;angle=-5*k;}else{float k=(age-.37f)/.48f;sx*=1-.1f*(1-k);sy*=1+.16f*(1-k);angle=5*(1-k)+Mathf.Sin(t*65)*1.5f;}}
            else{float move=Mathf.Clamp01(p.runSpeed/340),step=Mathf.Sin(t*13);angle=step*2.5f*move;y=Mathf.Abs(step)*.055f*move;sx*=1-step*.015f*move;sy*=1+step*.02f*move;}
            body.transform.localScale=new Vector3(sx,sy,1);body.transform.localRotation=Quaternion.Euler(0,0,angle);body.transform.localPosition=new Vector3(0,y,0);
            aim.enabled=active&&p.mode=="mawhold";aim.transform.position=at+new Vector3(p.fx,-p.fy,0)*1.55f;aim.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-p.fy,p.fx)*Mathf.Rad2Deg);aim.transform.localScale=new Vector3(1.3f,.12f,1);aim.color=new Color(1,.8f,.25f,.9f);
            for(int i=0;i<3;i++){float k=(.48f-p.modeTime-i*.07f)/.3f;bool show=active&&p.mode=="roar"&&k>=0&&k<=1;waves[i].enabled=show;if(show){waves[i].transform.position=at;waves[i].transform.localScale=Vector3.one*Mathf.Lerp(.4f,ArenaSimulation.RoarRadius*2/50,k)/arena.ringSprite.bounds.size.x;waves[i].color=new Color(1,.55f+i*.15f,.22f,(1-k)*.85f);}}
            if(g.clock<lastClock)lastEvent=0;lastClock=g.clock;
            if(active)foreach(var e in g.effects)if(e.side==p.side&&e.id>lastEvent&&(e.type=="trex_roar"||e.type=="trex_bite")){lastEvent=e.id;bool roar=e.type=="trex_roar";impact.Burst(e.x,e.y,roar,g.clock);UISound.Cue(e.type);arena.GetComponent<ArenaFeel>()?.Impact(p.side==arena.LocalSide,roar?.25f:.1f,roar?120:50);}
            impact.Render(g.clock,active);if(previous!=p.mode&&active){if(p.mode=="mawrun")UISound.Cue("trex_lunge");if(p.mode=="mawspit")UISound.Cue("trex_spit");}previous=p.mode;
        }
    }
}
