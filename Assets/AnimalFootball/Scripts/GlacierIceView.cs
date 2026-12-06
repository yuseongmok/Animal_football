using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball
{
    // The silhouette uses the same radial function as server collision, not a decorative oval.
    public sealed class GlacierIceView
    {
        readonly GameObject root;readonly Mesh mesh,sparkles;readonly MeshRenderer sparkleRenderer;
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();GlacierIceState previous;
        public GlacierIceView(Transform parent,Material material){
            root=new GameObject("Organic frozen pond");root.transform.SetParent(parent,false);
            mesh=new Mesh{name="Frost rim, translucent ice and reflections"};root.AddComponent<MeshFilter>().sharedMesh=mesh;var r=root.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.sortingOrder=-90;
            var shine=new GameObject("Ice glints");shine.transform.SetParent(root.transform,false);sparkles=new Mesh{name="Small crystal sparkles"};shine.AddComponent<MeshFilter>().sharedMesh=sparkles;sparkleRenderer=shine.AddComponent<MeshRenderer>();sparkleRenderer.sharedMaterial=material;sparkleRenderer.sortingOrder=-88;
        }
        public void Present(GlacierIceState p,float clock){root.SetActive(p!=null);if(p==null)return;
            if(previous==null||previous.x!=p.x||previous.y!=p.y||previous.rx!=p.rx||previous.ry!=p.ry||previous.angle!=p.angle||previous.seed!=p.seed){
                previous=new GlacierIceState{x=p.x,y=p.y,rx=p.rx,ry=p.ry,angle=p.angle,seed=p.seed};Build(p);
                root.transform.localPosition=ArenaSimulation.World(p.x,p.y);root.transform.localRotation=Quaternion.Euler(0,0,-p.angle*Mathf.Rad2Deg);
            }
            block.SetColor("_Color",new Color(1,1,1,.45f+.4f*Mathf.Sin(clock*2.2f+p.seed)));sparkleRenderer.SetPropertyBlock(block);
        }
        void Build(GlacierIceState p){
            var v=new List<Vector3>();var colors=new List<Color>();var triangles=new List<int>();
            Vector3 Point(float x,float y)=>new Vector3(x*p.rx/50,-y*p.ry/50,0);
            void Tri(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc){int n=v.Count;v.Add(a);v.Add(b);v.Add(c);colors.Add(ca);colors.Add(cb);colors.Add(cc);triangles.Add(n);triangles.Add(n+1);triangles.Add(n+2);}
            void Flat(Vector3 a,Vector3 b,Vector3 c,Color color)=>Tri(a,b,c,color,color,color);
            Vector3 Rim(float t,float scale){float r=ArenaSimulation.IceRadius(t,p.seed)*scale;return Point(Mathf.Cos(t)*r,Mathf.Sin(t)*r);}
            void Band(float inner,float outer,Color a,Color b){for(int i=0;i<96;i++){float t=i*Mathf.PI/48,u=(i+1)*Mathf.PI/48;Tri(Rim(t,inner),Rim(t,outer),Rim(u,outer),a,b,b);Tri(Rim(t,inner),Rim(u,outer),Rim(u,inner),a,b,a);}}
            var edge=new Color(.2f,.58f,.78f,.88f);var center=new Color(.64f,.91f,1,.88f);
            for(int i=0;i<96;i++){float t=i*Mathf.PI/48,u=(i+1)*Mathf.PI/48;Tri(Vector3.zero,Rim(t,.98f),Rim(u,.98f),center,edge,edge);}
            Band(.9f,.985f,new Color(.57f,.87f,.97f,.12f),new Color(.82f,.97f,1,.8f));
            Band(.985f,1.012f,new Color(.92f,1,1,.92f),new Color(.64f,.86f,.94f,.22f));
            // Broad diagonal reflections clipped within the exact organic silhouette.
            for(int band=0;band<3;band++)for(int k=0;k<70;k++){
                float x=-1.05f+k*.03f,y=-.48f+band*.42f+.38f*x,w=band==1?.085f:.025f;
                bool Inside(float px,float py)=>Mathf.Sqrt(px*px+py*py)<ArenaSimulation.IceRadius(Mathf.Atan2(py,px),p.seed)*.88f;
                if(!Inside(x,y-w)||!Inside(x+.03f,y+.012f+w))continue;var c=new Color(.92f,1,1,band==1?.29f:.45f);
                Flat(Point(x,y-w),Point(x+.03f,y+.012f-w),Point(x+.03f,y+.012f+w),c);Flat(Point(x,y-w),Point(x+.03f,y+.012f+w),Point(x,y+w),c);
            }
            // Hairline fractures and tiny trapped air bubbles stay subtle under the action.
            void Stroke(Vector2 a,Vector2 b,float width,Color c){var d=(b-a).normalized;var n=new Vector2(-d.y,d.x)*width;Flat(Point(a.x+n.x,a.y+n.y),Point(a.x-n.x,a.y-n.y),Point(b.x-n.x,b.y-n.y),c);Flat(Point(a.x+n.x,a.y+n.y),Point(b.x-n.x,b.y-n.y),Point(b.x+n.x,b.y+n.y),c);}
            var frost=new Color(.88f,.98f,1,.5f);Stroke(new Vector2(-.62f,.4f),new Vector2(-.28f,.18f),.004f,frost);Stroke(new Vector2(-.28f,.18f),new Vector2(-.04f,.31f),.003f,frost);Stroke(new Vector2(-.28f,.18f),new Vector2(-.25f,-.02f),.003f,frost);
            for(int i=0;i<9;i++){float t=i*2.399f+p.seed,r=.4f+(i%3)*.15f,x=Mathf.Cos(t)*r,y=Mathf.Sin(t)*r;float size=.008f+(i%3)*.004f;for(int k=0;k<10;k++){float a=k*Mathf.PI/5,b=(k+1)*Mathf.PI/5;Flat(Point(x,y),Point(x+Mathf.Cos(a)*size,y+Mathf.Sin(a)*size),Point(x+Mathf.Cos(b)*size,y+Mathf.Sin(b)*size),new Color(.9f,1,1,.45f));}}
            Apply(mesh,v,colors,triangles);v.Clear();colors.Clear();triangles.Clear();
            for(int i=0;i<3;i++){float t=p.seed+i*2.1f,x=Mathf.Cos(t)*.65f,y=Mathf.Sin(t)*.6f;var c=new Color(.95f,1,1,.85f);Flat(Point(x-.028f,y),Point(x,y-.06f),Point(x+.028f,y),c);Flat(Point(x-.028f,y),Point(x+.028f,y),Point(x,y+.06f),c);}
            Apply(sparkles,v,colors,triangles);
        }
        static void Apply(Mesh m,List<Vector3> v,List<Color> colors,List<int> triangles){m.Clear();m.SetVertices(v);m.SetColors(colors);m.SetTriangles(triangles,0);m.uv=new Vector2[v.Count];m.RecalculateBounds();}
        public void Dispose(){Object.Destroy(mesh);Object.Destroy(sparkles);Object.Destroy(root);}
    }
}
