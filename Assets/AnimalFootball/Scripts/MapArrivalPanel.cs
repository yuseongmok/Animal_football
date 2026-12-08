using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    // Borrows the selected arena's lazy-loaded sprite. No extra download or texture copy.
    public sealed class MapArrivalPanel
    {
        public const float Seconds=2.4f;
        readonly ArenaController arena;readonly GameObject root;readonly CanvasGroup alpha;readonly Image image;
        readonly RectTransform picture,title,ruleTop,ruleBottom,band,slash,halo;
        readonly RectTransform[] motes=new RectTransform[30],rays=new RectTransform[8];readonly Image[] moteArt=new Image[30];
        readonly Text name;readonly Image flash;Color accent;string id;bool sounded;
        public MapArrivalPanel(ArenaController a,Transform parent){arena=a;
            root=new GameObject("Map arrival introduction",typeof(RectTransform),typeof(Image),typeof(CanvasGroup));root.transform.SetParent(parent,false);Stretch((RectTransform)root.transform);root.GetComponent<Image>().color=new Color(.08f,.16f,.18f);root.GetComponent<Image>().raycastTarget=false;alpha=root.GetComponent<CanvasGroup>();alpha.blocksRaycasts=false;
            picture=Box("Selected arena background",root.transform,Vector2.zero,Vector2.zero,Color.white);image=picture.GetComponent<Image>();image.preserveAspect=false;Stretch(picture);
            var tint=Box("Soft cinematic shade",root.transform,Vector2.zero,Vector2.zero,new Color(.02f,.08f,.12f,.2f));Stretch(tint);
            for(int i=0;i<motes.Length;i++){motes[i]=Box("Theme drifting particle "+i,root.transform,Vector2.zero,new Vector2(12,12),Color.white);moteArt[i]=motes[i].GetComponent<Image>();moteArt[i].sprite=arena.circleSprite;}
            halo=Box("Title impact ring",root.transform,new Vector2(0,-30),new Vector2(160,160),Color.white);halo.GetComponent<Image>().sprite=arena.ringSprite;
            for(int i=0;i<rays.Length;i++)rays[i]=Box("Impact speedline "+i,root.transform,Vector2.zero,new Vector2(190,3),Color.white);
            band=Box("Map name backdrop",root.transform,new Vector2(0,-30),new Vector2(2400,186),new Color(.03f,.12f,.16f,.84f));band.localRotation=Quaternion.Euler(0,0,-3);
            slash=Box("Banner highlight sweep",root.transform,new Vector2(-1100,-30),new Vector2(70,180),new Color(1,1,1,.12f));slash.localRotation=Quaternion.Euler(0,0,-18);
            title=new GameObject("Arena name",typeof(RectTransform),typeof(Text)).GetComponent<RectTransform>();title.SetParent(root.transform,false);title.anchorMin=title.anchorMax=new Vector2(.5f,.5f);title.anchoredPosition=new Vector2(0,-30);title.sizeDelta=new Vector2(1180,140);
            name=title.GetComponent<Text>();name.font=arena.ui.onlineStatus.font;name.fontSize=88;name.fontStyle=FontStyle.Bold;name.alignment=TextAnchor.MiddleCenter;name.color=new Color(1,.98f,.87f);name.raycastTarget=false;name.supportRichText=false;var outline=title.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.06f,.15f,.2f,.85f);outline.effectDistance=new Vector2(2,-2);var shadow=title.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(0,-5);shadow.effectColor=new Color(0,0,0,.28f);
            ruleTop=Box("Upper gold rule",root.transform,new Vector2(0,78),new Vector2(160,4),new Color(1,.81f,.25f));ruleBottom=Box("Lower gold rule",root.transform,new Vector2(0,-138),new Vector2(160,4),new Color(1,.81f,.25f));
            flash=Box("Brief title impact gleam",root.transform,Vector2.zero,Vector2.zero,new Color(1,1,.9f,0)).GetComponent<Image>();Stretch(flash.rectTransform);
            root.SetActive(false);
        }
        Sprite Art(){switch(id){case "jungle":return arena.GetComponent<JunglePresentation>().PreviewArtwork;case "glacier":return arena.GetComponent<GlacierPresentation>().PreviewArtwork;case "mushroom":return arena.GetComponent<MushroomPresentation>().PreviewArtwork;case "beach":return arena.GetComponent<BeachPresentation>().PreviewArtwork;default:return GameObject.Find("Grass and field markings")?.GetComponent<SpriteRenderer>()?.sprite;}}
        public bool ArtworkReady=>Art()!=null;
        public void Select(string mapId){id=mapId;sounded=false;accent=id=="jungle"?new Color(.73f,.96f,.28f):id=="glacier"?new Color(.6f,.94f,1):id=="mushroom"?new Color(1,.62f,.76f):id=="beach"?new Color(.37f,.95f,.91f):new Color(1,.82f,.28f);
            ruleTop.GetComponent<Image>().color=ruleBottom.GetComponent<Image>().color=accent;
            name.text=ArenaSimulation.MapName(id);image.sprite=null;arena.GetComponent<JunglePresentation>().Prepare(id);arena.GetComponent<GlacierPresentation>().Prepare(id);arena.GetComponent<MushroomPresentation>().Prepare(id);arena.GetComponent<BeachPresentation>().Prepare(id);}
        public void Render(float t,bool sound=false){root.SetActive(t<Seconds);if(t>=Seconds)return;var sprite=Art();image.enabled=sprite!=null;if(sprite!=null&&image.sprite!=sprite)image.sprite=sprite;
            float enter=Mathf.Clamp01(t/.32f),ease=1-Mathf.Pow(1-enter,3),leave=Mathf.Clamp01((t-(Seconds-.35f))/.35f);alpha.alpha=1-leave;
            // Slow camera drift behind a faster foreground layer gives a little depth.
            picture.localScale=Vector3.one*Mathf.Lerp(1.06f,1.025f,Mathf.Clamp01(t/Seconds));picture.anchoredPosition=new Vector2(Mathf.Sin(t*.8f)*9,Mathf.Cos(t*.65f)*5);
            float settle=Mathf.Max(0,t-.25f),bounce=Mathf.Sin(settle*23)*Mathf.Exp(-settle*10)*.11f;
            title.anchoredPosition=new Vector2((1-ease)*-650,-24+Mathf.Sin(settle*36)*Mathf.Exp(-settle*18)*5);
            title.localScale=new Vector3(1+.3f*(1-ease)+bounce,1+.45f*(1-ease)-bounce*.6f,1);title.localRotation=Quaternion.Euler(0,0,-3*(1-ease));name.color=new Color(1,.98f,.87f,Mathf.Clamp01(t/.12f));
            band.localScale=new Vector3(ease,1,1);band.anchoredPosition=new Vector2(0,-30+leave*70);
            ruleTop.anchoredPosition=new Vector2(-70*(1-ease),75);ruleBottom.anchoredPosition=new Vector2(70*(1-ease),-135);ruleTop.localScale=ruleBottom.localScale=new Vector3(ease*2.2f,1,1);
            slash.anchoredPosition=new Vector2(Mathf.Lerp(-1050,1050,Mathf.Clamp01((t-.4f)/1.1f)),-30);slash.GetComponent<Image>().color=new Color(1,1,1,t>.4f&&t<1.5f?.1f:0);
            float hit=Mathf.Clamp01((t-.2f)/.5f);halo.localScale=Vector3.one*(1+hit*5);halo.GetComponent<Image>().color=new Color(accent.r,accent.g,accent.b,t>.2f?(1-hit)*.35f:0);
            flash.color=new Color(1,1,.92f,Mathf.Max(0,1-Mathf.Abs(t-.26f)/.08f)*.14f);
            for(int i=0;i<rays.Length;i++){float side=i%2==0?-1:1,y=-220+(i/2)*145;var r=rays[i];r.anchoredPosition=new Vector2(side*(400+hit*420),y);r.localRotation=Quaternion.Euler(0,0,-side*y*.025f);r.localScale=new Vector3(1+hit,1,1);r.GetComponent<Image>().color=new Color(accent.r,accent.g,accent.b,t>.2f?(1-hit)*.65f:0);}
            for(int i=0;i<motes.Length;i++){
                float seed=i*.618034f,x=Mathf.Repeat(i*197.3f,1500)-750,y=Mathf.Repeat(i*131.7f,860)-430,phase=t*(.8f+i%3*.2f)+seed*6;
                var r=motes[i];r.localRotation=Quaternion.identity;float size=5+i%5*2;
                if(id=="jungle"){x+=Mathf.Sin(phase)*24;y-=t*(23+i%4*7);r.sizeDelta=new Vector2(size*1.7f,size*.65f);r.localRotation=Quaternion.Euler(0,0,phase*35);moteArt[i].color=new Color(.8f,.99f,.4f,.32f);}
                else if(id=="glacier"){x+=Mathf.Sin(phase)*18;y-=t*(24+i%5*9);r.sizeDelta=Vector2.one*size*.55f;moteArt[i].color=new Color(.94f,1,1,.6f);}
                else if(id=="beach"){x+=Mathf.Sin(phase)*20;y=(i%2==0?1:-1)*(320+Mathf.Sin(phase)*35);r.sizeDelta=new Vector2(size*2,size*.45f);moteArt[i].color=new Color(.94f,1,1,.55f);}
                else if(id=="mushroom"){x+=Mathf.Sin(phase)*22;y+=t*(12+i%5*4);r.sizeDelta=Vector2.one*size*.7f;moteArt[i].color=new Color(1,.92f,.56f,.25f+.3f*Mathf.Pow(Mathf.Sin(phase),2));}
                else{x+=t*(50+i%5*14);r.sizeDelta=new Vector2(size*.5f,size*1.5f);r.localRotation=Quaternion.Euler(0,0,phase*50);moteArt[i].color=i%2==0?new Color(1,.87f,.3f,.4f):new Color(1,1,1,.35f);}
                r.anchoredPosition=new Vector2(x,y);
            }
            if(sound&&t>=.25f&&!sounded){sounded=true;UISound.Cue("heavy");}
        }
        static RectTransform Box(string name,Transform parent,Vector2 at,Vector2 size,Color color){var g=new GameObject(name,typeof(RectTransform),typeof(Image));var r=(RectTransform)g.transform;r.SetParent(parent,false);r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=at;r.sizeDelta=size;g.GetComponent<Image>().color=color;g.GetComponent<Image>().raycastTarget=false;return r;}
        static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
    }
}

