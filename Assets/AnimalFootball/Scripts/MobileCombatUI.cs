using UnityEngine;
using UnityEngine.UI;

namespace AnimalFootball
{
    public sealed class MobileCombatUI : MonoBehaviour
    {
        ArenaController arena;ArenaUI ui;GameObject menu;
        Button sizeButton,positionButton,opacityButton;
        Control[] controls;int sizeIndex,positionIndex,opacityIndex;bool applied,previousCompact;
        public bool Compact => Application.isMobilePlatform || Screen.height <= 700;
        sealed class Control
        {
            public RectTransform root;public RectTransform[] parts;public Vector2[] sizes,positions;
            public Vector2 originalPosition;public CanvasGroup group;public GameObject shadow;
        }
        public void Build(ArenaController controller)
        {
            arena=controller;ui=arena.ui;
            sizeIndex=Mathf.Clamp(PlayerPrefs.GetInt("touch.size",1),0,2);
            positionIndex=Mathf.Clamp(PlayerPrefs.GetInt("touch.position",0),0,2);
            opacityIndex=Mathf.Clamp(PlayerPrefs.GetInt("touch.opacity",1),0,2);
            controls=new Control[5];
            var roots=new Transform[]{ui.ultimate.transform,ui.skill.transform,ui.dash.transform,ui.bump.transform,ui.joystick.transform};
            for(int i=0;i<roots.Length;i++){
                var c=new Control {root=(RectTransform)roots[i]};controls[i]=c;
                c.originalPosition=c.root.anchoredPosition;c.parts=c.root.GetComponentsInChildren<RectTransform>(true);
                c.sizes=new Vector2[c.parts.Length];c.positions=new Vector2[c.parts.Length];
                for(int j=0;j<c.parts.Length;j++){c.sizes[j]=c.parts[j].sizeDelta;c.positions[j]=c.parts[j].anchoredPosition;}
                c.group=c.root.gameObject.AddComponent<CanvasGroup>();
                c.shadow=ui.hud.transform.Find(roots[i].name+" shadow")?.gameObject;
            }
            foreach(var action in new[]{ui.dash,ui.bump,ui.skill,ui.ultimate}){
                action.cooldown.sprite=action.transform.Find("Border").GetComponent<Image>().sprite;
                action.cooldown.color=new Color(1,1,1,.85f);
                foreach(var text in action.GetComponentsInChildren<Text>(true))text.verticalOverflow=VerticalWrapMode.Overflow;
            }
            var cover=FlowUI.Box(ui.transform,"Touch controls settings",Vector2.zero,Vector2.zero,new Color(.04f,.10f,.12f,.75f));
            FlowUI.Stretch(cover,0);cover.GetComponent<Image>().raycastTarget=true;menu=cover.gameObject;
            var panel=FlowUI.Box(cover,"Settings card",Vector2.zero,new Vector2(760,660),FlowUI.Cream);
            FlowUI.Label(panel,ui,"조작 설정",40,new Vector2(0,265),new Vector2(680,70));
            sizeButton=FlowUI.Button(panel,ui,"",new Vector2(0,150),new Vector2(640,80),()=>{sizeIndex=(sizeIndex+1)%3;Save();});
            positionButton=FlowUI.Button(panel,ui,"",new Vector2(0,45),new Vector2(640,80),()=>{positionIndex=(positionIndex+1)%3;Save();});
            opacityButton=FlowUI.Button(panel,ui,"",new Vector2(0,-60),new Vector2(640,80),()=>{opacityIndex=(opacityIndex+1)%3;Save();});
            FlowUI.Label(panel,ui,"휴대폰·작은 화면에 적용 · 이 기기에 저장\n온라인 경기는 설정 중에도 계속돼요",26,new Vector2(0,-172),new Vector2(680,85));
            FlowUI.Button(panel,ui,"완료",new Vector2(0,-270),new Vector2(640,70),Close);
            menu.SetActive(false);Captions();
            var hudButton=FlowUI.Button(ui.hud.transform,ui,"조작",new Vector2(-80,-45),new Vector2(115,50),Open);
            var r=(RectTransform)hudButton.transform;r.anchorMin=r.anchorMax=new Vector2(1,1);
            hudButton.GetComponentInChildren<Text>().fontSize=24;
            Apply(Compact);
        }
        void Start()
        {
            var front=arena.GetComponent<ArenaFrontEnd>();var panel=(RectTransform)front.settings.transform;
            panel.sizeDelta=new Vector2(640,520);
            FlowUI.Place((RectTransform)panel.Find("Title"),new Vector2(0,200),new Vector2(550,65));
            FlowUI.Place((RectTransform)panel.Find("Sign out"),new Vector2(0,-60),new Vector2(480,70));
            FlowUI.Place((RectTransform)panel.Find("Close settings"),new Vector2(0,-180),new Vector2(480,70));
            FlowUI.Button(panel,ui,"모바일 조작 설정",new Vector2(0,65),new Vector2(480,80),()=>{front.CloseSettings();Open();});
        }
        public void Open(){ui.joystick.ResetInput();ui.ControlsOpen=true;menu.SetActive(true);menu.transform.SetAsLastSibling();}
        public void Close(){ui.ControlsOpen=false;menu.SetActive(false);ui.joystick.ResetInput();}
        void Save(){PlayerPrefs.SetInt("touch.size",sizeIndex);PlayerPrefs.SetInt("touch.position",positionIndex);PlayerPrefs.SetInt("touch.opacity",opacityIndex);PlayerPrefs.Save();Captions();Apply(Compact);}
        void Captions(){sizeButton.GetComponentInChildren<Text>().text="버튼 크기  ·  "+new[]{"작게","기본","크게"}[sizeIndex];positionButton.GetComponentInChildren<Text>().text="버튼 위치  ·  "+new[]{"기본","조금 안쪽","더 안쪽"}[positionIndex];opacityButton.GetComponentInChildren<Text>().text="버튼 불투명도  ·  "+new[]{"55%","75%","95%"}[opacityIndex];}
        public void Apply(bool compact)
        {
            previousCompact=compact;applied=true;float scale=new[]{.9f,1f,1.15f}[sizeIndex],inset=positionIndex*35;
            Vector2[] locations={new Vector2(-225,225),new Vector2(-85,225),new Vector2(-225,85),new Vector2(-85,85),new Vector2(145,135)};
            float[] diameters={118,118,118,140,190};
            for(int i=0;i<controls.Length;i++){
                var c=controls[i];float ratio=compact?diameters[i]*scale/c.sizes[0].x:1;
                for(int j=0;j<c.parts.Length;j++){c.parts[j].sizeDelta=c.sizes[j]*ratio;if(j>0)c.parts[j].anchoredPosition=c.positions[j]*ratio;}
                c.root.anchoredPosition=compact?locations[i]*scale+new Vector2(i==4?inset:-inset,inset*.5f):c.originalPosition;
                c.group.alpha=compact?new[]{.55f,.75f,.95f}[opacityIndex]:1;
                if(c.shadow!=null)c.shadow.SetActive(!compact);
            }
            ui.joystick.ResetInput();
        }
        void LateUpdate(){if(!applied||previousCompact!=Compact)Apply(Compact);if(ui.resultPanel.activeSelf&&menu.activeSelf)Close();}
    }
    internal static class FlowUI
    {
        internal static readonly Color Cream=new Color(1,.98f,.90f),Ink=new Color(.10f,.18f,.20f);
        internal static RectTransform Box(Transform parent,string name,Vector2 at,Vector2 size,Color color)
        {var go=new GameObject(name,typeof(RectTransform),typeof(Image));var r=(RectTransform)go.transform;r.SetParent(parent,false);Place(r,at,size);go.GetComponent<Image>().color=color;go.GetComponent<Image>().raycastTarget=false;return r;}
        internal static Text Label(Transform parent,ArenaUI ui,string value,int font,Vector2 at,Vector2 size)
        {var go=new GameObject("Label",typeof(RectTransform),typeof(Text));var r=(RectTransform)go.transform;r.SetParent(parent,false);Place(r,at,size);var t=go.GetComponent<Text>();t.font=ui.onlineStatus.font;t.text=value;t.fontSize=font;t.color=Ink;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.supportRichText=false;t.verticalOverflow=VerticalWrapMode.Overflow;return t;}
        internal static Button Button(Transform parent,ArenaUI ui,string value,Vector2 at,Vector2 size,UnityEngine.Events.UnityAction click)
        {var b=Object.Instantiate(ui.resultHome,parent);b.name=value;b.onClick=new Button.ButtonClickedEvent();b.onClick.AddListener(click);b.gameObject.SetActive(true);b.interactable=true;b.GetComponent<Image>().color=new Color(1,.82f,.24f);Place((RectTransform)b.transform,at,size);var t=b.GetComponentInChildren<Text>();t.text=value;t.fontSize=28;t.verticalOverflow=VerticalWrapMode.Overflow;Stretch(t.rectTransform,8);return b;}
        internal static void Place(RectTransform r,Vector2 at,Vector2 size){r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.anchoredPosition=at;r.sizeDelta=size;}
        internal static void Stretch(RectTransform r,float pad){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=Vector2.one*pad;r.offsetMax=Vector2.one*-pad;}
    }
}
