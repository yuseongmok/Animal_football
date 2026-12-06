using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
namespace AnimalFootball {
 public sealed class LobbyPresentation:MonoBehaviour {
  ArenaController arena;ArenaFrontEnd front;RectTransform root;Image glow;Texture2D atlas;readonly Sprite[] sprites=new Sprite[6];readonly Image[] icons=new Image[6];readonly GameObject[] fallback=new GameObject[6];bool loading,loaded;float retryAt;
  public bool IconsLoaded=>loaded;
  public void Build(ArenaController a,RectTransform r){arena=a;front=a.GetComponent<ArenaFrontEnd>();root=r;
   // Keep the stadium full-screen while all controls share one safe layout.
   var bg=root.Find("Stadium background");bg.SetParent(front.home.transform,false);FlowUI.Stretch((RectTransform)bg,0);bg.SetAsFirstSibling();
   root.anchorMin=root.anchorMax=new Vector2(.5f,.5f);root.sizeDelta=new Vector2(1400,760);
   Place("Player profile",new Vector2(-480,310),new Vector2(370,82));Place("Game wordmark",new Vector2(0,303),new Vector2(310,105));
   front.hero.rectTransform.anchoredPosition=new Vector2(-330,70);front.hero.rectTransform.sizeDelta=new Vector2(420,370);
   Place("Selected player name",new Vector2(-330,-130),new Vector2(350,56));Place("Selected player abilities",new Vector2(-330,-178),new Vector2(440,36));
   Place("<",new Vector2(-570,-130),new Vector2(74,64));Place(">",new Vector2(-90,-130),new Vector2(74,64));
   Place("Lobby football",new Vector2(-125,-70),new Vector2(95,95));
   var stage=FlowUI.Box(root,"Player spotlight",new Vector2(-330,-93),new Vector2(410,85),new Color(.03f,.3f,.25f,.65f));stage.GetComponent<Image>().sprite=a.circleSprite;stage.SetSiblingIndex(front.hero.transform.GetSiblingIndex());
   var ring=FlowUI.Box(stage,"Gold platform ring",Vector2.zero,new Vector2(410,85),new Color(1,.8f,.2f,.8f));ring.GetComponent<Image>().sprite=a.ringSprite;
   Place("Match invitation",new Vector2(365,105),new Vector2(550,235));var invite=root.Find("Match invitation");invite.localRotation=Quaternion.Euler(0,0,-1);
   foreach(var label in invite.GetComponentsInChildren<Text>()){if(label.text=="빠른 매칭"){label.rectTransform.anchoredPosition=new Vector2(-20,58);label.fontSize=44;}else if(label.text.Contains("배틀로얄"))label.rectTransform.anchoredPosition=new Vector2(-20,-3);}
   FlowUI.Place((RectTransform)invite.Find("Match emblem"),new Vector2(220,70),new Vector2(75,75));
   foreach(Transform flag in invite)if(flag.name=="Team pennant"){var f=(RectTransform)flag;f.anchoredPosition=new Vector2(f.anchoredPosition.x,-72);}
   for(int i=0;i<2;i++){var rival=FlowUI.Box(invite,"Match animal illustration",new Vector2(i==0?-180:180,-48),new Vector2(104,104),Color.white);rival.GetComponent<Image>().sprite=a.ui.portraits[i];rival.GetComponent<Image>().preserveAspect=true;}
   Place("플레이",new Vector2(365,-95),new Vector2(550,118));var play=root.Find("플레이").GetComponent<Button>();play.GetComponentInChildren<Text>().text="매칭 시작";play.GetComponentInChildren<Text>().fontSize=48;
   var shine=FlowUI.Box(root,"Match button glow",new Vector2(365,-95),new Vector2(575,138),new Color(1,.85f,.25f,.4f));glow=shine.GetComponent<Image>();glow.sprite=play.GetComponent<Image>().sprite;glow.type=Image.Type.Sliced;shine.SetSiblingIndex(play.transform.GetSiblingIndex());
   Place("친구와 1대1",new Vector2(365,-190),new Vector2(420,64));
   var hint=FlowUI.Label(root,a.ui,"2대2 · 배틀로얄 중 무작위 매칭",23,new Vector2(365,-245),new Vector2(550,40));hint.color=new Color(.025f,.28f,.24f);hint.fontStyle=FontStyle.Bold;
   Place("Event billboard",new Vector2(-330,-236),new Vector2(560,66));
   Place("캐릭터",new Vector2(-515,-325),new Vector2(260,80));Place("상점",new Vector2(-225,-325),new Vector2(260,80));Place("연습하기",new Vector2(65,-325),new Vector2(260,80));Place("더 보기",new Vector2(515,-325),new Vector2(240,60));
   Place("이벤트",new Vector2(-625,140),new Vector2(112,112));Place("우편함",new Vector2(-625,5),new Vector2(112,112));
   AddIcon(0,"상점",new Vector2(-83,3),new Vector2(88,88),"Shop icon");AddIcon(1,"이벤트",new Vector2(0,15),new Vector2(95,95),null);AddIcon(2,"우편함",new Vector2(0,15),new Vector2(95,95),"Envelope");
   AddIcon(3,"캐릭터",new Vector2(-83,3),new Vector2(88,88),"Navigation icon");AddIcon(4,"연습하기",new Vector2(-83,3),new Vector2(88,88),"Navigation icon");AddIcon(5,"설정",new Vector2(0,12),new Vector2(57,57),null);
   foreach(string name in new[]{"이벤트","우편함"}){var b=root.Find(name);var label=b.GetComponentInChildren<Text>();label.rectTransform.anchoredPosition=new Vector2(0,-36);label.rectTransform.sizeDelta=new Vector2(108,32);label.fontSize=24;}
   var settings=root.Find("설정").GetComponentInChildren<Text>();settings.rectTransform.anchoredPosition=new Vector2(0,-24);settings.fontSize=17;
   var notification=root.Find("우편함/Reward notification");notification.SetAsLastSibling();((RectTransform)notification).anchoredPosition=new Vector2(46,43);
   Canvas.willRenderCanvases+=Fit;
  }
  void Place(string name,Vector2 at,Vector2 size){FlowUI.Place((RectTransform)root.Find(name),at,size);}
  void AddIcon(int i,string name,Vector2 at,Vector2 size,string old){var parent=root.Find(name);if(old!=null)fallback[i]=parent.Find(old)?.gameObject;var r=FlowUI.Box(parent,"Dedicated menu icon",at,size,Color.clear);icons[i]=r.GetComponent<Image>();icons[i].preserveAspect=true;}
  void Fit(){if(root==null)return;var parent=(RectTransform)root.parent;root.localScale=Vector3.one*Mathf.Min(parent.rect.width/1400f,parent.rect.height/760f);}
  void Update(){if(root==null||!front.home.activeInHierarchy)return;glow.color=new Color(1,.85f,.25f,.22f+.15f*(.5f+.5f*Mathf.Sin(Time.unscaledTime*2)));if(!loaded&&!loading&&Time.unscaledTime>=retryAt)StartCoroutine(Load());}
  IEnumerator Load(){loading=true;var path=Application.streamingAssetsPath+"/Events/lobby-icons-v1.png";if(!path.Contains("://"))path=new Uri(path).AbsoluteUri;
   using(var request=UnityWebRequestTexture.GetTexture(path,true)){request.timeout=15;yield return request.SendWebRequest();if(request.result!=UnityWebRequest.Result.Success){loading=false;retryAt=Time.unscaledTime+15;yield break;}atlas=DownloadHandlerTexture.GetContent(request);atlas.filterMode=FilterMode.Bilinear;atlas.wrapMode=TextureWrapMode.Clamp;}
   for(int i=0;i<6;i++){float w=atlas.width/3f,h=atlas.height/2f;sprites[i]=Sprite.Create(atlas,new Rect(i%3*w,(1-i/3)*h,w,h),new Vector2(.5f,.5f));icons[i].sprite=sprites[i];icons[i].color=Color.white;if(fallback[i]!=null)fallback[i].SetActive(false);}
   foreach(var text in root.Find("이벤트").GetComponentsInChildren<Text>())if(text.text=="★")text.gameObject.SetActive(false);
   loaded=true;loading=false;
  }
  void OnDestroy(){Canvas.willRenderCanvases-=Fit;foreach(var s in sprites)if(s!=null)Destroy(s);if(atlas!=null)Destroy(atlas);}
 }
}
