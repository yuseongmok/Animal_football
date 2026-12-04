using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public static class ElephantAuthoring
    {
        const string Sheet="Assets/AnimalFootball/Resources/Elephant/poses.png";
        static readonly string[] Names={"elephant-idle","elephant-grab","elephant-air","elephant-land"};
        public static void ImportArt()
        {
            AssetDatabase.ImportAsset(Sheet);var t=(TextureImporter)AssetImporter.GetAtPath(Sheet);t.GetSourceTextureWidthAndHeight(out int w,out int h);
            t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.spritePixelsPerUnit=w/2f/2.8f;t.textureCompression=TextureImporterCompression.Compressed;
            var frames=new SpriteMetaData[4];for(int i=0;i<4;i++)frames[i]=new SpriteMetaData{name=Names[i],rect=new Rect(i%2*w/2,(1-i/2)*h/2,w/2,h/2),alignment=9,pivot=new Vector2(.5f,.15f)};
            t.spritesheet=frames;var settings=new TextureImporterSettings();t.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;t.SetTextureSettings(settings);t.SaveAndReimport();
            const string path="Assets/AnimalFootball/Resources/Cutins/elephant-character.png";AssetDatabase.ImportAsset(path);t=(TextureImporter)AssetImporter.GetAtPath(path);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.textureCompression=TextureImporterCompression.Compressed;t.SaveAndReimport();
        }
        public static Sprite[] Frames(){var sprites=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();return Names.Select(n=>sprites.Single(s=>s.name==n)).ToArray();}
        [MenuItem("Animal Football/Build Elephant Update")]
        public static void BuildRework(){Rules();ArenaSceneBuilder.BuildWeb();}
        public static void Build(){ArenaSceneBuilder.BuildAll();Rules();ArenaSceneBuilder.BuildWeb();}
        static void Check(bool value,string message){if(!value)throw new Exception("Elephant: "+message);}
        public static void Rules()
        {
            var s=new ArenaSimulation(AnimalKind.Elephant,AnimalKind.Goat);var g=s.State;g.kickoff=0;var a=g.players[0];var b=g.players[1];a.x=500;a.y=380;a.fx=1;a.fy=0;b.x=610;b.y=380;g.ball.y=100;
            Check(s.Action(0,"skill"),"grab accepted");for(int i=0;i<20;i++)s.Tick(.02f);
            Check(b.grabbedBy==a.id&&b.lift>0,"lifted opponent");Check(!s.Action(1,"dash"),"held target cannot act");
            for(int i=0;i<42;i++)s.Tick(.02f);Check(string.IsNullOrEmpty(b.grabbedBy)&&b.vx>0&&b.stun>0,"throw releases and stuns");
            for(int i=0;i<15;i++)s.Tick(.02f);a.energy=100;b.thrownTime=b.lift=0;b.stun=b.knockGuard=b.tumble=0;b.vx=b.vy=0;b.x=740;b.y=380;
            Check(s.Action(0,"ult"),"ultimate accepted");for(int i=0;i<55;i++)s.Tick(.02f);Check(a.mode=="eleaim"&&a.lift>90,"airborne aim");
            s.Input(0,Vector2.right);for(int i=0;i<17;i++)s.Tick(.02f);s.Input(0,Vector2.zero);Check(s.Action(0,"ult"),"landing confirmed");
            for(int i=0;i<23;i++)s.Tick(.02f);Check(a.mode=="elerecover"&&a.lift==0&&b.stun>0&&b.vx>0,"slam launches opponent");Check(g.effects.Exists(e=>e.type=="elephant_slam"),"slam effect");
            var collisionSim=new ArenaSimulation(AnimalKind.Elephant,AnimalKind.Goat);var cg=collisionSim.State;cg.kickoff=0;var owner=cg.players[0];var body=cg.players[1];owner.x=500;owner.y=380;owner.fx=1;body.x=610;body.y=380;cg.ball.x=700;cg.ball.y=380;
            var victim=new PlayerState{id="third",animal="goat",side=2,x=780,y=380};cg.players.Add(victim);collisionSim.Action(0,"skill");for(int i=0;i<85;i++)collisionSim.Tick(.02f);
            Check(body.x>790&&body.x<900&&victim.stun>0&&body.throwHits.Contains("ball")&&body.throwHits.Contains("third")&&cg.ball.lastTouch==0,"swept throw hits ball and another player");
            var farSim=new ArenaSimulation(AnimalKind.Elephant,AnimalKind.Goat);var fp=farSim.State.players[0];farSim.State.kickoff=0;fp.energy=100;farSim.Action(0,"ult");for(int i=0;i<51;i++)farSim.Tick(.02f);farSim.Input(0,Vector2.right,new V2(104,681));for(int i=0;i<65;i++)farSim.Tick(.02f);Check(fp.aim.x==1296&&fp.x==530,"keyboard full-map aim ignores mouse");
            Debug.Log("ELEPHANT_RULES_PASS: grab, lift, throw, action lock, airborne aim, slam and stun");
        }
    }
}
