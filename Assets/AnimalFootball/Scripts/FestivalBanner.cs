using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace AnimalFootball {
 // Separate image layers and native UI. Download once on first event visit, never at startup.
 public sealed class FestivalBanner:MonoBehaviour {
  ArenaUI ui;ArenaController arena;Sprite round;Image background,cat,unicorn,rudolph,rainbow,football,impact;Text status;
  RectTransform copy,button;CanvasGroup artwork;readonly RectTransform[] confetti=new RectTransform[18];
  readonly Image[] shadows=new Image[3];Texture2D bgTexture,atlas;readonly Sprite[] sprites=new Sprite[6];Sprite bgSprite;
  float began;bool loading,loaded,gift;Action onSelect;
  public bool Loaded=>loaded;
  static readonly Color Cream=new Color(1,.98f,.87f),Gold=new Color(1,.8f,.18f),Teal=new Color(.025f,.24f,.24f);
  public void Build(ArenaController a,Sprite rounded,Action select,bool giftBanner=false){gift=giftBanner;arena=a;ui=a.ui;round=rounded;onSelect=select;
   background=Picture(transform,"Festival stadium",Vector2.zero,new Vector2(960,480));background.color=new Color(.03f,.4f,.38f);
   var scene=FlowUI.Box(transform,"Independent artwork layers",Vector2.zero,new Vector2(960,480),Color.clear);artwork=scene.gameObject.AddComponent<CanvasGroup>();
   for(int i=0;i<3;i++){shadows[i]=Picture(scene,"Ground shadow",new Vector2(i==0?130:i==1?65:330,i==0?-210:i==1?-30:-70),new Vector2(i==0?260:150,22));shadows[i].sprite=a.circleSprite;shadows[i].color=new Color(.02f,.24f,.12f,.3f);}
   rainbow=Picture(scene,"Rainbow trail",new Vector2(15,5),new Vector2(260,270));
   unicorn=Picture(scene,"Unicorn jump",new Vector2(70,110),new Vector2(250,230));rudolph=Picture(scene,"Rudolph leap",new Vector2(330,65),new Vector2(245,210));
   cat=Picture(scene,"Cat punch",new Vector2(130,-88),new Vector2(350,290));impact=Picture(scene,"Paw impact",new Vector2(305,-100),new Vector2(145,230));football=Picture(scene,"Football",new Vector2(355,-170),new Vector2(190,190));
   for(int i=0;i<confetti.Length;i++){confetti[i]=FlowUI.Box(scene,"Floating confetti",Vector2.zero,new Vector2(5+i%3,10),i%3==0?Gold:i%3==1?new Color(1,.42f,.45f):Cream);}
   copy=FlowUI.Box(transform,"Native banner copy",Vector2.zero,new Vector2(960,480),Color.clear);
   var tag=Panel(copy,"New players badge",new Vector2(-290,160),new Vector2(290,48),Gold);Label(tag,"신규 선수 등장",27,Vector2.zero,new Vector2(280,44),Teal);
   var headline=Label(copy,"새로운 친구와\n함께 킥오프!",44,new Vector2(-290,52),new Vector2(355,150),Cream);var shade=headline.gameObject.AddComponent<Shadow>();shade.effectColor=new Color(0,.08f,.07f,.5f);shade.effectDistance=new Vector2(0,-3);
   Label(copy,"고양이 · 유니콘 · 루돌프",23,new Vector2(-290,-76),new Vector2(350,45),Cream);
   var lower=Panel(copy,"Button base",new Vector2(-290,-176),new Vector2(330,70),new Color(.85f,.46f,.035f));
   button=Panel(copy,"Meet the new players",new Vector2(-290,-168),new Vector2(330,70),Gold);button.GetComponent<Image>().raycastTarget=true;var b=button.gameObject.AddComponent<Button>();b.targetGraphic=button.GetComponent<Image>();b.onClick.AddListener(()=>onSelect?.Invoke());button.gameObject.AddComponent<UIJuice>();Label(button,"신규 선수 만나보기",27,new Vector2(-14,0),new Vector2(290,60),Teal);
   for(int i=0;i<2;i++){var line=FlowUI.Box(button,"Arrow",new Vector2(140,i==0?5:-5),new Vector2(15,4),Teal);line.localRotation=Quaternion.Euler(0,0,i==0?-45:45);}
   status=Label(copy,"배너를 불러오는 중…",23,new Vector2(200,-20),new Vector2(430,80),Cream);artwork.alpha=0;
   if(gift){
    tag.GetComponentInChildren<Text>().text="신규 · 기존 유저 모두";
    headline.text="동물 뽑기권\n1장 선물!";headline.fontSize=46;
    foreach(var t in copy.GetComponentsInChildren<Text>())if(t.text=="고양이 · 유니콘 · 루돌프"){t.text="중복 없이 새로운 동물 확정\n계정당 1회 · 우편함에서 수령";t.fontSize=21;t.rectTransform.sizeDelta=new Vector2(350,65);}
    button.GetComponentInChildren<Text>().text="우편함에서 선물 받기";button.GetComponentInChildren<Text>().fontSize=25;
    rainbow.gameObject.SetActive(false);foreach(var s in shadows)s.gameObject.SetActive(false);
    // Gift base, lid, ticket and cheering animals are independently animated sprites.
    cat.rectTransform.sizeDelta=new Vector2(250,250);unicorn.rectTransform.sizeDelta=new Vector2(250,250);
    rudolph.rectTransform.sizeDelta=new Vector2(330,235);football.rectTransform.sizeDelta=new Vector2(175,190);impact.rectTransform.sizeDelta=new Vector2(175,190);
    cat.transform.SetAsFirstSibling();unicorn.transform.SetSiblingIndex(1);rudolph.transform.SetAsLastSibling();
    var amount=Panel(copy,"Ticket quantity",new Vector2(360,125),new Vector2(94,58),Gold);Label(amount,"×1",36,Vector2.zero,new Vector2(90,55),Teal);
   }
  }
  Image Picture(Transform p,string n,Vector2 at,Vector2 size){var r=FlowUI.Box(p,n,at,size,Color.white);var im=r.GetComponent<Image>();im.preserveAspect=false;return im;}
  RectTransform Panel(Transform p,string n,Vector2 at,Vector2 size,Color c){var r=FlowUI.Box(p,n,at,size,c);r.GetComponent<Image>().sprite=round;r.GetComponent<Image>().type=Image.Type.Sliced;return r;}
  Text Label(Transform p,string s,int size,Vector2 at,Vector2 bounds,Color c){var t=FlowUI.Label(p,ui,s,size,at,bounds);t.color=c;t.fontStyle=FontStyle.Bold;return t;}
  public void Show(bool show){gameObject.SetActive(show);if(!show)return;began=Time.unscaledTime;if(!loaded&&!loading)StartCoroutine(Load());Render(0);}
  IEnumerator Load(){loading=true;status.gameObject.SetActive(true);status.text="배너를 불러오는 중…";
   foreach(string file in new[]{"festival-background-v1.png",gift?"gift-actors-v1.png":"festival-actors-v1.png"}){bool bg=file.Contains("background");if(bg?bgTexture!=null:atlas!=null)continue;string path=Application.streamingAssetsPath+"/Events/"+file;if(!path.Contains("://"))path=new Uri(path).AbsoluteUri;
    using(var request=UnityWebRequestTexture.GetTexture(path,true)){request.timeout=20;yield return request.SendWebRequest();if(request.result!=UnityWebRequest.Result.Success){status.text="배너 연결을 확인해주세요.\n이벤트를 다시 열면 재시도해요.";loading=false;yield break;}var tex=DownloadHandlerTexture.GetContent(request);tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;if(bg)bgTexture=tex;else atlas=tex;}}
   bgSprite=Sprite.Create(bgTexture,new Rect(0,0,bgTexture.width,bgTexture.height),new Vector2(.5f,.5f));background.sprite=bgSprite;background.color=Color.white;
   float w=atlas.width/3f,h=atlas.height/2f;for(int i=0;i<6;i++)sprites[i]=Sprite.Create(atlas,new Rect(i%3*w,(1-i/3)*h,w,h),new Vector2(.5f,.5f));
   cat.sprite=sprites[0];unicorn.sprite=sprites[1];rudolph.sprite=sprites[2];rainbow.sprite=sprites[3];football.sprite=sprites[4];impact.sprite=sprites[5];foreach(var image in new[]{cat,unicorn,rudolph,rainbow,football,impact})image.preserveAspect=true;
   if(gift){football.sprite=sprites[3];impact.sprite=sprites[4];rainbow.sprite=sprites[5];rainbow.gameObject.SetActive(true);rainbow.rectTransform.sizeDelta=new Vector2(120,150);rainbow.rectTransform.anchoredPosition=new Vector2(400,20);}
   loaded=true;loading=false;began=Time.unscaledTime;status.gameObject.SetActive(false);Render(0);
  }
  void OnDisable(){StopAllCoroutines();loading=false;}
  void Update(){if(loaded)Render(Time.unscaledTime-began);}
  public void Render(float t){if(!loaded)return;float enter=1-Mathf.Pow(1-Mathf.Clamp01(t/.55f),3);artwork.alpha=enter;
   float beat=Mathf.Repeat(t,4.5f),strike=Mathf.Sin(Mathf.Clamp01((beat-.5f)/.45f)*Mathf.PI),kick=Mathf.Sin(Mathf.Clamp01((beat-.7f)/.7f)*Mathf.PI);
   cat.rectTransform.anchoredPosition=new Vector2(130+strike*18+(1-enter)*65,-88+Mathf.Sin(t*2)*3);cat.rectTransform.localRotation=Quaternion.Euler(0,0,-strike*3);
   unicorn.rectTransform.anchoredPosition=new Vector2(70,110+Mathf.Sin(t*1.8f)*7+(1-enter)*35);unicorn.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*1.8f)*2);
   rudolph.rectTransform.anchoredPosition=new Vector2(330,65+Mathf.Sin(t*2+1)*6+(1-enter)*45);rudolph.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*2+1)*-2);
   football.rectTransform.anchoredPosition=new Vector2(355+kick*22,-170+kick*10);football.rectTransform.localRotation=Quaternion.Euler(0,0,-kick*24);
   impact.color=new Color(1,1,1,.25f+.75f*kick);impact.rectTransform.localScale=Vector3.one*(.85f+.15f*kick);rainbow.color=new Color(1,1,1,.9f+.1f*Mathf.Sin(t*1.8f));
   for(int i=0;i<confetti.Length;i++){var r=confetti[i];r.anchoredPosition=new Vector2(-40+i*29+Mathf.Sin(t*.7f+i)*7,220-Mathf.Repeat(i*37+t*(8+i%3*3),450));r.localRotation=Quaternion.Euler(0,0,i*23+t*18);}
   if(gift){
    float opening=Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.2f)/.65f)),bob=Mathf.Sin(t*1.7f);
    cat.rectTransform.anchoredPosition=new Vector2(190,-115);cat.rectTransform.localRotation=Quaternion.identity;
    unicorn.rectTransform.anchoredPosition=new Vector2(190, -20+opening*150+bob*4);unicorn.rectTransform.localRotation=Quaternion.Euler(0,0,-opening*10);
    rudolph.rectTransform.anchoredPosition=new Vector2(190,-35+opening*82+bob*7);rudolph.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t)*3);rudolph.color=new Color(1,1,1,opening);
    football.rectTransform.anchoredPosition=new Vector2(10,-125+Mathf.Sin(t*2)*6);football.rectTransform.localRotation=Quaternion.Euler(0,0,-5+Mathf.Sin(t*2)*3);
    impact.rectTransform.anchoredPosition=new Vector2(370,-125+Mathf.Sin(t*2+1)*6);impact.rectTransform.localRotation=Quaternion.Euler(0,0,5+Mathf.Sin(t*2+1)*3);impact.rectTransform.localScale=Vector3.one;impact.color=Color.white;
   }
  }
  void OnDestroy(){foreach(var s in sprites)if(s!=null)Destroy(s);if(bgSprite!=null)Destroy(bgSprite);if(bgTexture!=null)Destroy(bgTexture);if(atlas!=null)Destroy(atlas);}
 }
}
