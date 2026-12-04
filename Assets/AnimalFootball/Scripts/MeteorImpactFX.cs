using UnityEngine;
namespace AnimalFootball {
 // Bounded pools; effects follow match time so pause/reset also pauses/clears them.
 public sealed class MeteorImpactFX:MonoBehaviour {
  readonly LineRenderer[,] tails=new LineRenderer[8,3];
  readonly SpriteRenderer[,] fragments=new SpriteRenderer[8,9];
  readonly float[] born=new float[8];readonly Vector3[] at=new Vector3[8];readonly bool[] hits=new bool[8];
  int cursor;float previousClock;
  public void Init(ArenaController arena,Sprite star){
   for(int i=0;i<8;i++){born[i]=-100;
    for(int j=0;j<3;j++){var go=new GameObject("Tapered meteor flame");go.transform.SetParent(transform,false);var l=go.AddComponent<LineRenderer>();l.sharedMaterial=arena.spriteMaterial;l.useWorldSpace=true;l.positionCount=4;l.sortingOrder=1090+j;l.numCapVertices=2;l.widthCurve=new AnimationCurve(new Keyframe(0,1),new Keyframe(.35f,.65f),new Keyframe(1,0));l.enabled=false;tails[i,j]=l;}
    for(int j=0;j<9;j++){var go=new GameObject("Meteor star burst");go.transform.SetParent(transform,false);var sr=go.AddComponent<SpriteRenderer>();sr.sharedMaterial=arena.spriteMaterial;sr.sprite=star;sr.sortingOrder=1110+j;sr.enabled=false;fragments[i,j]=sr;}
   }
  }
  public void HideTrails(){foreach(var l in tails)l.enabled=false;}
  public void Trail(int i,Vector3 head,float progress){
   var direction=new Vector3(-.417f,.909f,0);var normal=new Vector3(.909f,.417f,0);
   for(int j=0;j<3;j++){var l=tails[i,j];l.enabled=true;l.widthMultiplier=j==0?.65f:j==1?.4f:.17f;float length=(2.2f+progress*.8f)*(1-j*.22f);
    for(int k=0;k<4;k++){float t=k/3f;l.SetPosition(k,head+direction*(t*length)+normal*(Mathf.Sin(progress*20+t*5)*.12f*t));}
    Color c=j==0?new Color(1,.35f,.5f,.75f):j==1?new Color(1,.76f,.18f,.95f):new Color(1,1,.86f,1);l.startColor=c;c.a=0;l.endColor=c;
   }
  }
  public void Burst(float x,float y,float clock,bool hit){int i=cursor++%8;born[i]=clock;at[i]=ArenaSimulation.World(x,y);hits[i]=hit;}
  public void Render(float clock,bool active){if(!active||clock<previousClock)for(int i=0;i<8;i++)born[i]=-100;previousClock=clock;
   for(int i=0;i<8;i++){float age=clock-born[i],t=age/.32f,force=hits[i]?1.4f:1;bool show=active&&age>=0&&t<1;
    for(int j=0;j<9;j++){var s=fragments[i,j];s.enabled=show;if(!show)continue;
     if(j==0){s.enabled=age<.12f;s.transform.position=at[i];s.transform.localScale=new Vector3(1.8f,1.1f,1)*force*(1+t);s.transform.localRotation=Quaternion.Euler(0,0,15);s.color=new Color(1,1,.86f,1-age/.12f);}
     else{float a=(j-1)*Mathf.PI/4;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);s.transform.position=at[i]+d*(.15f+t*2*force)+Vector3.down*(t*t*.5f);s.transform.localScale=Vector3.one*(.32f*(1-t)*force);s.transform.localRotation=Quaternion.Euler(0,0,j*37+t*180);s.color=j%2==0?new Color(1,.84f,.2f,1-t):new Color(1,.55f,.75f,1-t);}
    }
   }
  }
 }
}
