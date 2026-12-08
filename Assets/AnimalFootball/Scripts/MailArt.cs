using UnityEngine;
namespace AnimalFootball {
 internal static class MailArt {
  static readonly Sprite[] sprites=new Sprite[4];
  internal static Sprite Get(int i){if(sprites[i]!=null)return sprites[i];var t=Resources.Load<Texture2D>("Lobby/mail-gifts-v1");if(t==null)return ClubMerchArt.Get(8);float w=t.width/2f,h=t.height/2f;return sprites[i]=Sprite.Create(t,new Rect(i%2*w,(1-i/2)*h,w,h),new Vector2(.5f,.5f));}
 }
}
