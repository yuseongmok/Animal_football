using UnityEngine;
namespace AnimalFootball
{
    public sealed class MonkeyView:MonoBehaviour
    {
        public Sprite[] poses;public Sprite peel;public SpriteRenderer body;
        ArenaController arena;PlayerState player;MatchState match;string previous;
        readonly SpriteRenderer[] peels=new SpriteRenderer[16],marks=new SpriteRenderer[16],shadows=new SpriteRenderer[16];
        readonly int[] visualIds=new int[16];
        TurtleImpactFX impacts;int eventId,bananaId;float lastClock,lastThrow=-10;
        float stride,moveWeight,visualClock=-1;Vector3 poseScale=new Vector3(.84f,.84f,1),posePosition;float poseAngle;
        void Ensure(){if(arena!=null)return;arena=FindFirstObjectByType<ArenaController>();
            SpriteRenderer Make(string name,Sprite sprite,int order){var go=new GameObject(name);go.transform.SetParent(arena.effectsRoot,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sharedMaterial=arena.spriteMaterial;r.sortingOrder=order;r.enabled=false;return r;}
            for(int i=0;i<16;i++){peels[i]=Make("Banana peel",peel,50);marks[i]=Make("Banana landing marker",arena.ringSprite,25);shadows[i]=Make("Banana shadow",arena.circleSprite,24);}
            var fx=new GameObject("Monkey impact pool");fx.transform.SetParent(arena.effectsRoot,false);impacts=fx.AddComponent<TurtleImpactFX>();impacts.Init(arena);
        }
        public void Present(PlayerState p,MatchState m){player=p;match=m;Render();}
        void LateUpdate(){if(player!=null)Render();}
        void OnDestroy(){foreach(var list in new[]{peels,marks,shadows})foreach(var r in list)if(r!=null)Destroy(r.gameObject);if(impacts!=null)Destroy(impacts.gameObject);}
        void Render(){Ensure();var p=player;var m=match;bool active=arena.InMatch&&m.phase=="playing"&&m.goalDelay<=0;float t=m.clock;
            var motion=body.transform.parent;motion.localRotation=Quaternion.identity;motion.localScale=Vector3.one;motion.localPosition=Vector3.zero;
            // Match clock advances once even when Present and LateUpdate both render this frame.
            bool reset=visualClock<0||t<visualClock;float dt=reset?0:Mathf.Clamp(t-visualClock,0,.05f);visualClock=t;
            if(reset){stride=moveWeight=poseAngle=0;poseScale=new Vector3(.84f,.84f,1);posePosition=Vector3.zero;}
            bool running=active&&m.kickoff<=0&&p.stun<=0&&p.tumble<=0&&string.IsNullOrEmpty(p.grabbedBy)&&string.IsNullOrEmpty(p.carriedBy)&&string.IsNullOrEmpty(p.pulledBy)&&p.runSpeed>1&&(p.mode==""||p.mode=="charge");
            moveWeight=Mathf.MoveTowards(moveWeight,running?1:0,dt*12);
            if(running)stride+=dt*Mathf.Lerp(2.8f,4.2f,Mathf.Clamp01(p.runSpeed/340));
            float cycle=Mathf.Repeat(stride,1),hop=Mathf.Max(0,Mathf.Sin(cycle*Mathf.PI));
            int pose=p.mode=="banana_storm"?3:p.mode=="banana_throw"?(p.modeTime>.24f?1:2):running&&poses.Length>=6?(cycle<.23f||cycle>.83f?4:5):0;
            body.sprite=poses[pose];float sx=.84f,sy=.84f,angle=0,y=0,x=0;
            if(pose==1){float k=Mathf.SmoothStep(0,1,Mathf.Clamp01((.4f-p.modeTime)/.16f));angle=7*k;sx*=1+.06f*k;sy*=1-.08f*k;x=-.045f*k;}
            else if(pose==2){float k=Mathf.Clamp01(p.modeTime/.24f);angle=-9*k;sx*=1+.07f*k;sy*=1-.04f*k;x=.065f*k;y=.025f*k;}
            else if(pose==3){float pulse=Mathf.Sin((1.2f-p.modeTime)*Mathf.PI*2/.13f);sx*=1+.025f*pulse;sy*=1-.035f*pulse;y=.035f*(1+pulse);angle=-3+2*pulse;}
            else{y=.16f*hop*moveWeight;angle=-3*moveWeight+Mathf.Sin(cycle*Mathf.PI*2)*1.5f*moveWeight;sx*=1+.035f*(1-hop)*moveWeight;sy*=1-.045f*(1-hop)*moveWeight;}
            float blend=reset?1:1-Mathf.Exp(-32*dt);
            poseScale=Vector3.Lerp(poseScale,new Vector3(sx,sy,1),blend);posePosition=Vector3.Lerp(posePosition,new Vector3(x,y,0),blend);poseAngle=Mathf.LerpAngle(poseAngle,angle,blend);
            body.transform.localScale=poseScale;body.transform.localRotation=Quaternion.Euler(0,0,poseAngle);body.transform.localPosition=posePosition;
            if(t<lastClock){bananaId=eventId=0;lastThrow=-10;}lastClock=t;int slot=0;
            if(active&&m.bananas!=null)foreach(var b in m.bananas){if(b.owner!=p.id||slot>=16)continue;int i=slot++;bool flying=b.phase=="flight";float k=Mathf.Clamp01(b.t/Mathf.Max(.01f,b.duration));var ground=ArenaSimulation.World(b.x,b.y);
                peels[i].enabled=marks[i].enabled=shadows[i].enabled=true;
                var target=ground+Vector3.up*(flying?(.9f*(1-k)+Mathf.Sin(k*Mathf.PI)*(b.volley?4:1.6f)):0);peels[i].transform.position=visualIds[i]==b.id?Vector3.Lerp(peels[i].transform.position,target,1-Mathf.Exp(-35*Time.unscaledDeltaTime)):target;visualIds[i]=b.id;
                peels[i].transform.localScale=Vector3.one*(1.05f/Mathf.Max(.01f,peel.bounds.size.x));peels[i].transform.localRotation=Quaternion.Euler(0,0,flying?-k*540:0);peels[i].sortingOrder=flying?800:35;
                float alpha=b.life<1.2f?.45f+.55f*Mathf.Abs(Mathf.Sin(t*15)):1;peels[i].color=new Color(1,1,1,alpha);
                shadows[i].transform.position=ground;shadows[i].transform.localScale=new Vector3(.5f,.2f,1);shadows[i].color=new Color(.12f,.15f,.04f,.22f);
                marks[i].transform.position=flying?ArenaSimulation.World(b.tx,b.ty):ground;marks[i].transform.localScale=Vector3.one*(.95f/arena.ringSprite.bounds.size.x);var color=FourPlayerPresentation.SeatColor(m.mode=="teams"?p.side%2:p.side);color.a=flying?.45f:b.arm>0?.18f:.32f;marks[i].color=color;
                if(b.id>bananaId){bananaId=b.id;if(t-lastThrow>.075f){UISound.Cue("monkey_throw");lastThrow=t;}}
            }
            for(int i=slot;i<16;i++)peels[i].enabled=marks[i].enabled=shadows[i].enabled=false;
            if(active)foreach(var e in m.effects)if(e.side==p.side&&e.type=="banana_hit"&&e.id>eventId){eventId=e.id;impacts.Burst(e.x,e.y,false,t);UISound.Cue("monkey_slip");arena.GetComponent<ArenaFeel>()?.Impact(p.side==arena.LocalSide,.1f,50);}
            impacts.Render(t,active);if(active&&p.mode!=previous&&p.mode=="banana_storm")UISound.Cue("monkey_storm");previous=p.mode;
        }
    }
}
