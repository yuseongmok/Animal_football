using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 // Illustrated corners stay fixed while the quiet central surface stretches.
 public static class ClubUISkin {
  static readonly Sprite[] sprites=new Sprite[4];
  internal static Sprite Get(int index){
   if(sprites[index]!=null)return sprites[index];
   var t=Resources.Load<Texture2D>("Lobby/club-controls-v3");if(t==null)return null;
   Rect[] bounds={new Rect(38,660,692,187),new Rect(806,660,692,187),new Rect(44,92,682,335),new Rect(810,92,682,335)};
   var r=bounds[index];float sx=t.width/1536f,sy=t.height/1024f;
   r=new Rect(r.x*sx,r.y*sy,r.width*sx,r.height*sy);
   sprites[index]=Sprite.Create(t,r,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(70*sx,60*sy,70*sx,60*sy));return sprites[index];
  }
  public static void Panel(Image image,bool dialog){if(image==null)return;image.sprite=Get(dialog?3:2);image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=2;image.color=Color.white;}
  public static void Style(Button button,bool primary){
   var im=button.GetComponent<Image>();if(im!=null){im.sprite=Get(primary?0:1);im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=2;im.color=Color.white;button.targetGraphic=im;}
   foreach(var effect in button.GetComponents<Shadow>())effect.enabled=false;
   var c=button.colors;c.normalColor=Color.white;c.highlightedColor=new Color(1,.98f,.88f);c.pressedColor=new Color(.86f,.8f,.68f);c.selectedColor=Color.white;c.disabledColor=new Color(.7f,.7f,.65f,.65f);c.fadeDuration=.08f;button.colors=c;button.transition=Selectable.Transition.ColorTint;
   var text=button.GetComponentInChildren<Text>();if(text!=null){text.color=new Color(.22f,.13f,.07f);text.fontStyle=FontStyle.Bold;}
  }
 }
}

