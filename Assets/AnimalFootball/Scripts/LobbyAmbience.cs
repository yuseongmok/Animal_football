using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    // Small procedural decorations reuse UI geometry: no video or extra texture downloads.
    [DefaultExecutionOrder(140)]
    public sealed class LobbyAmbience : MonoBehaviour
    {
        struct Entry { public RectTransform rect; public Vector2 at; public CanvasGroup fade; public float delay; }
        readonly List<Entry> entries=new List<Entry>();
        readonly List<RectTransform> clouds=new List<RectTransform>();
        readonly List<LobbyWindGraphic> flags=new List<LobbyWindGraphic>();
        ArenaFrontEnd front; RectTransform root,hero,ball; Vector2 heroAt,ballAt;
        bool built,visible; float entered; Sprite selected; float selectedAt;
        public void Build(ArenaFrontEnd front,RectTransform root,RectTransform ball)
        {
            if(built)return;built=true;this.front=front;this.root=root;this.ball=ball;hero=front.hero.rectTransform;heroAt=hero.anchoredPosition;ballAt=ball.anchoredPosition;
            var sky=new GameObject("Living stadium",typeof(RectTransform),typeof(Canvas));var layer=(RectTransform)sky.transform;layer.SetParent(root,false);FlowUI.Stretch(layer,0);layer.SetSiblingIndex(1);
            for(int i=0;i<3;i++){var g=Graphic(layer,"Drifting cloud "+i,new Vector2(-450+i*420,235+i%2*35),new Vector2(180+i*30,65));g.cloud=true;g.color=new Color(1,.98f,.9f,.8f);clouds.Add(g.rectTransform);}
            for(int i=0;i<2;i++){var g=Graphic(layer,"Waving stadium flag "+i,new Vector2(i==0?-635:635,85),new Vector2(72,100));g.color=i==0?new Color(.18f,.67f,.45f):new Color(1,.66f,.1f);flags.Add(g);}
            foreach(RectTransform child in root){if(child==layer||child.name=="Stadium background")continue;var fade=child.gameObject.AddComponent<CanvasGroup>();float delay=child==hero?.12f:child.anchoredPosition.y>250?.04f:child.anchoredPosition.y< -280?.36f:child.anchoredPosition.x>0?.26f:.18f;entries.Add(new Entry{rect=child,at=child.anchoredPosition,fade=fade,delay=delay});}
        }
        static LobbyWindGraphic Graphic(Transform parent,string name,Vector2 at,Vector2 size){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(LobbyWindGraphic));go.transform.SetParent(parent,false);FlowUI.Place((RectTransform)go.transform,at,size);var g=go.GetComponent<LobbyWindGraphic>();g.raycastTarget=false;return g;}
        void LateUpdate()
        {
            if(!built)return;
            if(!front.home.activeInHierarchy){visible=false;return;}
            if(!visible){visible=true;entered=Time.unscaledTime;selected=front.hero.sprite;selectedAt=0;}
            float t=Time.unscaledTime-entered;
            if(selected!=front.hero.sprite){selected=front.hero.sprite;selectedAt=t;}
            Render(t);
        }
        public void Render(float t)
        {
            if(!built)return;
            foreach(var e in entries){float p=Mathf.Clamp01((t-e.delay)/.42f),ease=1-Mathf.Pow(1-p,3);e.fade.alpha=ease;e.fade.interactable=p>=.85f;e.fade.blocksRaycasts=p>=.85f;e.rect.anchoredPosition=e.at+new Vector2(0,-24*(1-ease));}
            float width=Mathf.Max(1400,root.rect.width);
            for(int i=0;i<clouds.Count;i++)clouds[i].anchoredPosition=new Vector2(Mathf.Repeat(i*420+200+t*(7+i*3),width+400)-(width+400)*.5f,235+i%2*35+Mathf.Sin(t*.3f+i)*4);
            for(int i=0;i<flags.Count;i++){flags[i].phase=t*3+i;flags[i].SetVerticesDirty();flags[i].rectTransform.anchoredPosition=new Vector2((i==0?-1:1)*(width*.5f-65),85);}
            float breath=Mathf.Sin(t*2),greeting=Mathf.Sin(Mathf.Clamp01((t-selectedAt)/.6f)*Mathf.PI);
            float cycle=Mathf.Repeat(t,8),hop=cycle>6?Mathf.Sin(Mathf.Clamp01((cycle-6)/.65f)*Mathf.PI):0;
            hero.localScale=new Vector3(1-breath*.009f,1+breath*.013f+greeting*.06f,1);
            hero.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*.75f)*1.5f-greeting*6-hop*5);
            hero.anchoredPosition+=new Vector2(hop*5,hop*9);
            ball.anchoredPosition+=new Vector2(hop*16,Mathf.Abs(Mathf.Sin(cycle>6?(cycle-6)*4:0))* (cycle>6&&cycle<7.5f?12:0));
            ball.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*.8f)*4+hop*-18);
        }
    }
    public sealed class LobbyWindGraphic : MaskableGraphic
    {
        public bool cloud; public float phase;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            void Oval(float x,float y,float rx,float ry,Color c){int n=vh.currentVertCount;vh.AddVert(new Vector3(x,y),c,Vector2.zero);for(int i=0;i<=24;i++){float a=i*Mathf.PI*2/24;vh.AddVert(new Vector3(x+Mathf.Cos(a)*rx,y+Mathf.Sin(a)*ry),c,Vector2.zero);if(i>0)vh.AddTriangle(n,n+i,n+i+1);}}
            if(cloud){Oval(0,-r.height*.14f,r.width*.48f,r.height*.2f,color);Oval(-r.width*.2f,0,r.width*.2f,r.height*.32f,color);Oval(r.width*.02f,r.height*.11f,r.width*.24f,r.height*.4f,color);Oval(r.width*.28f,0,r.width*.18f,r.height*.26f,color);return;}
            // The pole stays planted while the cloth ripples towards its free edge.
            int n=vh.currentVertCount;var pole=new Color(.35f,.22f,.1f);vh.AddVert(new Vector3(-r.width*.45f,-r.height*.5f),pole,Vector2.zero);vh.AddVert(new Vector3(-r.width*.45f,r.height*.5f),pole,Vector2.zero);vh.AddVert(new Vector3(-r.width*.4f,r.height*.5f),pole,Vector2.zero);vh.AddVert(new Vector3(-r.width*.4f,-r.height*.5f),pole,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            for(int i=0;i<=12;i++){float u=i/12f,x=-r.width*.4f+u*r.width*.85f,wave=Mathf.Sin(phase-u*4)*u*5;var tint=Color.Lerp(color,color*.82f,(Mathf.Sin(phase-u*4)+1)*.12f);tint.a=1;vh.AddVert(new Vector3(x,r.height*.43f+wave),tint,Vector2.zero);vh.AddVert(new Vector3(x,r.height*.05f+wave+u*7),tint,Vector2.zero);if(i>0){int k=vh.currentVertCount-4;vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k+1,k+3,k+2);}}
        }
    }
}
