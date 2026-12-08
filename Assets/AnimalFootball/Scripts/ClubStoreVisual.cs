using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 // Lightweight layered UI artwork shares the game's existing sprites and font.
 internal sealed class ClubStoreVisual {
  readonly ArenaController a;readonly ArenaUI ui;readonly Sprite round;
  internal static readonly Color Cream=new Color(1,.97f,.86f),Gold=new Color(1,.79f,.17f),Teal=new Color(.035f,.38f,.32f),Ink=new Color(.09f,.22f,.19f);
  internal ClubStoreVisual(ArenaController arena){a=arena;ui=a.ui;round=ui.resultHome.GetComponent<Image>().sprite;}
  internal RectTransform Box(Transform p,string name,Vector2 at,Vector2 size,Color color,bool rounded=true){var r=FlowUI.Box(p,name,at,size,color);if(rounded){r.GetComponent<Image>().sprite=round;r.GetComponent<Image>().type=Image.Type.Sliced;}return r;}
  internal Text Text(Transform p,string text,int size,Vector2 at,Vector2 bounds,Color color){var t=FlowUI.Label(p,ui,text,size,at,bounds);t.color=color;return t;}
  RectTransform Disc(Transform p,Vector2 at,Vector2 size,Color c){var r=Box(p,"Round illustration",at,size,c,false);r.GetComponent<Image>().sprite=a.circleSprite;return r;}
  internal void Backdrop(RectTransform layout){
   for(int i=0;i<16;i++){var dot=Disc(layout,new Vector2(-670+(i%8)*192,-300+(i/8)*580),new Vector2(55,55),new Color(1,1,1,.025f));dot.localRotation=Quaternion.Euler(0,0,i*17);}
   Box(layout,"Wood counter",new Vector2(0,-285),new Vector2(1400,25),new Color(.47f,.29f,.14f),false);
   Box(layout,"Counter edge",new Vector2(0,-270),new Vector2(1400,9),new Color(.77f,.54f,.29f),false);
   for(int i=0;i<20;i++){var c=i%2==0?new Color(.22f,.63f,.47f):Cream;Box(layout,"Awning stripe",new Vector2(-665+i*70,359),new Vector2(70,42),c,false);Disc(layout,new Vector2(-665+i*70,338),new Vector2(70,32),c);}
  }
  internal void Coin(Transform p,Vector2 at,float size,float tilt=0){var sprite=ClubMerchArt.Get(7);if(sprite!=null){var icon=Box(p,"Illustrated club coin",at,new Vector2(size*1.2f,size*1.2f),Color.white,false);icon.GetComponent<Image>().sprite=sprite;icon.GetComponent<Image>().preserveAspect=true;icon.localRotation=Quaternion.Euler(0,0,tilt);return;}var r=Disc(p,at,new Vector2(size,size),new Color(.73f,.40f,.06f));r.localRotation=Quaternion.Euler(0,0,tilt);Disc(r,new Vector2(0,4),new Vector2(size,size),Gold);Disc(r,new Vector2(0,5),new Vector2(size*.76f,size*.76f),new Color(1,.9f,.40f));Text(r,"C",Mathf.RoundToInt(size*.48f),new Vector2(0,5),new Vector2(size,size),new Color(.6f,.36f,.04f));var shine=Disc(r,new Vector2(-size*.22f,size*.28f),new Vector2(size*.23f,size*.09f),Cream);shine.localRotation=Quaternion.Euler(0,0,35);}
  internal void Art(Transform parent,string product,float scale=1){
   var r=Box(parent,"Illustrated product",Vector2.zero,new Vector2(230,170),Color.clear);r.localScale=Vector3.one*scale;
   int index=product=="coin_120"?0:product=="coin_300"?1:product=="coin_600"?2:product=="coin_1000"?3:product=="starter_pack"?4:product=="nickname_ticket"?5:6;
   var picture=Box(r,"Club merchandise artwork",Vector2.zero,new Vector2(220,180),Color.white,false);picture.GetComponent<Image>().sprite=ClubMerchArt.Get(index);picture.GetComponent<Image>().preserveAspect=true;
   if(product=="club_supporter"){picture.anchoredPosition=new Vector2(68,5);picture.sizeDelta=new Vector2(100,120);var animal=Box(r,"Your player",new Vector2(-35,10),new Vector2(140,140),Color.white,false);animal.GetComponent<Image>().sprite=ui.portraits[(int)a.selectedAnimal];animal.GetComponent<Image>().preserveAspect=true;var plate=Box(r,"Golden nameplate",new Vector2(0,-70),new Vector2(225,35),Gold);plate.GetComponent<Image>().sprite=ClubUISkin.Get(0);plate.GetComponent<Image>().color=Color.white;plate.GetComponent<Image>().pixelsPerUnitMultiplier=2;Text(plate,a.network.Profile?.name??"우리 구단 선수",20,Vector2.zero,new Vector2(210,33),Ink);}
  }
 }
}

