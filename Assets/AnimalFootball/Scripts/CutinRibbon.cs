using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CutinRibbon : MaskableGraphic
    {
        public bool effects,icy,electric,wind,ink,earth,turtle,trex,monkey,fox,cat,unicorn,rudolph; public float phase;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float w=r.width,h=r.height;
            void Quad(float x0,float x1,float y0,float y1,Color c){int n=vh.currentVertCount;float s0=x0*.12f,s1=x1*.12f;vh.AddVert(new Vector3(x0,y0+s0,0),c,Vector2.zero);vh.AddVert(new Vector3(x0,y1+s0,0),c,Vector2.zero);vh.AddVert(new Vector3(x1,y1+s1,0),c,Vector2.zero);vh.AddVert(new Vector3(x1,y0+s1,0),c,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
            if(!effects){Quad(-w*.8f,w*.8f,-h*.26f,h*.26f,icy?new Color(.75f,.97f,1):new Color(1,.94f,.8f));Quad(-w*.8f,w*.8f,-h*.246f,h*.246f,rudolph?new Color(.42f,.06f,.1f):unicorn?new Color(.3f,.13f,.48f):cat?new Color(.19f,.23f,.38f):fox?new Color(.29f,.12f,.42f):monkey?new Color(.32f,.19f,.055f):trex?new Color(.46f,.1f,.045f):turtle?new Color(.12f,.32f,.17f):earth?new Color(.12f,.24f,.37f):ink?new Color(.24f,.065f,.34f):wind?new Color(.08f,.35f,.26f):electric?new Color(.65f,.25f,.025f):icy?new Color(.025f,.31f,.53f):new Color(.43f,.045f,.17f));return;}
            if(wind)for(int ring=0;ring<3;ring++)for(int segment=0;segment<20;segment++){
                float angle=phase*7+ring*2.1f+segment*.085f,next=angle+.085f;
                float rx=w*(.12f+ring*.025f),ry=h*(.075f+ring*.015f),cx=-w*.24f,cy=-h*.02f;
                float thickness=h*.012f*Mathf.Sin((segment+1)/21f*Mathf.PI);int n=vh.currentVertCount;var c=new Color(.85f,1,.75f,.8f);
                vh.AddVert(new Vector3(cx+Mathf.Cos(angle)*rx,cy+Mathf.Sin(angle)*ry,0),c,Vector2.zero);
                vh.AddVert(new Vector3(cx+Mathf.Cos(next)*rx,cy+Mathf.Sin(next)*ry,0),c,Vector2.zero);
                vh.AddVert(new Vector3(cx+Mathf.Cos(next)*(rx+thickness),cy+Mathf.Sin(next)*(ry+thickness),0),c,Vector2.zero);
                vh.AddVert(new Vector3(cx+Mathf.Cos(angle)*(rx+thickness),cy+Mathf.Sin(angle)*(ry+thickness),0),c,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            }
            if(electric)for(int j=0;j<5;j++){
                float x=(Mathf.Repeat(j*.31f+phase*.4f,1.6f)-.8f)*w,y=(j%2==0?-.17f:.17f)*h+x*.12f,z=h*.065f;
                int n=vh.currentVertCount;var c=new Color(1,.95f,.45f,.9f);
                Vector2[] points={new Vector2(x+z,y+z),new Vector2(x-z*.2f,y),new Vector2(x+z*.35f,y),new Vector2(x-z,y-z),new Vector2(x+z*.05f,y-z*.1f),new Vector2(x-z*.45f,y-z*.1f)};
                foreach(var v in points)vh.AddVert(v,c,Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n+2,n+3,n+4);vh.AddTriangle(n+2,n+4,n+5);
            }
            if(icy)for(int j=0;j<6;j++){float x=(Mathf.Repeat(j*.23f+phase*.25f,1.4f)-.7f)*w,y=(j%2==0?-.17f:.17f)*h+x*.12f;int n=vh.currentVertCount;var c=new Color(.7f,.97f,1,.7f);float z=h*.025f;vh.AddVert(new Vector3(x,y+z,0),c,Vector2.zero);vh.AddVert(new Vector3(x-z*.5f,y,0),c,Vector2.zero);vh.AddVert(new Vector3(x,y-z,0),c,Vector2.zero);vh.AddVert(new Vector3(x+z*.5f,y,0),c,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
            for(int i=0;i<8;i++){
                float x=Mathf.Repeat(i*.173f+phase*.65f,1.6f)*w-w*.8f,y=(-.2f+i%4*.13f)*h;
                int n=vh.currentVertCount;var c=rudolph?new Color(.8f,1,1,.95f):unicorn?Color.HSVToRGB(Mathf.Repeat(phase+i*.16f,1),.5f,1):cat?new Color(1,.6f,.8f,.95f):monkey?new Color(1,.88f,.22f,.95f):trex?new Color(1,.67f,.25f,.9f):turtle?new Color(1,.85f,.35f,.9f):earth?new Color(1,.78f,.32f,.9f):ink?new Color(.86f,.5f,1,.85f):wind?new Color(.8f,1,.72f,.8f):electric?new Color(1,.88f,.18f,.9f):icy?new Color(.5f,.93f,1,.85f):i%3==0?new Color(1,.89f,.65f,.8f):new Color(1,.12f,.16f,.9f);
                vh.AddVert(new Vector3(x,y+x*.12f,0),c,Vector2.zero);vh.AddVert(new Vector3(x-w*.24f,y-h*.012f+(x-w*.24f)*.12f,0),c,Vector2.zero);vh.AddVert(new Vector3(x-w*.3f,y+h*.024f+(x-w*.3f)*.12f,0),c,Vector2.zero);vh.AddTriangle(n,n+1,n+2);
            }
        }
    }
}
