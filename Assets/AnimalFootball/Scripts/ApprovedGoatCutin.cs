using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball
{
    public sealed class ApprovedGoatCutin
    {
        readonly ArenaUI ui;readonly RectTransform root,groupRoot,panel,goat,title;
        readonly Vector2 originalSize,originalMin,originalMax,originalPosition;
        readonly CanvasGroup group;readonly CutinRibbon effects; readonly bool icy,electric,wind,ink,earth,turtle,trex,monkey,fox,cat,unicorn,rudolph; readonly RectTransform[] ice=new RectTransform[2];
        static float Ease(float t)=>1-Mathf.Pow(1-Mathf.Clamp01(t),3);
        public ApprovedGoatCutin(ArenaUI ui, bool penguin=false, bool rabbit=false, bool giraffe=false, bool octopus=false, bool elephant=false, bool turtle=false, bool trex=false, bool monkey=false, bool fox=false, bool cat=false, bool unicorn=false,bool rudolph=false)
        {
            this.ui=ui;icy=penguin;electric=rabbit;wind=giraffe;ink=octopus;earth=elephant;this.turtle=turtle;this.trex=trex;this.monkey=monkey;this.fox=fox;this.cat=cat;this.unicorn=unicorn;this.rudolph=rudolph;root=(RectTransform)ui.cutin.transform;originalSize=root.sizeDelta;originalMin=root.anchorMin;originalMax=root.anchorMax;originalPosition=root.anchoredPosition;
            groupRoot=FlowUI.Box(root,rudolph?"Rudolph layered cutin":unicorn?"Unicorn layered cutin":cat?"Cat layered cutin":fox?"Fox layered cutin":monkey?"Monkey layered cutin":trex?"Trex layered cutin":turtle?"Turtle layered cutin":earth?"Elephant layered cutin":ink?"Octopus layered cutin":wind?"Giraffe layered cutin":electric?"Rabbit layered cutin":icy?"Penguin layered cutin":"Approved goat cutin",Vector2.zero,Vector2.zero,Color.clear);FlowUI.Stretch(groupRoot,0);
            group=groupRoot.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
            panel=Ribbon(groupRoot,"Continuous ribbon",false).rectTransform;
            effects=Ribbon(panel,"Speed effects",true);panel.GetComponent<CutinRibbon>().icy=icy;effects.icy=icy;panel.GetComponent<CutinRibbon>().electric=electric;effects.electric=electric;panel.GetComponent<CutinRibbon>().wind=wind;effects.wind=wind;panel.GetComponent<CutinRibbon>().ink=ink;effects.ink=ink;panel.GetComponent<CutinRibbon>().earth=earth;effects.earth=earth;panel.GetComponent<CutinRibbon>().turtle=turtle;effects.turtle=turtle;panel.GetComponent<CutinRibbon>().trex=trex;effects.trex=trex;panel.GetComponent<CutinRibbon>().monkey=monkey;effects.monkey=monkey;panel.GetComponent<CutinRibbon>().fox=fox;effects.fox=fox;panel.GetComponent<CutinRibbon>().cat=cat;effects.cat=cat;panel.GetComponent<CutinRibbon>().unicorn=unicorn;effects.unicorn=unicorn;panel.GetComponent<CutinRibbon>().rudolph=rudolph;effects.rudolph=rudolph;
            var composition=FlowUI.Box(groupRoot,"Safe composition",Vector2.zero,Vector2.zero,Color.clear);FlowUI.Stretch(composition,0);
            var fit=composition.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1400f/760;
            if(icy)for(int i=0;i<2;i++){ice[i]=Picture(composition,"Ice penguin "+i,"penguin-character",new Vector2(.41f,.18f+i*.45f),new Vector2(.58f,.42f+i*.45f));ice[i].GetComponent<Image>().color=new Color(.45f,.94f,1,.65f);}
            goat=Picture(composition,rudolph?"Rudolph character":unicorn?"Unicorn character":cat?"Cat character":fox?"Fox character":monkey?"Monkey character":trex?"Trex character":turtle?"Turtle character":earth?"Elephant character":ink?"Octopus character":wind?"Giraffe character":electric?"Rabbit character":icy?"Penguin character":"Goat character",rudolph?"rudolph-character":unicorn?"unicorn-character":cat?"cat-character":fox?"fox-character":monkey?"monkey-character":trex?"trex-character":turtle?"turtle-character":earth?"elephant-character":ink?"octopus-character":wind?"giraffe-character":electric?"rabbit-character":icy?"penguin-character":"goat-character",new Vector2(.01f,.02f),new Vector2(.58f,.99f));
            if(!icy&&!electric&&!wind&&!ink&&!earth&&!turtle&&!trex&&!monkey&&!fox&&!cat&&!unicorn&&!rudolph)title=Picture(composition,"Skill lettering","goat-title",new Vector2(.55f,.25f),new Vector2(.96f,.72f));
            else {var text=FlowUI.Label(composition,ui,rudolph?"산타":unicorn?"무지개길":cat?"냥냥펀치":fox?"환영의 공":monkey?"바나나\n발사":trex?"포효":turtle?"껍질발사":earth?"파멸의\n일격":ink?"먹물\n폭발":wind?"회전\n회오리":electric?"쩜프킥":"황제펭귄\\n슛".Replace("\\n","\n"),110,Vector2.zero,Vector2.zero);text.name="Skill lettering";text.fontStyle=FontStyle.BoldAndItalic;text.color=Color.white;title=text.rectTransform;title.anchorMin=new Vector2(.54f,.25f);title.anchorMax=new Vector2(.98f,.76f);title.offsetMin=title.offsetMax=Vector2.zero;var outline=text.gameObject.AddComponent<Outline>();outline.effectColor=electric?new Color(.24f,.09f,.02f):new Color(.02f,.12f,.25f);outline.effectDistance=new Vector2(3,-3);}
            groupRoot.gameObject.SetActive(false);
        }
        static CutinRibbon Ribbon(Transform parent,string name,bool fx){var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(CutinRibbon));go.transform.SetParent(parent,false);FlowUI.Stretch((RectTransform)go.transform,0);var g=go.GetComponent<CutinRibbon>();g.effects=fx;g.raycastTarget=false;return g;}
        static RectTransform Picture(Transform parent,string name,string asset,Vector2 min,Vector2 max){var r=FlowUI.Box(parent,name,Vector2.zero,Vector2.zero,Color.white);r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var i=r.GetComponent<Image>();i.sprite=Resources.Load<Sprite>("Cutins/"+asset);i.preserveAspect=true;return r;}
        public void Hide(){groupRoot.gameObject.SetActive(false);}
        public void Render(bool visible,float elapsed,float remaining)
        {
            groupRoot.gameObject.SetActive(visible);ui.cutinPortrait.gameObject.SetActive(!visible);ui.ultName.gameObject.SetActive(!visible);ui.ultAnimal.gameObject.SetActive(!visible);
            if(visible)FlowUI.Stretch(root,0);else{root.anchorMin=originalMin;root.anchorMax=originalMax;root.sizeDelta=originalSize;root.anchoredPosition=originalPosition;return;}
            float enter=Ease(elapsed/.14f),arrival=Ease((elapsed-.035f)/.18f),stamp=Ease((elapsed-.13f)/.14f),exit=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(remaining/.13f));
            group.alpha=Mathf.Clamp01(elapsed/.04f)*(1-exit);groupRoot.anchoredPosition=new Vector2(exit*180,0);
            panel.localScale=new Vector3(1,enter,1);effects.phase=elapsed;effects.SetVerticesDirty();
            goat.GetComponent<Image>().color=new Color(1,1,1,arrival);goat.anchoredPosition=new Vector2(-110*(1-arrival),12*Mathf.Sin(arrival*Mathf.PI));goat.localScale=Vector3.one*(1+.1f*(1-arrival));
            if(monkey){goat.localRotation=Quaternion.Euler(0,0,-8*(1-arrival));goat.anchoredPosition+=new Vector2(-25*(1-arrival),-18*(1-arrival));}
            if(trex){goat.localRotation=Quaternion.Euler(0,0,8*(1-arrival));goat.anchoredPosition+=new Vector2(-40*(1-arrival),0);}
            if(turtle){goat.localRotation=Quaternion.Euler(0,0,-12*(1-arrival));goat.anchoredPosition+=new Vector2(-30*(1-arrival),0);}
            if(electric){goat.anchoredPosition+=new Vector2(0,-90*(1-arrival));goat.localRotation=Quaternion.Euler(0,0,-12*(1-arrival));}
            if(earth){float thump=Mathf.Sin(Mathf.Clamp01((elapsed-.18f)/.14f)*Mathf.PI);goat.anchoredPosition+=new Vector2(0,120*(1-arrival)-12*thump);goat.localRotation=Quaternion.Euler(0,0,-10*(1-arrival));goat.localScale=new Vector3(1+.1f*(1-arrival)+.045f*thump,1+.1f*(1-arrival)-.06f*thump,1);}
            if(ink){goat.localScale=new Vector3(1+.12f*(1-arrival),1-.07f*(1-arrival),1);goat.localRotation=Quaternion.Euler(0,0,-7*(1-arrival));}
            if(wind){goat.localRotation=Quaternion.Euler(0,0,22*(1-arrival));goat.anchoredPosition+=new Vector2(0,24*Mathf.Sin(arrival*Mathf.PI));}
            title.GetComponent<Graphic>().color=new Color(1,1,1,stamp);title.anchoredPosition=new Vector2(70*(1-stamp),0);title.localScale=Vector3.one*(1+.22f*(1-stamp));
            if(icy)for(int i=0;i<2;i++){ice[i].anchoredPosition=new Vector2(45*Mathf.Sin(elapsed*4+i),0);ice[i].localRotation=Quaternion.Euler(0,0,(i==0?-12:12)+elapsed*35);ice[i].GetComponent<Image>().color=new Color(.45f,.94f,1,.7f*stamp);}
            root.GetComponent<Image>().color=new Color(.06f,.025f,.035f,.62f*enter*(1-exit));
        }
    }
}
