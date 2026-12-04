using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public static class TurtleAuthoring
    {
        const string Sheet="Assets/AnimalFootball/Resources/Turtle/poses.png";
        static readonly string[] Names={"turtle-idle","turtle-shell","turtle-throw","turtle-bare"};
        public static void ImportArt(){AssetDatabase.ImportAsset(Sheet);var t=(TextureImporter)AssetImporter.GetAtPath(Sheet);t.GetSourceTextureWidthAndHeight(out int w,out int h);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.spritePixelsPerUnit=w/2f/2.8f;t.textureCompression=TextureImporterCompression.Compressed;
            var f=new SpriteMetaData[4];for(int i=0;i<4;i++)f[i]=new SpriteMetaData{name=Names[i],rect=new Rect(i%2*w/2,(1-i/2)*h/2,w/2,h/2),alignment=9,pivot=new Vector2(.5f,i==1?.5f:.15f)};t.spritesheet=f;t.SaveAndReimport();
            const string cut="Assets/AnimalFootball/Resources/Cutins/turtle-character.png";AssetDatabase.ImportAsset(cut);t=(TextureImporter)AssetImporter.GetAtPath(cut);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.SaveAndReimport();}
        public static Sprite[] Frames(){var a=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();return Names.Select(n=>a.Single(s=>s.name==n)).ToArray();}
        public static void Build(){Rules();ArenaSceneBuilder.BuildWeb();}
        static void Check(bool v,string message){if(!v)throw new Exception("Turtle: "+message);}
        public static void Rules(){var sim=new ArenaSimulation(AnimalKind.Turtle,AnimalKind.Goat);var g=sim.State;var a=g.players[0];var b=g.players[1];a.x=500;a.y=380;b.x=570;b.y=380;g.ball.x=500;g.ball.y=450;
            Check(sim.Action(0,"skill"),"hide accepted");sim.Input(0,Vector2.right);for(int i=0;i<10;i++)sim.Tick(.02f);Check(a.x==500&&b.vx>0&&g.ball.vy>0,"stationary hide repels");for(int i=0;i<100;i++)sim.Tick(.02f);sim.Input(0,Vector2.zero);a.energy=100;Check(sim.Action(0,"ult"),"ultimate accepted");for(int i=0;i<55;i++)sim.Tick(.02f);Check(g.shells.Count==1&&a.shellAway>0,"shell launched");Check(!sim.Action(0,"skill"),"hide unavailable without shell");var sh=g.shells[0];sh.x=1244;sh.y=629;sh.vx=600;sh.vy=400;sim.Tick(.05f);Check(sh.vx<0&&sh.vy<0,"corner reflection");for(int i=0;i<230;i++)sim.Tick(.02f);Check(g.shells.Count==0&&a.shellAway==0,"shell returns");sim.Input(0,Vector2.right);float start=a.x;a.cd.skill=0;Check(sim.Action(0,"skill")&&a.cd.skill==4,"short cooldown");sim.Input(0,Vector2.left);for(int i=0;i<20;i++)sim.Tick(.02f);Check(a.x>start&&a.x<start+100,"short momentum slide");float cd=a.cd.skill;Check(sim.Action(0,"skill")&&a.mode==""&&a.ultGuard==0&&a.cd.skill==cd,"cancel hide retains cooldown");Check(!sim.Action(0,"skill"),"cancel cannot reset cooldown");Debug.Log("TURTLE_RULES_PASS");}
    }
}
