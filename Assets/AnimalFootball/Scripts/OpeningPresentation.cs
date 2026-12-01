using UnityEngine;
using UnityEngine.UI;

namespace AnimalFootball
{
    // All animation is driven by the front-end clock, including skip and title return.
    public sealed class OpeningPresentation
    {
        readonly ArenaFrontEnd front;
        readonly RectTransform scene, background, wordmark;
        readonly Image flash;
        readonly CanvasGroup caption;
        readonly RectTransform[] confetti = new RectTransform[24];
        readonly Vector2[] positions = {new Vector2(-430,100),new Vector2(430,100),new Vector2(-500,-150),new Vector2(500,-150)};
        public OpeningPresentation(ArenaFrontEnd f)
        {
            front=f;
            foreach(Transform child in f.opening.transform) child.gameObject.SetActive(false);
            scene=FlowUI.Box(f.opening.transform,"Stadium opening",Vector2.zero,Vector2.zero,Color.clear);FlowUI.Stretch(scene,0);
            background=Picture(scene,"Stadium",Resources.Load<Sprite>("Lobby/stadium"),Vector2.zero,new Vector2(1550,850));
            background.GetComponent<Image>().preserveAspect=false;FlowUI.Stretch(background,-16);
            var shade=FlowUI.Box(scene,"Warm vignette",Vector2.zero,Vector2.zero,new Color(.13f,.22f,.12f,.13f));FlowUI.Stretch(shade,0);
            for(int i=0;i<4;i++){f.openingAnimals[i].SetParent(scene,false);f.openingAnimals[i].gameObject.SetActive(true);f.openingAnimals[i].sizeDelta=Vector2.one*(i<2?340:270);}
            f.openingBall.SetParent(scene,false);f.openingBall.gameObject.SetActive(true);
            for(int i=0;i<confetti.Length;i++){
                Color color=i%3==0?new Color(1,.8f,.14f):i%3==1?new Color(.2f,.84f,.67f):new Color(1,.43f,.3f);
                confetti[i]=FlowUI.Box(scene,"Celebration ribbon",Vector2.zero,new Vector2(9+i%3*3,20),color);
            }
            wordmark=Picture(scene,"Illustrated title",Resources.Load<Sprite>("Lobby/logo"),new Vector2(0,15),new Vector2(740,310));
            f.logo=wordmark;
            var line=FlowUI.Label(scene,f.arena.ui,"작은 발로, 큰 한 방!",29,new Vector2(0,-155),new Vector2(650,54));
            line.color=new Color(.23f,.13f,.07f);line.fontStyle=FontStyle.Bold;caption=line.gameObject.AddComponent<CanvasGroup>();
            var plate=FlowUI.Box(scene,"Tap caption",new Vector2(0,-305),new Vector2(690,64),new Color(.16f,.12f,.07f,.85f));
            f.prompt.transform.SetParent(plate,false);FlowUI.Place(f.prompt.rectTransform,Vector2.zero,new Vector2(670,60));f.prompt.fontSize=27;
            flash=FlowUI.Box(scene,"Title flash",Vector2.zero,Vector2.zero,Color.clear).GetComponent<Image>();FlowUI.Stretch(flash.rectTransform,0);
            f.continueButton.transform.SetAsLastSibling();f.continueButton.gameObject.SetActive(true);
            f.skip.transform.SetAsLastSibling();f.skip.gameObject.SetActive(true);
            f.skip.GetComponentInChildren<Text>().text="건너뛰기";
            Render(0);
        }
        static RectTransform Picture(Transform parent,string name,Sprite sprite,Vector2 at,Vector2 size){var r=FlowUI.Box(parent,name,at,size,Color.white);var im=r.GetComponent<Image>();im.sprite=sprite;im.preserveAspect=true;return r;}
        public void Render(float t)
        {
            float impact=Mathf.Clamp01((t-3.05f)/.7f);
            float settle=Mathf.SmoothStep(0,1,impact);
            background.localScale=Vector3.one*Mathf.Lerp(1.08f,1,Mathf.Clamp01(t/4));
            scene.anchoredPosition=t>3.05f&&t<3.4f?new Vector2(Mathf.Sin(t*85),Mathf.Cos(t*73))*6*(1-(t-3.05f)/.35f):Vector2.zero;
            for(int i=0;i<4;i++){
                float side=i%2==0?-1:1;
                float arrive=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-i*.18f)/.65f));
                float kick=Mathf.Sin(Mathf.Clamp01((t-.8f-i*.42f)/.42f)*Mathf.PI);
                var animal=front.openingAnimals[i];
                animal.anchoredPosition=positions[i]+new Vector2(side*650*(1-arrive)-side*kick*45,Mathf.Sin(t*3+i)*6+kick*(i==2?100:18));
                animal.localRotation=Quaternion.Euler(0,0,-side*kick*13+Mathf.Sin(t*1.8f+i)*2);
                animal.localScale=new Vector3(1+kick*.07f,1-kick*.05f,1);
            }
            float u=Mathf.Clamp01((t-.8f)/1.7f);
            float x=t<.8f?Mathf.Lerp(-750,-350,t/.8f):Mathf.Sin(u*Mathf.PI*3-Mathf.PI/2)*350;
            front.openingBall.anchoredPosition=Vector2.Lerp(new Vector2(x,95+Mathf.Abs(Mathf.Sin(u*Mathf.PI*3))*120),new Vector2(0,35),Mathf.Clamp01((t-2.5f)/.5f));
            front.openingBall.localRotation=Quaternion.Euler(0,0,-t*480);
            front.openingBall.localScale=Vector3.one*(t<2.5f?1:Mathf.Lerp(1,8,Mathf.Clamp01((t-2.5f)/.55f)));
            front.openingBall.gameObject.SetActive(t<3.08f);
            wordmark.gameObject.SetActive(t>=3.05f);
            wordmark.localScale=Vector3.one*(impact<1?1+1.1f*Mathf.Pow(1-impact,3)-Mathf.Sin(impact*Mathf.PI*2)*.12f:1+Mathf.Sin(t*1.6f)*.009f);
            wordmark.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-7,0,settle));
            caption.alpha=Mathf.Clamp01((t-3.6f)/.35f);
            flash.color=new Color(1,.97f,.8f,t>=3.05f?Mathf.Clamp01(1-(t-3.05f)/.22f)*.75f:0);
            for(int i=0;i<confetti.Length;i++){
                float age=t-3.08f-i*.015f;var r=confetti[i];r.gameObject.SetActive(age>=0&&age<2.4f);
                if(age<0||age>=2.4f)continue;
                float vx=(i%2==0?-1:1)*(160+(i*83)%480);
                r.anchoredPosition=new Vector2(vx*age,100+(270+i%5*45)*age-230*age*age);
                r.localRotation=Quaternion.Euler(0,0,i*37+age*(i%2==0?230:-200));
            }
            front.prompt.transform.parent.gameObject.SetActive(t>=4.2f);
            front.prompt.gameObject.SetActive(t>=4.2f);front.prompt.color=new Color(1,1,.92f,.82f+.18f*Mathf.Sin(t*3));
            front.skip.gameObject.SetActive(t<4.2f);
        }
    }
}
