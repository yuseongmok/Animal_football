using UnityEngine;
namespace AnimalFootball
{
    // Fixed pool: wall chips, contact flash and expanding shock ring.
    public sealed class TurtleImpactFX : MonoBehaviour
    {
        readonly SpriteRenderer[,] sprites=new SpriteRenderer[8,10];
        readonly float[] born=new float[8]; readonly Vector3[] positions=new Vector3[8];
        readonly bool[] heavy=new bool[8]; readonly float[] strength=new float[8]; int cursor; float previousClock; ArenaController arena;
        public void Init(ArenaController owner){arena=owner;for(int i=0;i<8;i++){born[i]=-100;
            for(int j=0;j<10;j++){var go=new GameObject("Shell impact pooled");go.transform.SetParent(transform,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=j==0?arena.ringSprite:arena.circleSprite;r.sharedMaterial=arena.spriteMaterial;r.sortingOrder=900+j;r.enabled=false;sprites[i,j]=r;}}}
        public void Burst(float x,float y,bool hit,float clock,float intensity=1){int i=cursor++%8;born[i]=clock;positions[i]=ArenaSimulation.World(x,y);heavy[i]=hit;strength[i]=Mathf.Clamp(intensity,.1f,2);}
        public void Render(float clock,bool active){if(!active||clock<previousClock)for(int i=0;i<8;i++)born[i]=-100;previousClock=clock;for(int i=0;i<8;i++){float age=clock-born[i],k=age/.38f;bool show=active&&age>=0&&k<1;
            for(int j=0;j<10;j++){var r=sprites[i,j];r.enabled=show;if(!show)continue;float force=(heavy[i]?1.35f:1)*strength[i];
                if(j==0){r.transform.position=positions[i];r.transform.localScale=Vector3.one*Mathf.Lerp(.15f,1.65f*force,k);r.color=new Color(1,.86f,.3f,(1-k)*.85f);}
                else if(j==1){r.enabled=age<.09f;r.transform.position=positions[i];r.transform.localScale=Vector3.one*(.7f*force*(1-k));r.color=new Color(1,1,.82f,1-k);}
                else {float angle=(j-2)*Mathf.PI/4+i*.31f;var dir=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);r.transform.position=positions[i]+dir*(.15f+k*1.6f*force)+Vector3.down*(k*k*.35f);r.transform.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);r.transform.localScale=new Vector3((.25f+(1-k)*.25f)*force,.07f*(1-k),1);r.color=Color.Lerp(new Color(1,1,.75f,1),new Color(1,.55f,.12f,0),k);}
            }
        }}
    }
}
