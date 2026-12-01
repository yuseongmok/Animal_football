using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    public static class PenguinCutinValidation
    {
        public static void Build(){ApprovedCutinValidation.Preview();Preview();ArenaSceneBuilder.BuildWeb();}
        public static void Preview()
        {
            const string path="Assets/AnimalFootball/Resources/Cutins/penguin-character.png";
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.maxTextureSize=1024;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.isReadable=false;importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();a.ui.Bind(a);a.StartMatch(ArenaMode.Practice);
            var f=a.GetComponent<ArenaFrontEnd>();f.opening.SetActive(false);f.account.SetActive(false);f.home.SetActive(false);
            var ui=a.ui;var original=((RectTransform)ui.cutin.transform).sizeDelta;a.Match.freeze=.5f;a.Match.cutin=new CutinState{id=21,side=1,animal="penguin",name="Opponent",playerId="peer"};ui.UpdateHud(a.Match,a.scenePlayers);
            if(!ui.cutin.activeSelf||ui.cutinPortrait.sprite!=ui.cutinSprites[1])throw new Exception("Opponent penguin not displayed");
            var goat=new ApprovedGoatCutin(ui);var penguin=new ApprovedGoatCutin(ui,true);goat.Hide();penguin.Render(true,.3f,.4f);
            var root=ui.cutin.transform.Find("Penguin layered cutin");
            if(!root.Find("Safe composition/Penguin character").GetComponent<Image>().preserveAspect)throw new Exception("Penguin aspect");
            if(root.Find("Safe composition/Skill lettering").GetComponent<Text>().text!="황제펭귄\n슛")throw new Exception("Title text");
            if(!root.Find("Continuous ribbon").GetComponent<CutinRibbon>().icy)throw new Exception("Ice palette");
            ArenaValidation.CaptureRuntime(a,"Penguin-Cutin-Mobile",844,390);ArenaValidation.CaptureRuntime(a,"Penguin-Cutin-PC",1920,1080);
            foreach(float t in new[]{.06f,.15f,.3f,.6f,.66f}){penguin.Render(true,t,.7f-t);ArenaValidation.CaptureRuntime(a,"Penguin-Layers-"+Mathf.RoundToInt(t*100));}
            penguin.Hide();goat.Render(true,.3f,.4f);if(root.gameObject.activeSelf)throw new Exception("Penguin remains over goat");goat.Hide();penguin.Render(true,.3f,.4f);if(ui.cutin.transform.Find("Approved goat cutin").gameObject.activeSelf)throw new Exception("Goat remains over penguin");
            penguin.Hide();goat.Render(false,0,.7f);if(!ui.cutinPortrait.gameObject.activeSelf||((RectTransform)ui.cutin.transform).sizeDelta!=original)throw new Exception("Legacy restoration");
            Debug.Log("PENGUIN_CUTIN_PASS: opponent, title, aspect, ice palette, cross-animal switching, mobile/PC and five motion phases");EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
        }
    }
}
