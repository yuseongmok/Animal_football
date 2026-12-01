using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public static class ApprovedCutinValidation
    {
        public static void Build(){Preview();ArenaSceneBuilder.BuildWeb();}
        public static void Preview()
        {
            foreach(var name in new[]{"goat-character","goat-title"}){
            string path="Assets/AnimalFootball/Resources/Cutins/"+name+".png";
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.maxTextureSize=1024;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.isReadable=false;importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();}
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
            var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();a.ui.Bind(a);a.StartMatch(ArenaMode.Practice);
            var f=a.GetComponent<ArenaFrontEnd>();f.opening.SetActive(false);f.account.SetActive(false);f.home.SetActive(false);
            var ui=a.ui;ui.cutin.SetActive(true);var original=((RectTransform)ui.cutin.transform).sizeDelta;
            a.Match.freeze=.5f;a.Match.cutin=new CutinState{id=17,side=1,animal="goat",name="Opponent",playerId="opponent"};
            ui.UpdateHud(a.Match,a.scenePlayers);if(!ui.cutin.activeSelf||ui.ultName.text!="사탄화")throw new Exception("Opponent cutin not shown");
            var view=new ApprovedGoatCutin(ui);view.Render(true,.25f,.45f);
            if(ui.cutinPortrait.gameObject.activeSelf||ui.ultName.gameObject.activeSelf)throw new Exception("Duplicate old goat art");
            var image=ui.cutin.transform.Find("Approved goat cutin/Safe composition/Goat character").GetComponent<UnityEngine.UI.Image>();if(!image.preserveAspect)throw new Exception("Aspect ratio not preserved");
            if(ui.cutin.GetComponent<UnityEngine.UI.Image>().color.a<.6f)throw new Exception("Background dim missing");
            ArenaValidation.CaptureRuntime(a,"Goat-Transparent-Cutin");
            ArenaValidation.CaptureRuntime(a,"Goat-Cutin-Mobile",844,390);ArenaValidation.CaptureRuntime(a,"Goat-Cutin-PC",1920,1080);
            foreach(float t in new[]{.06f,.15f,.3f,.6f,.66f}){view.Render(true,t,.7f-t);ArenaValidation.CaptureRuntime(a,"Goat-Layers-"+Mathf.RoundToInt(t*100));}
            view.Render(false,0,.7f);if(!ui.cutinPortrait.gameObject.activeSelf||!ui.ultName.gameObject.activeSelf||((RectTransform)ui.cutin.transform).sizeDelta!=original)throw new Exception("Other animal cutin not restored");
            view.Render(true,.65f,.05f);var group=ui.cutin.transform.Find("Approved goat cutin").GetComponent<CanvasGroup>();if(group.alpha<=0||group.alpha>=1)throw new Exception("Exit fade missing");
            Debug.Log("APPROVED_CUTIN_PASS: approved art, no duplicate labels, other animal restore, exit fade");
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
        }
    }
}
