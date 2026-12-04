using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    public sealed class InkScreen : MaskableGraphic
    {
        ArenaController arena; float remaining; readonly List<Rect> protectedAreas=new List<Rect>(); readonly Vector3[] corners=new Vector3[4];
        static readonly Vector4[] Blots={new Vector4(.5f,.51f,.44f,.48f)};
        float splatScale, drip;
        Material inkMaterial;
        Rect renderedBounds;
        readonly Vector4[] safeRects=new Vector4[16];
        readonly Vector4[] safeRadii=new Vector4[16];
        protected override void OnDestroy(){base.OnDestroy();if(inkMaterial!=null)Destroy(inkMaterial);}
        public static InkScreen Build(ArenaController a)
        {
            var go=new GameObject("Opponent ink on screen",typeof(RectTransform),typeof(CanvasRenderer));go.transform.SetParent(a.ui.hud.transform,false);go.transform.SetAsFirstSibling();
            var r=(RectTransform)go.transform;r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            var screen=go.AddComponent<InkScreen>();screen.arena=a;screen.raycastTarget=false;
            screen.inkMaterial=new Material(Resources.Load<Shader>("InkScreenMask"));screen.material=screen.inkMaterial;return screen;
        }
        void LateUpdate(){var m=arena.Match;SetRemaining(arena.InMatch&&m!=null&&m.phase=="playing"&&m.goalDelay<=0&&arena.Mode!=ArenaMode.LocalVersus?m.players[arena.LocalSide].ink:0);}
        public void SetRemaining(float seconds){bool changed=(remaining>0)!=(seconds>0);remaining=seconds;float arrival=Mathf.Clamp01((1.5f-seconds)/.11f);float scale=Mathf.Lerp(.28f,1,1-Mathf.Pow(1-arrival,3));bool growing=Mathf.Abs(scale-splatScale)>.001f;splatScale=scale;float sag=Mathf.Clamp01((1.5f-seconds-.12f)/1.1f);bool flowing=Mathf.Abs(sag-drip)>.004f;drip=sag;canvasRenderer.SetAlpha(Mathf.Clamp01(seconds/.18f));if(changed||growing||flowing)SetVerticesDirty();}
        void Protect(Transform t,bool circular=false){if(t==null||!t.gameObject.activeInHierarchy||!(t is RectTransform r))return;var label=t.GetComponent<Text>();if(label!=null&&(string.IsNullOrWhiteSpace(label.text)||label.color.a<=0))return;r.GetWorldCorners(corners);Vector2 lo=new Vector2(float.PositiveInfinity,float.PositiveInfinity),hi=new Vector2(float.NegativeInfinity,float.NegativeInfinity);foreach(var corner in corners){Vector2 p=rectTransform.InverseTransformPoint(corner);lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);}var safe=Rect.MinMaxRect(lo.x-7,lo.y-7,hi.x+7,hi.y+7);int index=protectedAreas.Count;if(index>=safeRects.Length)return;protectedAreas.Add(safe);safeRects[index]=new Vector4(safe.center.x,safe.center.y,safe.width*.5f,safe.height*.5f);safeRadii[index]=new Vector4(circular?Mathf.Min(safe.width,safe.height)*.5f:Mathf.Min(22,Mathf.Min(safe.width,safe.height)*.25f),0,0,0);}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();if(remaining<=0||arena==null)return;protectedAreas.Clear();var u=arena.ui;
            Protect(u.joystick.transform,true);Protect(u.dash.transform,true);Protect(u.bump.transform,true);Protect(u.skill.transform,true);Protect(u.ultimate.transform,true);Protect(u.back.transform);Protect(u.help.transform);Protect(u.charge.transform);Protect(u.bringBall.transform);Protect(u.score.transform.parent);Protect(u.controlsHint.transform);Protect(u.motionLabel.transform);
            var r=rectTransform.rect;renderedBounds=r;
            inkMaterial.SetInt("_SafeCount",protectedAreas.Count);inkMaterial.SetVectorArray("_SafeRects",safeRects);inkMaterial.SetVectorArray("_SafeRadii",safeRadii);
            Color LiquidColor(Vector4 v)=>Color.Lerp(new Color(.022f,.006f,.038f,1),new Color(.13f,.045f,.19f,1),Mathf.Clamp01(v.w)*.7f);
            void Triangle(Vector4 a,Vector4 b,Vector4 c,Color? tint=null){int offset=vh.currentVertCount;
                void Vertex(Vector4 v){var paint=tint??LiquidColor(v);paint.a*=v.z;vh.AddVert(new Vector3(v.x,v.y,0),paint,Vector2.zero);}
                Vertex(a);Vertex(b);Vertex(c);vh.AddTriangle(offset,offset+1,offset+2);
            }
            for(int i=0;i<Blots.Length;i++){var blob=Blots[i];var center=new Vector4(r.xMin+blob.x*r.width,r.yMin+blob.y*r.height,1,0);Vector4 Edge(float angle,float scale,float alpha){// Broad smooth lobes form rounded beads; gravity changes Y only, never stretches a radial spike.
                    float Bump(float at,float width)=>Mathf.Exp(-Mathf.Pow((angle-at)/width,2));
                    float noise=1+.055f*Mathf.Sin(angle*3+.8f)+.025f*Mathf.Sin(angle*5-1.2f)+.12f*Bump(.65f,.30f)+.10f*Bump(2.55f,.28f)+.10f*Bump(3.30f,.30f);
                    float early=Mathf.SmoothStep(0,1,Mathf.Clamp01(drip*1.3f)),middle=Mathf.SmoothStep(0,1,Mathf.Clamp01((drip-.08f)*1.1f)),late=Mathf.SmoothStep(0,1,Mathf.Clamp01((drip-.22f)*1.25f));
                    float hang=(.022f+.075f*early)*Bump(4.03f,.24f)+(.025f+.10f*middle)*Bump(4.72f,.22f)+(.018f+.085f*late)*Bump(5.40f,.25f);
                    float x=center.x+Mathf.Cos(angle)*blob.z*r.width*.83f*noise*scale*splatScale;
                    float y=center.y+(Mathf.Sin(angle)*blob.w*.83f*noise-hang)*r.height*scale*splatScale;
                    return new Vector4(x,y,alpha,scale);}
                for(int n=0;n<192;n++){float angle=n*Mathf.PI*2/192,next=(n+1)*Mathf.PI*2/192;var a=Edge(angle,1,1);var b=Edge(next,1,1);var ao=Edge(angle,1.018f,0);var bo=Edge(next,1.018f,0);Vector4 left=center,right=center;for(int ring=1;ring<=4;ring++){float radius=ring/4f;var nextLeft=Edge(angle,radius,1);var nextRight=Edge(next,radius,1);Triangle(left,nextLeft,nextRight);if(ring>1)Triangle(left,nextRight,right);left=nextLeft;right=nextRight;}Triangle(a,ao,b);Triangle(b,ao,bo);}
                // Short reflected highlights sit on top of the opaque ink, not transparent windows.
                foreach(var arc in new[]{new Vector2(1.95f,2.7f),new Vector2(3.35f,3.75f),new Vector2(.35f,.68f)})for(int n=0;n<24;n++){float t=n/24f,nt=(n+1)/24f,angle=Mathf.Lerp(arc.x,arc.y,t),next=Mathf.Lerp(arc.x,arc.y,nt);float opacity=Mathf.Sin(t*Mathf.PI),nextOpacity=Mathf.Sin(nt*Mathf.PI);Vector4 a=Edge(angle,.937f,opacity),b=Edge(next,.937f,nextOpacity),c=Edge(angle,.951f,opacity),d=Edge(next,.951f,nextOpacity);var shine=new Color(.34f,.20f,.43f,.75f);Triangle(a,b,c,shine);Triangle(b,d,c,shine);}
            }
        }
    }
}
