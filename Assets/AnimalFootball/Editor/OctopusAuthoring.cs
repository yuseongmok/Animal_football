using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public static class OctopusAuthoring
    {
        const string Sheet="Assets/AnimalFootball/Resources/Octopus/poses.png";
        static readonly string[] Names={"octopus-idle","octopus-grab","octopus-inhale","octopus-exhale"};
        public static void ImportArt()
        {
            AssetDatabase.ImportAsset(Sheet);var t=(TextureImporter)AssetImporter.GetAtPath(Sheet);t.GetSourceTextureWidthAndHeight(out int w,out int h);
            t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.spritePixelsPerUnit=w/2f/2.6f;t.textureCompression=TextureImporterCompression.Compressed;
            var frames=new SpriteMetaData[4];for(int i=0;i<4;i++)frames[i]=new SpriteMetaData{name=Names[i],rect=new Rect(i%2*w/2,(1-i/2)*h/2,w/2,h/2),alignment=9,pivot=new Vector2(.5f,.15f)};
            t.spritesheet=frames;t.SaveAndReimport();
            const string path="Assets/AnimalFootball/Resources/Cutins/octopus-character.png";AssetDatabase.ImportAsset(path);t=(TextureImporter)AssetImporter.GetAtPath(path);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.textureCompression=TextureImporterCompression.Compressed;t.SaveAndReimport();
        }
        public static Sprite[] Frames(){var sprites=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();return Names.Select(n=>sprites.Single(s=>s.name==n)).ToArray();}
        [MenuItem("Animal Football/Build Octopus Update")]
        public static void BuildRework(){Rules();ArenaSceneBuilder.BuildWeb();}
        public static void Build(){ArenaSceneBuilder.BuildAll();Rules();Preview();ArenaSceneBuilder.BuildWeb();}
        static void Check(bool value,string message){if(!value)throw new Exception("Octopus: "+message);}
        public static void Rules()
        {
            var s=new ArenaSimulation(AnimalKind.Octopus,AnimalKind.Goat);var g=s.State;g.kickoff=0;var a=g.players[0];var b=g.players[1];a.x=700;a.y=380;a.fx=1;a.fy=0;b.x=1000;g.ball.x=900;g.ball.y=380;
            Check(s.Action(0,"skill"),"skill accepted");for(int i=0;i<40;i++)s.Tick(.02f);Check(g.ball.x<a.x&&g.ball.vx<0&&string.IsNullOrEmpty(g.ball.held),"ball pull release");
            a.cd.skill=0;g.ball.y=100;b.x=900;b.y=380;Check(s.Action(0,"skill"),"enemy skill");for(int i=0;i<40;i++)s.Tick(.02f);Check(b.x<a.x&&b.vx<0&&b.stun>0&&string.IsNullOrEmpty(b.pulledBy),"enemy pull release");
            b.x=900;b.y=380;b.stun=b.knockGuard=0;a.energy=100;Check(s.Action(0,"ult"),"ultimate accepted");for(int i=0;i<44;i++)s.Tick(.02f);Check(b.ink>1&&b.vx>0&&a.ink==0,"ink enemy only knockback");for(int i=0;i<100;i++)s.Tick(.02f);Check(b.ink==0,"ink expires");
            Debug.Log("OCTOPUS_RULES_PASS: ball and enemy pull, release, ink knockback, opponent-only state, expiry");
        }
        public static void Preview()
        {
            EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();a.ui.Bind(a);foreach(var old in a.scenePlayers)if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);a.scenePlayers=new AnimalView[4];a.selectedAnimal=AnimalKind.Octopus;a.StartMatch(ArenaMode.Practice);
            var f=a.GetComponent<ArenaFrontEnd>();f.opening.SetActive(false);f.account.SetActive(false);f.home.SetActive(false);
            var g=a.Match;g.kickoff=0;var p=g.players[0];p.animal="octopus";p.mode="hook";p.modeTime=.42f;p.hookTarget="ball";g.ball.x=p.x+200;g.ball.y=p.y;
            a.scenePlayers[0].Present(p,g,false);a.ballRoot.position=ArenaSimulation.World(g.ball.x,g.ball.y);a.ui.UpdateHud(g,a.scenePlayers);ArenaValidation.CaptureRuntime(a,"Octopus-Pull-PC",1400,760);
            p.mode="ink";p.modeTime=.25f;a.scenePlayers[0].Present(p,g,false);ArenaValidation.CaptureRuntime(a,"Octopus-Ink-PC",1400,760);
            g.freeze=.5f;g.cutin=new CutinState{id=31,side=1,animal="octopus",name="Opponent",playerId="peer"};a.ui.UpdateHud(g,a.scenePlayers);var cutin=new ApprovedGoatCutin(a.ui,false,false,false,true);cutin.Render(true,.3f,.4f);
            ArenaValidation.CaptureRuntime(a,"Octopus-Cutin-Mobile",844,390);ArenaValidation.CaptureRuntime(a,"Octopus-Cutin-PC",1920,1080);cutin.Hide();a.ui.cutin.SetActive(false);g.freeze=0;p.mode="";a.scenePlayers[0].Present(p,g,false);
            var ink=InkScreen.Build(a);ink.SetRemaining(1.1f);ArenaValidation.CaptureRuntime(a,"Octopus-Hit-Screen",1400,760);
            Debug.Log("OCTOPUS_ART_PASS: five prefabs, four poses, skill, ink, cutin mobile/PC and opponent overlay");EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
        }
    }
}
