using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    public static class StadiumLobbyValidation
    {
        static void Call(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,null);
        public static void Preview()
        {
            foreach(string name in new[]{"stadium","logo"}){
                string path="Assets/AnimalFootball/Resources/Lobby/"+name+".png";AssetDatabase.ImportAsset(path);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.maxTextureSize=name=="stadium"?1024:512;importer.mipmapEnabled=false;importer.isReadable=false;importer.alphaIsTransparency=name=="logo";
                importer.textureCompression=TextureImporterCompression.Compressed;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
            }
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();a.ui.Bind(a);
            var p=new AccountProfile{id="lobbyqa",name="날쌘발",nicknameSet=true,coins=1250,played=12,wins=7,unlocked=new[]{"goat","penguin"}};
            typeof(ArenaNetwork).GetProperty("Profile").SetValue(a.network,p);
            Call(a.ui.GetComponent<MatchmakingUI>(),"Start");Call(a.ui.GetComponent<MobileCombatUI>(),"Start");
            var front=a.GetComponent<ArenaFrontEnd>();front.Show(FrontScreen.Lobby);
            var lobby=a.gameObject.AddComponent<StadiumLobby>();lobby.Build(a);
            if(front.hero.transform.parent.name!="Stadium lobby"||!front.hero.gameObject.activeSelf)throw new Exception("Hero not attached");
            if(front.balance.text!="1,250"||front.identity.text!="날쌘발")throw new Exception("Profile is not live UI");
            var ambience=a.GetComponent<LobbyAmbience>();ambience.Render(2);
            var root=front.home.transform.Find("Stadium lobby");var play=(RectTransform)root.Find("플레이");var at=play.anchoredPosition;
            var cloud=(RectTransform)root.Find("Living stadium/Drifting cloud 0");var initial=cloud.anchoredPosition;
            ArenaValidation.CaptureRuntime(a,"Stadium-Lobby");ArenaValidation.CaptureRuntime(a,"Living-Lobby-Mobile",844,390);ArenaValidation.CaptureRuntime(a,"Living-Lobby-PC",1920,1080);
            ambience.Render(8);if(cloud.anchoredPosition==initial||play.anchoredPosition!=at)throw new Exception("Ambient motion or stable controls failed");
            foreach(var graphic in root.Find("Living stadium").GetComponentsInChildren<Graphic>())if(graphic.raycastTarget)throw new Exception("Decoration blocks input");
            foreach(float t in new[]{.08f,.25f,.5f,.9f,6.3f}){ambience.Render(t);ArenaValidation.CaptureRuntime(a,"Living-Lobby-"+Mathf.RoundToInt(t*100));}
            ambience.Render(2);

            front.home.transform.Find("Stadium lobby/캐릭터").GetComponent<Button>().onClick.Invoke();
            if(!front.home.transform.Find("선수 선택").gameObject.activeSelf)throw new Exception("Picker inaccessible");
            ArenaValidation.CaptureRuntime(a,"Stadium-Character-Picker");
            front.home.transform.Find("선수 선택").gameObject.SetActive(false);
            front.home.transform.Find("Stadium lobby/더 보기").GetComponent<Button>().onClick.Invoke();
            ArenaValidation.CaptureRuntime(a,"Stadium-Extras");
            Debug.Log("STADIUM_LOBBY_VALIDATION_PASS: assets, live profile, hero, picker, extras");
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
        }
        public static void Build(){Preview();ArenaSceneBuilder.BuildWeb();}
    }
}
