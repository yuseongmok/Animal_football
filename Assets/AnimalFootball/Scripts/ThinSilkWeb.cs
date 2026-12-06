using System.Collections.Generic;
using UnityEngine;
namespace AnimalFootball
{
    // One small shared mesh: thin translucent silk, no opaque image over the playfield.
    public sealed class ThinSilkWeb : MonoBehaviour
    {
        MeshRenderer display;MaterialPropertyBlock tint;
        public static Mesh CreateMesh()
        {
            var vertices=new List<Vector3>();var triangles=new List<int>();var colors=new List<Color>();
            void Segment(Vector2 a,Vector2 b){var d=(b-a).normalized;var n=new Vector2(-d.y,d.x)*.007f;int k=vertices.Count;vertices.Add(a-n);vertices.Add(a+n);vertices.Add(b+n);vertices.Add(b-n);triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});for(int j=0;j<4;j++)colors.Add(Color.white);}
            Vector2 Point(float a,float r)=>new Vector2(Mathf.Cos(a)*r,Mathf.Sin(a)*r);
            for(int spoke=0;spoke<8;spoke++)Segment(Vector2.zero,Point(spoke*Mathf.PI/4,1));
            foreach(float radius in new[]{.3f,.6f,1f})for(int sector=0;sector<8;sector++)for(int j=0;j<6;j++){
                float a=j/6f,b=(j+1)/6f;Segment(Point((sector+a)*Mathf.PI/4,radius*(1-.09f*Mathf.Sin(a*Mathf.PI))),Point((sector+b)*Mathf.PI/4,radius*(1-.09f*Mathf.Sin(b*Mathf.PI))));
            }
            var mesh=new Mesh{name="Thin jungle silk"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetColors(colors);mesh.RecalculateBounds();return mesh;
        }
        public static ThinSilkWeb Create(Transform parent,Mesh mesh,Material material)
        {
            var go=new GameObject("Thin translucent spiderweb");go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var web=go.AddComponent<ThinSilkWeb>();web.display=go.AddComponent<MeshRenderer>();web.display.sharedMaterial=material;web.display.sortingOrder=8;web.tint=new MaterialPropertyBlock();return web;
        }
        public void Present(bool visible,Vector3 at,float radius,float alpha)
        {
            display.enabled=visible;if(!visible)return;transform.position=at;transform.localScale=Vector3.one*radius;
            tint.SetColor("_Color",new Color(.94f,1,.93f,.55f*alpha));display.SetPropertyBlock(tint);
        }
    }
}
