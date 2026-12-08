using UnityEngine;
namespace AnimalFootball {
 internal static class ClubMerchArt {
  static readonly Sprite[] cells=new Sprite[9];
  internal static Sprite Get(int i){if(cells[i]!=null)return cells[i];var t=Resources.Load<Texture2D>("Lobby/club-merch-v2");if(t==null)return null;float w=t.width/3f,h=t.height/3f;return cells[i]=Sprite.Create(t,new Rect(i%3*w,(2-i/3)*h,w,h),new Vector2(.5f,.5f));}
 }
}
