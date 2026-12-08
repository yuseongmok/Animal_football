using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 // Authored artwork stays separate from localised text and live account data.
 public sealed class LobbyRefinement:MonoBehaviour {
  readonly Sprite[] art=new Sprite[4];RectTransform duel,modeCard;
  public void Build(ArenaController a,RectTransform root){
   var front=a.GetComponent<ArenaFrontEnd>();var wash=FlowUI.Box(front.home.transform,"Quiet stadium backdrop",Vector2.zero,Vector2.zero,new Color(1,.98f,.9f,.13f));FlowUI.Stretch(wash,0);wash.SetSiblingIndex(1);var texture=Resources.Load<Texture2D>("Lobby/club-ui-v2");
   if(texture!=null){Rect[] bounds={new Rect(15,120,740,305),new Rect(782,178,744,245),new Rect(27,625,727,301),new Rect(787,579,733,365)};
    for(int i=0;i<4;i++){var r=bounds[i];float sx=texture.width/1536f,sy=texture.height/1024f;art[i]=Sprite.Create(texture,new Rect(r.x*sx,(1024-r.y-r.height)*sy,r.width*sx,r.height*sy),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);}}
   void Place(string n,Vector2 p,Vector2 size){FlowUI.Place((RectTransform)root.Find(n),p,size);}
   void Paint(Transform target,int index){if(art[index]==null)return;var im=target.GetComponent<Image>();im.sprite=art[index];im.type=Image.Type.Simple;im.color=Color.white;var shadow=target.GetComponent<Shadow>();if(shadow)shadow.enabled=false;}
   Place("Player profile",new Vector2(-505,310),new Vector2(315,72));front.identity.rectTransform.anchoredPosition=new Vector2(27,13);front.identity.rectTransform.sizeDelta=new Vector2(220,36);front.identity.fontSize=25;
   var avatar=root.Find("Player profile/Avatar");FlowUI.Place((RectTransform)avatar,new Vector2(-115,0),new Vector2(67,67));
   var record=root.Find("Player profile").GetComponentsInChildren<Text>();foreach(var t in record)if(t!=front.identity){t.rectTransform.anchoredPosition=new Vector2(28,-17);t.fontSize=16;}
   Place("Game wordmark",new Vector2(0,307),new Vector2(245,85));
   Place("Coin balance",new Vector2(485,310),new Vector2(240,65));
   front.hero.rectTransform.anchoredPosition=new Vector2(-300,62);front.hero.rectTransform.sizeDelta=new Vector2(390,355);
   root.Find("Player spotlight").gameObject.SetActive(false);
   Place("Lobby football",new Vector2(-117,-80),new Vector2(76,76));
   var name=root.Find("Selected player name");Place("Selected player name",new Vector2(-300,-150),new Vector2(385,128));Paint(name,0);
   front.heroName.rectTransform.anchoredPosition=new Vector2(30,-20);front.heroName.rectTransform.sizeDelta=new Vector2(260,48);front.heroName.fontSize=31;
   root.Find("Selected player abilities").gameObject.SetActive(false);
   Place("<",new Vector2(-540,-165),new Vector2(50,50));Place(">",new Vector2(-60,-165),new Vector2(50,50));
   var invite=root.Find("Match invitation");Place("Match invitation",new Vector2(360,60),new Vector2(495,158));invite.localRotation=Quaternion.identity;Paint(invite,2);
   foreach(Transform child in invite)child.gameObject.SetActive(false);
   var label=FlowUI.Label(invite,a.ui,"빠른 매칭",29,new Vector2(80,24),new Vector2(310,42));label.color=new Color(1,.97f,.86f);label.fontStyle=FontStyle.Bold;
   label=FlowUI.Label(invite,a.ui,"2대2 · 배틀로얄 랜덤",20,new Vector2(80,-16),new Vector2(310,35));label.color=new Color(1,.97f,.86f);
   Place("플레이",new Vector2(360,-76),new Vector2(500,145));var play=root.Find("플레이");Paint(play,1);var title=play.GetComponentInChildren<Text>();title.rectTransform.anchoredPosition=new Vector2(65,0);title.rectTransform.sizeDelta=new Vector2(330,85);title.fontSize=42;
   root.Find("Match button glow").gameObject.SetActive(false);
   var picture=Resources.Load<Sprite>("Lobby/match-duel-v1");if(picture!=null){duel=FlowUI.Box(root,"Friendly rivals",new Vector2(360,204),new Vector2(350,190),Color.white);var im=duel.GetComponent<Image>();im.sprite=picture;im.preserveAspect=true;im.raycastTarget=false;duel.SetSiblingIndex(invite.GetSiblingIndex());}modeCard=(RectTransform)invite;

   Place("친구와 1대1",new Vector2(360,-182),new Vector2(360,58));root.Find("친구와 1대1").GetComponentInChildren<Text>().fontSize=24;
   var friends=root.Find("친구와 1대1");var emblem=Resources.Load<Sprite>("Lobby/friendly-badges-v1");if(emblem!=null){var r=FlowUI.Box(friends,"Friend club badges",new Vector2(-127,0),new Vector2(58,58),Color.white);r.GetComponent<Image>().sprite=emblem;r.GetComponent<Image>().preserveAspect=true;r.GetComponent<Image>().raycastTarget=false;var t=friends.GetComponentInChildren<Text>();t.rectTransform.anchoredPosition=new Vector2(28,0);t.rectTransform.sizeDelta=new Vector2(250,45);}
   foreach(var t in root.GetComponentsInChildren<Text>())if(t.text=="2대2 · 배틀로얄 중 무작위 매칭")t.gameObject.SetActive(false);
   Place("Event billboard",new Vector2(-300,-252),new Vector2(560,60));
   Place("이벤트",new Vector2(-625,145),new Vector2(85,92));Place("우편함",new Vector2(-625,30),new Vector2(85,92));
   foreach(string n in new[]{"이벤트","우편함"}){var b=root.Find(n);b.GetComponent<Image>().color=new Color(1,.97f,.86f);var icon=b.Find("Dedicated menu icon");FlowUI.Place((RectTransform)icon,new Vector2(0,12),new Vector2(68,68));var t=b.GetComponentInChildren<Text>();t.fontSize=19;t.rectTransform.anchoredPosition=new Vector2(0,-29);}
   Place("캐릭터",new Vector2(-515,-330),new Vector2(250,65));Place("상점",new Vector2(-225,-330),new Vector2(250,65));Place("연습하기",new Vector2(65,-330),new Vector2(250,65));Place("더 보기",new Vector2(515,-330),new Vector2(230,65));
   foreach(string n in new[]{"캐릭터","상점","연습하기"}){var b=root.Find(n);b.GetComponentInChildren<Text>().fontSize=25;FlowUI.Place((RectTransform)b.Find("Dedicated menu icon"),new Vector2(-80,0),new Vector2(70,70));}
   foreach(string n in new[]{"설정","이벤트","우편함","캐릭터","상점","연습하기","더 보기","친구와 1대1","<",">"}){var control=root.Find(n);if(control!=null)ClubUISkin.Style(control.GetComponent<Button>(),false);}
   foreach(string n in new[]{"Player profile","Coin balance"}){var panel=root.Find(n);ClubUISkin.Panel(panel.GetComponent<Image>(),false);foreach(var shadow in panel.GetComponents<Shadow>())shadow.enabled=false;}
   var coin=root.Find("Coin balance/Coin");if(coin!=null){foreach(Transform child in coin)child.gameObject.SetActive(false);var im=coin.GetComponent<Image>();im.sprite=ClubMerchArt.Get(7);im.type=Image.Type.Simple;im.preserveAspect=true;im.color=Color.white;foreach(var shadow in coin.GetComponents<Shadow>())shadow.enabled=false;}
   var picker=front.home.transform.Find("선수 선택/Panel");if(picker!=null)Paint(picker,3);
  }
  void LateUpdate(){if(duel!=null&&duel.gameObject.activeInHierarchy){float t=Time.unscaledTime;duel.localScale=new Vector3(1,1+Mathf.Sin(t*1.8f)*.012f,1);modeCard.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*.9f)*.35f);}}
  void OnDestroy(){foreach(var s in art)if(s!=null)Destroy(s);}
 }
}

