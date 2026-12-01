using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    // Repeat only the outermost pixel column of the banner, preserving its edge colors.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CutinPanelWings : MaskableGraphic
    {
        Sprite source;
        public override Texture mainTexture => (source ??= Resources.Load<Sprite>("Cutins/goat-approved")).texture;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float h=Mathf.Min(r.height*.86f,(r.width+24)/(1672f/941f)),w=h*1672/941;
            float left=-w/2,right=w/2;
            void Wing(float a,float b,float edge,float u){int n=vh.currentVertCount;float ya=(a-edge)*.09f*h/w,yb=(b-edge)*.09f*h/w;
                vh.AddVert(new Vector3(a,-h/2+ya,0),Color.white,new Vector2(u,0));vh.AddVert(new Vector3(a,h/2+ya,0),Color.white,new Vector2(u,1));
                vh.AddVert(new Vector3(b,h/2+yb,0),Color.white,new Vector2(u,1));vh.AddVert(new Vector3(b,-h/2+yb,0),Color.white,new Vector2(u,0));vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
            if(left>r.xMin)Wing(r.xMin-20,left+1,left,.001f);if(right<r.xMax)Wing(right-1,r.xMax+20,right,.999f);
        }
    }
}
