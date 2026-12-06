using System;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball {
 public sealed class ShopPresentation:MonoBehaviour {
  public ArenaFrontEnd front;public RectTransform layout,capsule;public Button draw;
  public Text tickets,collection,drawHint;public Image[] cards,badges;public Image progress;
  int preview;float changed;int lastCoins=-1,lastTickets=-1,lastOwned=-1;
  static readonly Color Cream=new Color(1,.98f,.89f),Gold=new Color(1,.8f,.18f),Teal=new Color(.05f,.45f,.4f);
  void OnEnable(){Canvas.willRenderCanvases+=Fit;changed=Time.unscaledTime;}
  void OnDisable(){Canvas.willRenderCanvases-=Fit;}
  void Fit(){if(layout==null)return;var r=(RectTransform)transform;layout.localScale=Vector3.one*Mathf.Min(r.rect.width/1400f,r.rect.height/760f);}
  public void Refresh(int animal){if(front==null||cards==null)return;if(preview!=animal){preview=animal;changed=Time.unscaledTime;}
   var p=front.arena.network.Profile;int count=p?.unlocked?.Length??0;
   for(int i=0;i<cards.Length;i++){bool owned=p?.unlocked!=null&&Array.IndexOf(p.unlocked,AnimalInfo.Ids[i])>=0;
    cards[i].color=i==preview?Gold:owned?Cream:new Color(.82f,.89f,.86f);
    badges[i].color=owned?Teal:new Color(.33f,.42f,.42f);front.shopStates[i].color=Color.white;
   }
   tickets.text="뽑기권  "+(p?.tickets??0);collection.text=$"동물 도감   {count} / {cards.Length}";progress.fillAmount=(float)count/cards.Length;
   drawHint.text=count>=cards.Length?"모든 동물 수집 완료!":p?.tickets>0?"뽑기권 1장 사용 · 새 동물 확정":$"{(p?.drawCost>0?p.drawCost:300)} C · 중복 없이 새 동물 확정";
   draw.interactable=count<cards.Length;lastCoins=p?.coins??0;lastTickets=p?.tickets??0;lastOwned=count;
  }
  void Update(){var p=front.arena.network.Profile;if(lastCoins!=(p?.coins??0)||lastTickets!=(p?.tickets??0)||lastOwned!=(p?.unlocked?.Length??0))front.Refresh();
   float t=Time.unscaledTime;capsule.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*1.8f)*5);capsule.anchoredPosition=new Vector2(-230,Mathf.Sin(t*2)*4);
   float bounce=Mathf.Sin(Mathf.Clamp01((t-changed)/.45f)*Mathf.PI);front.shopHero.rectTransform.anchoredPosition=new Vector2(-170,35+bounce*12+Mathf.Sin(t*1.7f)*3);
  }
 }
}
