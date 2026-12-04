using UnityEngine;
namespace AnimalFootball
{
    public sealed class OctopusView : MonoBehaviour
    {
        public Sprite[] poses;
        public SpriteRenderer body;
        LineRenderer outline, tentacle;
        SpriteRenderer[] suckers, ink, guide;
        ArenaController arena; AnimalView view; float visualTime; string previous;
        void Ensure()
        {
            if(arena!=null)return;arena=FindFirstObjectByType<ArenaController>();view=GetComponent<AnimalView>();
            LineRenderer Line(string name,float width,Color color,int order){var go=new GameObject(name);go.transform.SetParent(transform,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=arena.spriteMaterial;l.useWorldSpace=true;l.positionCount=24;l.startWidth=width;l.endWidth=width*.6f;l.numCapVertices=4;l.startColor=l.endColor=color;l.sortingOrder=order;return l;}
            outline=Line("Tentacle outline",.27f,new Color(.24f,.1f,.27f),7);tentacle=Line("Flexible tentacle",.19f,new Color(.72f,.4f,.81f),8);
            SpriteRenderer[] Pool(string name,int count,int order){var list=new SpriteRenderer[count];for(int i=0;i<count;i++){var go=new GameObject(name+i);go.transform.SetParent(transform,false);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=arena.circleSprite;sr.sharedMaterial=arena.spriteMaterial;sr.sortingOrder=order;sr.enabled=false;list[i]=sr;}return list;}
            suckers=Pool("Tentacle sucker ",10,9);ink=Pool("Ink droplets ",28,10);guide=Pool("Pull range ",27,-1);
        }
        PlayerState latestPlayer; MatchState latestMatch;
        public void Present(PlayerState p,MatchState m){latestPlayer=p;latestMatch=m;Render(p,m);}
        void LateUpdate(){if(latestPlayer!=null&&latestMatch!=null)Render(latestPlayer,latestMatch);}
        void Render(PlayerState p,MatchState m)
        {
            Ensure();visualTime=m.clock;
            bool cast=m.freeze>0&&m.cutin!=null&&m.cutin.playerId==p.id;
            int pose=cast||p.mode=="ink"&&p.modeTime>.48f?2:p.mode=="ink"?3:p.mode=="hook"?1:0;
            body.sprite=poses[pose];float wave=Mathf.Sin(visualTime*(p.runSpeed>0?14:3));
            float scale=1,sy=1,tilt=0,offset=0;
            if(pose==0){scale=1-wave*.025f;sy=1+wave*.035f;offset=p.runSpeed>0?Mathf.Abs(wave)*.08f:0;tilt=p.runSpeed>0?wave*4:0;}
            if(p.mode=="hook"){float t=.65f-p.modeTime;tilt=-8*Mathf.Sin(Mathf.Clamp01(t/.65f)*Mathf.PI);scale=1+.07f*Mathf.Sin(t*9);sy=1-.04f*Mathf.Sin(t*9);}
            if(pose==2){scale=1.05f;sy=1.03f;tilt=-3;}
            if(pose==3){float recoil=Mathf.Exp(-(.48f-p.modeTime)*8);scale=1-.12f*recoil;sy=1+.12f*recoil;tilt=7*recoil;}
            body.transform.localScale=new Vector3(scale,sy,1);body.transform.localRotation=Quaternion.Euler(0,0,tilt);body.transform.localPosition=new Vector3(pose==3?-.08f:0,offset,0);
            var origin=ArenaSimulation.World(p.x,p.y)+Vector3.up*.42f;var direction=new Vector3(p.fx,-p.fy,0);var perpendicular=new Vector3(-direction.y,direction.x,0);
            bool hook=p.mode=="hook"&&m.goalDelay<=0&&m.phase=="playing";outline.enabled=tentacle.enabled=hook;
            Vector3 end=origin;
            if(hook){float t=.65f-p.modeTime;float reach=360*Mathf.Clamp01(t/.22f)*(1-Mathf.Clamp01((t-.25f)/.4f));end=origin+direction*(reach/50);
                if(p.hookTarget=="ball")end=ArenaSimulation.World(m.ball.x,m.ball.y)+Vector3.up*.2f;
                else if(!string.IsNullOrEmpty(p.hookTarget)){var target=m.players.Find(v=>v.id==p.hookTarget);if(target!=null)end=ArenaSimulation.World(target.x,target.y)+Vector3.up*.4f;}
                for(int i=0;i<24;i++){float f=i/23f;var pos=Vector3.Lerp(origin,end,f)+perpendicular*(Mathf.Sin(f*Mathf.PI*2-visualTime*14)*.12f*Mathf.Sin(f*Mathf.PI));outline.SetPosition(i,pos);tentacle.SetPosition(i,pos);}
            }
            for(int i=0;i<suckers.Length;i++){var sr=suckers[i];sr.enabled=hook;if(hook){float f=(i+1)/11f;sr.transform.position=Vector3.Lerp(origin,end,f)+perpendicular*(Mathf.Sin(f*Mathf.PI*2-visualTime*14)*.12f*Mathf.Sin(f*Mathf.PI)-.07f);sr.transform.localScale=Vector3.one*.08f;sr.color=new Color(1,.65f,.83f);}}
            bool preview=arena.InMatch&&p.side==arena.LocalSide&&p.cd.skill<=0&&p.mode==""&&m.phase=="playing"&&m.freeze<=0&&m.kickoff<=0;
            for(int i=0;i<guide.Length;i++){var sr=guide[i];sr.enabled=preview;if(preview){sr.transform.position=ArenaSimulation.World(p.x,p.y)+direction*(.8f+(i%9)*.8f)+perpendicular*((i/9-1)*.64f);sr.transform.localScale=Vector3.one*.09f;sr.color=new Color(.86f,.6f,1,i/9==1?.35f:.18f);}}
            float age=.6f-p.modeTime-.12f;bool spraying=p.mode=="ink"&&age>=0&&m.goalDelay<=0&&m.phase=="playing";
            for(int i=0;i<ink.Length;i++){var sr=ink[i];float t=age-(i%4)*.028f;sr.enabled=spraying&&t>0;if(!sr.enabled)continue;float spread=(i/4f/6.75f-.5f)*1.7f;var d=Quaternion.Euler(0,0,spread*Mathf.Rad2Deg)*direction;sr.transform.position=origin+d*(.25f+t*(8+i%5));float size=(.15f+t*.85f)*(1+i%3*.17f);sr.transform.localScale=new Vector3(size*1.6f,size*.85f,1);sr.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);sr.color=new Color(.22f+i%3*.025f,.07f,.32f+i%3*.025f,Mathf.Clamp01((.52f-t)/.14f));}
            if(p.mode!=previous){if(p.mode=="hook")UISound.Cue("octopus_pull");if(p.mode=="ink")UISound.Cue("octopus_ink");previous=p.mode;}
        }
    }
}
