using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace AnimalFootball
{
    // One shared, asynchronously loaded illustration for title and account screens.
    public sealed class IntroArtwork : MonoBehaviour
    {
        public bool Loaded { get; private set; }
        ArenaFrontEnd front;
        Image title, account;
        Texture2D texture;
        Sprite sprite;
        public void Build(ArenaFrontEnd f, Image target)
        {
            front=f; title=target;
            account=CoverIllustration.Create(f.account.transform,"Illustrated welcome",target.sprite);
            account.transform.SetAsFirstSibling();
            var shade=FlowUI.Box(f.account.transform,"Welcome backdrop shade",Vector2.zero,Vector2.zero,new Color(.03f,.17f,.14f,.48f));
            FlowUI.Stretch(shade,0); shade.SetSiblingIndex(1);
            StartCoroutine(Load());
        }
        IEnumerator Load()
        {
            using(var req=UnityWebRequestTexture.GetTexture(Application.streamingAssetsPath+"/Events/intro-illustration-v1.png",true))
            {
                req.timeout=20; yield return req.SendWebRequest();
                if(req.result!=UnityWebRequest.Result.Success)yield break;
                texture=DownloadHandlerTexture.GetContent(req); texture.wrapMode=TextureWrapMode.Clamp;
                sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f));
                title.sprite=account.sprite=sprite; Loaded=true;
                foreach(var animal in front.openingAnimals)animal.gameObject.SetActive(false);
            }
        }
        void OnDestroy(){if(sprite!=null)Destroy(sprite);if(texture!=null)Destroy(texture);}
    }
}
