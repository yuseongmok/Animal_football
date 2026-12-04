using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public static class TrexAuthoring
    {
        const string Sheet="Assets/AnimalFootball/Resources/Trex/poses.png";
        static readonly string[] Names={"trex-idle","trex-lunge","trex-full","trex-roar"};
        public static void ImportArt(){AssetDatabase.ImportAsset(Sheet);var t=(TextureImporter)AssetImporter.GetAtPath(Sheet);t.GetSourceTextureWidthAndHeight(out int w,out int h);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.spritePixelsPerUnit=w/2f/2.8f;t.textureCompression=TextureImporterCompression.Compressed;
            var f=new SpriteMetaData[4];for(int i=0;i<4;i++)f[i]=new SpriteMetaData{name=Names[i],rect=new Rect(i%2*w/2,(1-i/2)*h/2,w/2,h/2),alignment=9,pivot=new Vector2(.5f,.12f)};t.spritesheet=f;t.SaveAndReimport();
            const string cut="Assets/AnimalFootball/Resources/Cutins/trex-character.png";AssetDatabase.ImportAsset(cut);t=(TextureImporter)AssetImporter.GetAtPath(cut);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.SaveAndReimport();}
        public static Sprite[] Frames(){var a=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();return Names.Select(n=>a.Single(s=>s.name==n)).ToArray();}
        public static void Build(){Rules();ArenaSceneBuilder.BuildWeb();}
        static void Check(bool v,string message){if(!v)throw new Exception("Trex: "+message);}
        public static void Rules(){var sim=new ArenaSimulation(AnimalKind.Trex,AnimalKind.Goat);var g=sim.State;g.kickoff=0;var a=g.players[0];var b=g.players[1];a.x=500;a.y=380;a.fx=1;a.fy=0;b.x=640;b.y=380;g.ball.x=700;g.ball.y=150;
            Check(sim.Action(0,"skill"),"lunge");for(int i=0;i<10;i++)sim.Tick(.02f);Check(a.mode=="mawhold"&&b.grabbedBy==a.id,"swallow");float x=a.x;sim.Input(0,Vector2.up);sim.Tick(.02f);Check(a.x==x,"hold fixed");Check(sim.Action(0,"skill")&&b.grabbedBy==null&&Mathf.Abs(b.vy-1140)<.01f&&b.thrownTime==0,"aimed spit without chain");for(int i=0;i<60;i++)sim.Tick(.02f);sim.Input(0,Vector2.zero);a.energy=100;a.x=500;a.y=380;b.x=550;b.y=380;b.vx=b.vy=b.stun=b.knockGuard=0;Check(sim.Action(0,"ult"),"roar cast");for(int i=0;i<56;i++)sim.Tick(.02f);Check(b.stun>1.3f&&b.vx>1000,"close roar strong");Debug.Log("TREX_RULES_PASS");}
    }
}
