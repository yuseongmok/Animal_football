using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    public sealed class KickoffPresentation : MonoBehaviour
    {
        ArenaController arena;RectTransform badge;Text number,caption;CanvasGroup fade;
        readonly SpriteRenderer[] sparks=new SpriteRenderer[36];SpriteRenderer ring;
        int goalId,lastNumber=-1;float goalAt=-10,goAt=-10;bool counting;MatchState lastMatch;
        Vector3 origin,inward;Color goalColor;
        public void Build(ArenaController a)
        {
            if(arena!=null)return;arena=a;
            badge=FlowUI.Box(a.ui.hud.transform,"Center kickoff countdown",new Vector2(0,110),new Vector2(142,150),new Color(.04f,.12f,.16f,.92f));badge.GetComponent<Image>().raycastTarget=false;fade=badge.gameObject.AddComponent<CanvasGroup>();fade.blocksRaycasts=false;
            number=FlowUI.Label(badge,a.ui,"3",92,new Vector2(0,15),new Vector2(170,110));number.resizeTextForBestFit=true;number.resizeTextMinSize=48;number.resizeTextMaxSize=92;number.color=new Color(1,.83f,.18f);number.fontStyle=FontStyle.BoldAndItalic;
            caption=FlowUI.Label(badge,a.ui,"KICK OFF",18,new Vector2(0,-55),new Vector2(200,35));caption.color=Color.white;
            for(int i=0;i<sparks.Length;i++)sparks[i]=Make("Goal firework "+i,a.circleSprite);
            ring=Make("Goal firework burst",a.ringSprite);badge.gameObject.SetActive(false);
        }
        SpriteRenderer Make(string name,Sprite sprite){var go=new GameObject(name);go.transform.SetParent(arena.effectsRoot,false);var sr=go.AddComponent<SpriteRenderer>();sr.sharedMaterial=arena.spriteMaterial;sr.sprite=sprite;sr.sortingOrder=1800;sr.enabled=false;return sr;}
        void Start(){Build(GetComponent<ArenaController>());}
        void LateUpdate()
        {
            if(arena==null)return;var m=arena.Match;
            if(!arena.InMatch||m==null||m.phase!="playing"){badge.gameObject.SetActive(false);foreach(var sr in sparks)sr.enabled=false;ring.enabled=false;counting=false;return;}
            if(lastMatch==null||m.goalId<goalId){goalId=m.goalId;goalAt=-10;counting=false;}lastMatch=m;
            if(m.goalId>goalId){goalId=m.goalId;Burst(m.lastGoal,FourPlayerPresentation.SeatColor(m.mode=="royale"?Mathf.Max(0,m.lastScorer):1-m.lastGoal));arena.GetComponent<ArenaFeel>()?.Impact(true,.16f,130);}
            RenderFireworks(Time.unscaledTime-goalAt);
            if(m.kickoff>0){counting=true;int n=Mathf.CeilToInt(m.kickoff);if(lastNumber!=n){lastNumber=n;UISound.Cue("countdown");}RenderCountdown(m.kickoff);}
            else{if(counting){counting=false;lastNumber=-1;goAt=Time.unscaledTime;UISound.Cue("kickoff");}float t=Time.unscaledTime-goAt;badge.gameObject.SetActive(t<.4f&&m.goalDelay<=0);if(t<.4f){number.text="GO!";caption.text="시작!";fade.alpha=1-t/.4f;badge.localScale=Vector3.one*(1+t*.5f);}}
        }
        public void RenderCountdown(float remaining){badge.gameObject.SetActive(true);number.text=Mathf.CeilToInt(remaining).ToString();caption.text="KICK OFF";fade.alpha=1;float t=Mathf.Ceil(remaining)-remaining;badge.localScale=Vector3.one*(1+.16f*Mathf.Exp(-t*9));}
        public void Burst(int side,Color color)
        {
            goalAt=Time.unscaledTime;goalColor=color;
            origin=side==0?ArenaSimulation.World(85,380):side==1?ArenaSimulation.World(1315,380):side==2?ArenaSimulation.World(700,60):ArenaSimulation.World(700,700);
            inward=side==0?Vector3.right:side==1?Vector3.left:side==2?Vector3.down:Vector3.up;
        }
        public void RenderFireworks(float t)
        {
            bool active=t>=0&&t<1.6f;ring.enabled=active;ring.transform.position=origin;ring.transform.localScale=Vector3.one*(.5f+t*6);ring.color=new Color(goalColor.r,goalColor.g,goalColor.b,Mathf.Max(0,.8f-t));
            for(int i=0;i<sparks.Length;i++){
                var sr=sparks[i];float age=t-i%3*.09f;sr.enabled=active&&age>=0;if(!sr.enabled)continue;
                float angle=(-78+i*137.5f%156)*Mathf.Deg2Rad;Vector3 side=new Vector3(-inward.y,inward.x,0);var velocity=(inward*Mathf.Cos(angle)+side*Mathf.Sin(angle))*(3+i%7*.65f);
                sr.transform.position=origin+velocity*age+Vector3.down*(age*age*.9f);sr.transform.localScale=new Vector3(.08f+i%3*.025f,.2f,1);sr.transform.rotation=Quaternion.Euler(0,0,i*37+age*220);
                var c=i%4==0?Color.white:i%4==1?new Color(1,.83f,.2f):goalColor;c.a=Mathf.Clamp01((1.6f-t)*1.5f);sr.color=c;
            }
        }
    }
}
