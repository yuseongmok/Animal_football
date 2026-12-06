using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    // Borrows the selected arena's lazy-loaded sprite. No extra download or texture copy.
    public sealed class MapArrivalPanel
    {
        public const float Seconds=2.4f;
        readonly ArenaController arena;readonly GameObject root;readonly CanvasGroup alpha;readonly Image image;
        readonly RectTransform picture,title,ruleTop,ruleBottom;readonly Text name;string id;
        public MapArrivalPanel(ArenaController a,Transform parent){arena=a;
            root=new GameObject("Map arrival introduction",typeof(RectTransform),typeof(Image),typeof(CanvasGroup));root.transform.SetParent(parent,false);Stretch((RectTransform)root.transform);root.GetComponent<Image>().color=new Color(.08f,.16f,.18f);root.GetComponent<Image>().raycastTarget=false;alpha=root.GetComponent<CanvasGroup>();alpha.blocksRaycasts=false;
            picture=Box("Selected arena background",root.transform,Vector2.zero,Vector2.zero,Color.white);image=picture.GetComponent<Image>();image.preserveAspect=false;Stretch(picture);
            var tint=Box("Soft cinematic shade",root.transform,Vector2.zero,Vector2.zero,new Color(.02f,.08f,.12f,.2f));Stretch(tint);
            var band=Box("Map name backdrop",root.transform,new Vector2(0,-30),new Vector2(2400,210),new Color(.03f,.12f,.16f,.72f));
            title=new GameObject("Arena name",typeof(RectTransform),typeof(Text)).GetComponent<RectTransform>();title.SetParent(root.transform,false);title.anchorMin=title.anchorMax=new Vector2(.5f,.5f);title.anchoredPosition=new Vector2(0,-30);title.sizeDelta=new Vector2(1180,140);
            name=title.GetComponent<Text>();name.font=arena.ui.onlineStatus.font;name.fontSize=78;name.fontStyle=FontStyle.Bold;name.alignment=TextAnchor.MiddleCenter;name.color=new Color(1,.98f,.87f);name.raycastTarget=false;name.supportRichText=false;var shadow=title.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(0,-5);shadow.effectColor=new Color(0,0,0,.28f);
            ruleTop=Box("Upper gold rule",root.transform,new Vector2(0,78),new Vector2(160,4),new Color(1,.81f,.25f));ruleBottom=Box("Lower gold rule",root.transform,new Vector2(0,-138),new Vector2(160,4),new Color(1,.81f,.25f));
            root.SetActive(false);
        }
        Sprite Art(){switch(id){case "jungle":return arena.GetComponent<JunglePresentation>().PreviewArtwork;case "glacier":return arena.GetComponent<GlacierPresentation>().PreviewArtwork;case "mushroom":return arena.GetComponent<MushroomPresentation>().PreviewArtwork;case "beach":return arena.GetComponent<BeachPresentation>().PreviewArtwork;default:return GameObject.Find("Grass and field markings")?.GetComponent<SpriteRenderer>()?.sprite;}}
        public bool ArtworkReady=>Art()!=null;
        public void Select(string mapId){id=mapId;name.text=ArenaSimulation.MapName(id);image.sprite=null;arena.GetComponent<JunglePresentation>().Prepare(id);arena.GetComponent<GlacierPresentation>().Prepare(id);arena.GetComponent<MushroomPresentation>().Prepare(id);arena.GetComponent<BeachPresentation>().Prepare(id);}
        public void Render(float t){root.SetActive(t<Seconds);if(t>=Seconds)return;var sprite=Art();image.enabled=sprite!=null;if(sprite!=null&&image.sprite!=sprite){image.sprite=sprite;}
            float enter=1-Mathf.Pow(1-Mathf.Clamp01(t/.55f),3),leave=Mathf.Clamp01((t-(Seconds-.35f))/.35f);alpha.alpha=1-leave;
            picture.localScale=Vector3.one*Mathf.Lerp(1.035f,1f,Mathf.Clamp01(t/Seconds));
            title.anchoredPosition=new Vector2(0,-30-35*(1-enter));title.localScale=Vector3.one*(.92f+.08f*enter);name.color=new Color(1,.98f,.87f,enter);
            ruleTop.localScale=ruleBottom.localScale=new Vector3(enter,1,1);
        }
        static RectTransform Box(string name,Transform parent,Vector2 at,Vector2 size,Color color){var g=new GameObject(name,typeof(RectTransform),typeof(Image));var r=(RectTransform)g.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=at;r.sizeDelta=size;g.GetComponent<Image>().color=color;g.GetComponent<Image>().raycastTarget=false;return r;}
        static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
    }
}
