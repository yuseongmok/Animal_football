using UnityEngine;
namespace AnimalFootball
{
    public sealed class ElephantView : MonoBehaviour
    {
        const float BodyScale=.82f;
        public Sprite[] poses; public SpriteRenderer body;
        ArenaController arena; AnimalView view; PlayerState player; MatchState match;
        LineRenderer trunk,outline,range,throwGuide; SpriteRenderer wave,echo,flash; readonly SpriteRenderer[] debris=new SpriteRenderer[20], streaks=new SpriteRenderer[6];
        string previous; int impact,collisionImpact; float previousClock, stride, locomotion, recoil;
        bool wasHolding;
        Material swayMaterial; MaterialPropertyBlock swayBlock;
        void Ensure()
        {
            if(arena!=null)return;arena=FindFirstObjectByType<ArenaController>();view=GetComponent<AnimalView>();
            var swayShader=Resources.Load<Shader>("ElephantSway");
            if(swayShader!=null){swayMaterial=new Material(swayShader);body.sharedMaterial=swayMaterial;swayBlock=new MaterialPropertyBlock();}
            LineRenderer Line(string name,int order,float width,Color color,int count){var go=new GameObject(name);go.transform.SetParent(transform,false);var line=go.AddComponent<LineRenderer>();line.sharedMaterial=arena.spriteMaterial;line.useWorldSpace=true;line.sortingOrder=order;line.startWidth=line.endWidth=width;line.startColor=line.endColor=color;line.positionCount=count;line.numCapVertices=5;line.numCornerVertices=3;return line;}
            outline=Line("Trunk outline",8,.32f*BodyScale,new Color(.32f,.29f,.27f),28);trunk=Line("Flexible trunk",9,.23f*BodyScale,new Color(.65f,.70f,.79f),28);
            throwGuide=Line("Throw direction",0,.07f,new Color(1,.83f,.35f,.85f),5);
            range=Line("Nearby grab range",-2,.035f,new Color(.74f,.86f,1,.35f),32);
            SpriteRenderer Sprite(string name,Sprite sprite,int order){var go=new GameObject(name);go.transform.SetParent(arena.effectsRoot,false);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.sharedMaterial=arena.spriteMaterial;sr.sortingOrder=order;sr.enabled=false;return sr;}
            wave=Sprite("Elephant landing shockwave",arena.ringSprite,40);
            echo=Sprite("Elephant landing echo",arena.ringSprite,39);flash=Sprite("Elephant impact flash",arena.circleSprite,38);
            for(int i=0;i<streaks.Length;i++)streaks[i]=Sprite("Elephant drop streak",arena.circleSprite,35);
            for(int i=0;i<debris.Length;i++)debris[i]=Sprite("Elephant landing dust",arena.circleSprite,60);
        }
        public void Present(PlayerState p,MatchState m){player=p;match=m;Render();}
        void LateUpdate(){if(player!=null)Render();}
        void OnDestroy(){if(swayMaterial!=null)Destroy(swayMaterial);if(wave!=null)Destroy(wave.gameObject);if(echo!=null)Destroy(echo.gameObject);if(flash!=null)Destroy(flash.gameObject);foreach(var d in debris)if(d!=null)Destroy(d.gameObject);foreach(var d in streaks)if(d!=null)Destroy(d.gameObject);}
        void Render()
        {
            Ensure();var p=player;var m=match;
            if(m.clock<previousClock){impact=collisionImpact=0;stride=locomotion=recoil=0;wasHolding=false;}
            float dt=m.freeze>0?0:Mathf.Clamp(m.clock-previousClock,0,.05f);previousClock=m.clock;
            bool active=arena.InMatch&&m.phase=="playing"&&m.goalDelay<=0;
            bool cast=m.freeze>0&&m.cutin!=null&&m.cutin.playerId==p.id;
            int pose=p.mode=="trunk"?1:ArenaSimulation.ElephantAir(p)?2:p.mode=="elerecover"?3:0;
            body.sprite=poses[pose];
            var motion=body.transform.parent;motion.localPosition=Vector3.zero;motion.localRotation=Quaternion.identity;motion.localScale=Vector3.one;
            float t=m.clock,sx=1,sy=1,tilt=0,offset=0;
            bool holding=p.mode=="trunk"&&!string.IsNullOrEmpty(p.grabTarget);
            if(wasHolding&&!holding&&p.mode=="trunk"&&p.stun<=0)recoil=1;
            wasHolding=holding;recoil=Mathf.MoveTowards(recoil,0,dt*4.5f);
            float moving=pose==0&&p.stun<=0?Mathf.Clamp01(p.runSpeed/340):0;
            locomotion=Mathf.Lerp(locomotion,moving,1-Mathf.Exp(-12*dt));
            stride+=dt*Mathf.Lerp(7,13,locomotion);
            if(pose==0){float step=Mathf.Sin(stride),breath=Mathf.Sin(t*2.4f);sx=1-breath*.006f-step*.012f*locomotion;sy=1+breath*.009f+step*.018f*locomotion;offset=(1-Mathf.Cos(stride*2))*.022f*locomotion;tilt=step*1.8f*locomotion;}
            if(p.mode=="trunk"){
                float age=ArenaSimulation.ElephantGrabDuration-p.modeTime;
                float reach=Mathf.Sin(Mathf.Clamp01(age/.3f)*Mathf.PI*.5f);
                // Brace on four feet, lift with the head, then follow through at release.
                tilt=holding?Mathf.Lerp(-5,3,Mathf.Clamp01((age-.18f)/.3f)):-5*reach;
                if(age>1.18f)tilt=-9*recoil;
                sx=1+.025f*reach+.055f*recoil;sy=1-.035f*reach-.045f*recoil;
                offset=holding?.025f*Mathf.Sin(Mathf.Clamp01((age-.18f)/.28f)*Mathf.PI):0;
            }
            if(p.mode=="eleaim"){float rise=Mathf.SmoothStep(0,1,Mathf.Clamp01((ArenaSimulation.ElephantAimDuration-p.modeTime)/.3f));tilt=Mathf.Lerp(-22,-4,rise);sy=1.02f;offset=Mathf.Sin(t*4)*.025f;}
            if(p.mode=="eledive"){float dive=1-Mathf.Clamp01(p.modeTime/.42f);tilt=Mathf.Lerp(-4,4,dive*dive);sx=1-.055f*dive;sy=1+.12f*dive;}
            if(p.mode=="elerecover"){
                float age=.32f-p.modeTime,compression=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.1f));
                float bounce=Mathf.Sin(Mathf.Clamp01((age-.07f)/.25f)*Mathf.PI);
                sx=1+.23f*compression-.035f*bounce;sy=1-.27f*compression+.06f*bounce;offset=.16f*bounce;tilt=-3*bounce;
            }
            if(cast){sx=1.08f;sy=.9f;}
            body.transform.localPosition=new Vector3(0,offset,0);body.transform.localScale=new Vector3(sx*BodyScale,sy*BodyScale,1);body.transform.localRotation=Quaternion.Euler(0,0,tilt);
            if(swayBlock!=null){body.GetPropertyBlock(swayBlock);var rect=body.sprite.rect;var tex=body.sprite.texture;swayBlock.SetVector("_Cell",new Vector4(rect.x/tex.width,rect.y/tex.height,rect.width/tex.width,rect.height/tex.height));
                swayBlock.SetVector("_Sway",new Vector4(Mathf.Sin(stride-0.7f)*locomotion*.012f+Mathf.Sin(t*2.4f)*.002f,pose==0?Mathf.Sin(stride-1.1f)*locomotion*.009f:0,0,0));body.SetPropertyBlock(swayBlock);}
            var origin=ArenaSimulation.World(p.x,p.y);var direction=new Vector3(p.fx,-p.fy,0);
            for(int i=0;i<streaks.Length;i++){
                var d=streaks[i];d.enabled=active&&p.mode=="eledive";
                if(d.enabled){float k=1-Mathf.Clamp01(p.modeTime/.42f);d.transform.position=origin+new Vector3((i%2==0?-1:1)*(.42f+(i/2)*.27f),p.lift/50+.7f+(i/2)*.28f,0);d.transform.localScale=new Vector3(.045f,.3f+k*.8f,1);d.color=new Color(1,.91f,.65f,k*.7f);}
            }
            bool grabbing=active&&p.mode=="trunk";outline.enabled=trunk.enabled=grabbing;
            if(grabbing){
                float age=ArenaSimulation.ElephantGrabDuration-p.modeTime,reach=Mathf.Sin(Mathf.Clamp01(age/ArenaSimulation.ElephantGrabDuration)*Mathf.PI)*(ArenaSimulation.ElephantGrabRange/50);
                var start=body.transform.TransformPoint(new Vector3(1.08f,.88f,0));
                var end=origin+direction*(.7f+reach)+Vector3.up*.7f;
                var target=m.players.Find(q=>q.id==p.grabTarget);
                if(target!=null)end=ArenaSimulation.World(target.x,target.y)+Vector3.up*(target.lift/50+.75f);
                var control=(start+end)*.5f+Vector3.up*(.45f+Mathf.Sin(age*5)*.2f);
                for(int i=0;i<28;i++){float k=i/27f;var point=(1-k)*(1-k)*start+2*(1-k)*k*control+k*k*end;outline.SetPosition(i,point);trunk.SetPosition(i,point);}
            }
            range.enabled=active&&p.side==arena.LocalSide&&p.cd.skill<=0&&p.mode==""&&m.freeze<=0&&m.kickoff<=0;
            if(range.enabled)for(int i=0;i<32;i++){float angle=Mathf.Atan2(-p.fy,p.fx)+Mathf.Lerp(-Mathf.Acos(.5f),Mathf.Acos(.5f),i/31f);range.SetPosition(i,origin+new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*(ArenaSimulation.ElephantGrabRange/50));}
            throwGuide.enabled=active&&p.mode=="trunk"&&!string.IsNullOrEmpty(p.grabTarget);
            if(throwGuide.enabled){var end=origin+direction*5.5f;var across=new Vector3(-direction.y,direction.x,0);throwGuide.SetPosition(0,origin+direction*1.5f);throwGuide.SetPosition(1,end);throwGuide.SetPosition(2,end-direction*.55f+across*.32f);throwGuide.SetPosition(3,end);throwGuide.SetPosition(4,end-direction*.55f-across*.32f);}
            if(active)foreach(var e in m.effects)if(e.type=="elephant_collision"&&e.side==p.side&&e.id>collisionImpact){collisionImpact=e.id;UISound.Cue("elephant_collision");arena.GetComponent<ArenaFeel>()?.Impact(p.side==arena.LocalSide,.13f,45);}
            EffectState slam=null;foreach(var e in m.effects)if(e.type=="elephant_slam"&&e.side==p.side)slam=e;
            wave.enabled=echo.enabled=flash.enabled=active&&slam!=null;
            if(slam!=null&&active){
                float age=.65f-slam.life,k=Mathf.Clamp01(age/.65f);var at=ArenaSimulation.World(slam.x,slam.y);
                float burst=1-Mathf.Pow(1-Mathf.Clamp01(age/.26f),3),diameter=ArenaSimulation.ElephantRadius*2/50;
                wave.transform.position=at;wave.transform.localScale=Vector3.one*Mathf.Lerp(.65f,diameter,burst)/arena.ringSprite.bounds.size.x;wave.color=new Color(1,.83f,.42f,(1-k)*.95f);
                float second=Mathf.Clamp01((age-.075f)/.38f);echo.enabled=age>.075f;echo.transform.position=at;echo.transform.localScale=Vector3.one*Mathf.Lerp(.8f,diameter*.85f,1-Mathf.Pow(1-second,2))/arena.ringSprite.bounds.size.x;echo.color=new Color(1,.95f,.75f,(1-second)*.55f);
                flash.enabled=age<.11f;flash.transform.position=at;flash.transform.localScale=new Vector3(2.4f,1.15f,1);flash.color=new Color(1,.94f,.64f,Mathf.Clamp01(1-age/.11f)*.75f);
                if(slam.id!=impact){impact=slam.id;UISound.Cue("elephant_slam");arena.GetComponent<ArenaFeel>()?.Impact(p.side==arena.LocalSide,.38f,130);}
                for(int i=0;i<debris.Length;i++){var d=debris[i];d.enabled=true;float angle=i*Mathf.PI*2/debris.Length,radius=.3f+burst*(1.6f+(i%3)*.32f),hop=Mathf.Sin(k*Mathf.PI)*(.25f+(i%4)*.12f);d.transform.position=at+new Vector3(Mathf.Cos(angle)*radius,Mathf.Sin(angle)*radius+hop,0);float size=(.14f+(i%3)*.045f)+k*.24f;d.transform.localScale=new Vector3(size*1.25f,size,1);d.color=Color.Lerp(new Color(1,.88f,.59f,1-k),new Color(.65f,.47f,.25f,1-k),i%3/2f);}
            }else foreach(var d in debris)d.enabled=false;
            if(p.mode!=previous&&p.mode=="trunk")UISound.Cue("elephant_grab");if(p.mode!=previous&&p.mode=="eledive")UISound.Cue("elephant_drop");previous=p.mode;
        }
    }
}
