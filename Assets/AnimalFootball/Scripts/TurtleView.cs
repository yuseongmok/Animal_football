using UnityEngine;
namespace AnimalFootball
{
    public sealed class TurtleView:MonoBehaviour
    {
        public Sprite[] poses;public SpriteRenderer body;
        ArenaController arena;SpriteRenderer shell,rim,emerge;readonly SpriteRenderer[] trail=new SpriteRenderer[5];
        PlayerState player;MatchState match;Vector3 lastShell;bool hadShell;int effectId;string previous;TurtleImpactFX impacts;float lastClock,lastSound=-10;
        void Ensure(){if(arena!=null)return;arena=FindFirstObjectByType<ArenaController>();
            SpriteRenderer Make(string name,Sprite sprite,int order){var go=new GameObject(name);go.transform.SetParent(arena.effectsRoot,false);var s=go.AddComponent<SpriteRenderer>();s.sprite=sprite;s.sharedMaterial=arena.spriteMaterial;s.sortingOrder=order;s.enabled=false;return s;}
            var fx=new GameObject("Turtle impact pool");fx.transform.SetParent(arena.effectsRoot,false);impacts=fx.AddComponent<TurtleImpactFX>();impacts.Init(arena);
            shell=Make("Turtle flying shell",poses[1],600);rim=Make("Turtle shell rim",arena.ringSprite,30);
            var transition=new GameObject("Turtle tuck and emerge");transition.transform.SetParent(body.transform.parent,false);emerge=transition.AddComponent<SpriteRenderer>();emerge.sprite=poses[0];emerge.sharedMaterial=arena.spriteMaterial;emerge.sortingOrder=5;emerge.enabled=false;
            for(int i=0;i<trail.Length;i++)trail[i]=Make("Turtle shell trail",arena.circleSprite,35);
        }
        public void Present(PlayerState p,MatchState m){player=p;match=m;Render();}
        void LateUpdate(){if(player!=null)Render();}
        void OnDestroy(){if(impacts!=null)Destroy(impacts.gameObject);if(shell!=null)Destroy(shell.gameObject);if(rim!=null)Destroy(rim.gameObject);foreach(var s in trail)if(s!=null)Destroy(s.gameObject);}
        void Render(){Ensure();var p=player;var g=match;bool active=arena.InMatch&&g.phase=="playing"&&g.goalDelay<=0;
            int pose=p.mode=="hide"?1:p.mode=="shellthrow"?2:p.shellAway>0?3:0;
            body.sprite=poses[pose];var motion=body.transform.parent;motion.localPosition=Vector3.zero;motion.localRotation=Quaternion.identity;motion.localScale=Vector3.one;
            float scale=.82f,sx=scale,sy=scale,y=0,angle=0,t=g.clock;
            if(pose==1){scale=2*ArenaSimulation.HideRadius(p)/50/(2.8f*.76f);sx=scale;sy=scale*(1+.025f*Mathf.Sin(t*15));y=.15f;}
            else if(pose==2){float k=Mathf.Clamp01((.35f-p.modeTime)/.35f);angle=Mathf.Lerp(12,-9,Mathf.SmoothStep(0,1,k));sx*=1+.06f*Mathf.Sin(k*Mathf.PI);sy*=1-.05f*Mathf.Sin(k*Mathf.PI);}
            else {float step=Mathf.Sin(t*12),moving=Mathf.Clamp01(p.runSpeed/340);y=Mathf.Abs(step)*.035f*moving;angle=step*2*moving;sx*=1-.012f*step*moving;sy*=1+.018f*step*moving;}
            body.transform.localScale=new Vector3(sx,sy,1);body.transform.localPosition=new Vector3(0,y,0);body.transform.localRotation=Quaternion.Euler(0,0,angle);
            float blend=pose==1?Mathf.Max(1-Mathf.Clamp01((2-p.modeTime)/.12f),1-Mathf.Clamp01(p.modeTime/.15f)):0;
            emerge.enabled=active&&blend>0;emerge.color=new Color(1,1,1,blend);emerge.transform.localScale=Vector3.one*Mathf.Lerp(.64f,.82f,blend);body.color=new Color(1,1,1,1-blend);
            var at=ArenaSimulation.World(p.x,p.y);var s=g.shells?.Find(v=>v.owner==p.id);bool returning=s==null&&p.shellAway>0&&p.shellAway<=.36f&&hadShell;
            shell.enabled=active&&(s!=null||returning||p.mode=="shellthrow");
            if(s!=null){lastShell=ArenaSimulation.World(s.x,s.y);hadShell=true;shell.transform.position=lastShell;shell.sortingOrder=100+Mathf.RoundToInt(s.y);shell.transform.localScale=Vector3.one*(144f/50/(2.8f*.76f));shell.transform.localRotation=Quaternion.Euler(42,0,-t*1600);}
            else if(returning){float k=1-Mathf.Clamp01(p.shellAway/.35f);shell.transform.position=Vector3.Lerp(lastShell,at+Vector3.up*.7f,k*k);shell.transform.localScale=Vector3.one*Mathf.Lerp(1.35f,.55f,k);shell.transform.localRotation=Quaternion.Euler(0,0,-t*650*(1-k));}
            else if(p.mode=="shellthrow"){shell.transform.position=at+new Vector3(p.fx*.5f,1.5f,0);shell.transform.localScale=Vector3.one*(.65f+(.35f-p.modeTime));shell.transform.localRotation=Quaternion.Euler(0,0,15);}
            if(p.shellAway<=0)hadShell=false;
            rim.enabled=active&&pose==1;rim.transform.position=at;rim.transform.localScale=Vector3.one*(ArenaSimulation.HideRadius(p)*2/50/arena.ringSprite.bounds.size.x);rim.color=new Color(.72f,1,.5f,.5f);
            for(int i=0;i<trail.Length;i++){var tr=trail[i];tr.enabled=active&&s!=null;if(s!=null){var n=new Vector3(s.vx,-s.vy,0).normalized;tr.transform.position=lastShell-n*(.6f+i*.45f);tr.transform.localScale=Vector3.one*(.4f-i*.045f);tr.color=new Color(1,.87f,.35f,.5f-i*.08f);}}
            if(g.clock<lastClock){effectId=0;lastSound=-10;}lastClock=g.clock;
            if(active)foreach(var e in g.effects)if(e.side==p.side&&e.id>effectId&&(e.type=="turtle_hit"||e.type=="turtle_bounce"||e.type=="turtle_ball")){
                effectId=e.id;bool hit=e.type=="turtle_hit";impacts.Burst(e.x,e.y,hit,g.clock);
                if(g.clock-lastSound>.06f){UISound.Cue(e.type);lastSound=g.clock;}
                var local=g.players[arena.LocalSide];bool involved=p.side==arena.LocalSide||(hit&&Vector2.Distance(new Vector2(local.x,local.y),new Vector2(e.x,e.y))<100);
                arena.GetComponent<ArenaFeel>()?.Impact(involved,hit?.18f:.07f,hit?90:35);
            }
            impacts.Render(g.clock,active);
            if(previous!=p.mode){if(p.mode=="hide")UISound.Cue("turtle_hide");if(p.mode=="shellthrow")UISound.Cue("turtle_throw");}previous=p.mode;
        }
    }
}
