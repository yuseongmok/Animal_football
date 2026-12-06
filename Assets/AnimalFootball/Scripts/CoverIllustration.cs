using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    // Compute cropping from the final UI rectangle, including camera render targets.
    public sealed class CoverIllustration : Image
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            base.OnPopulateMesh(mesh);
            if(sprite==null)return;
            var r=GetPixelAdjustedRect();if(r.height<=0||r.width<=0)return;
            float imageAspect=sprite.rect.width/sprite.rect.height,viewAspect=r.width/r.height;
            float ux=Mathf.Min(1,viewAspect/imageAspect),uy=Mathf.Min(1,imageAspect/viewAspect);
            UIVertex v=new UIVertex();
            for(int i=0;i<mesh.currentVertCount;i++){
                mesh.PopulateUIVertex(ref v,i);v.uv0.x=.5f+(v.uv0.x-.5f)*ux;v.uv0.y=.5f+(v.uv0.y-.5f)*uy;mesh.SetUIVertex(v,i);
            }
        }
        public static CoverIllustration Create(Transform parent,string name,Sprite source)
        {
            var g=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(CoverIllustration));
            var image=g.GetComponent<CoverIllustration>();g.transform.SetParent(parent,false);
            FlowUI.Stretch(image.rectTransform,-16);image.sprite=source;image.raycastTarget=false;image.preserveAspect=false;return image;
        }
    }
}
