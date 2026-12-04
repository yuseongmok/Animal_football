using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public static class MonkeyAuthoring
    {
        const string Sheet="Assets/AnimalFootball/Resources/Monkey/poses.png";
        static readonly string[] Names={"monkey-idle","monkey-windup","monkey-throw","monkey-storm","monkey-run-down","monkey-run-up"};
        public static void ImportArt(){AssetDatabase.ImportAsset(Sheet);var t=(TextureImporter)AssetImporter.GetAtPath(Sheet);t.GetSourceTextureWidthAndHeight(out int w,out int h);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.spritePixelsPerUnit=w/3f/2.8f;t.textureCompression=TextureImporterCompression.Compressed;
            // Register each drawing at its feet so switching poses does not move the ground contact.
            var pivots=new[]{new Vector2(.52f,.11f),new Vector2(.49f,.11f),new Vector2(.48f,.11f),new Vector2(.55f,.168f),new Vector2(.54f,.168f),new Vector2(.51f,.17f)};
            var f=new SpriteMetaData[6];for(int i=0;i<6;i++)f[i]=new SpriteMetaData{name=Names[i],rect=new Rect(i%3*w/3,(1-i/3)*h/2,w/3,h/2),alignment=9,pivot=pivots[i]};t.spritesheet=f;t.SaveAndReimport();
            const string cut="Assets/AnimalFootball/Resources/Cutins/monkey-character.png";AssetDatabase.ImportAsset(cut);t=(TextureImporter)AssetImporter.GetAtPath(cut);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.SaveAndReimport();
            const string peel="Assets/AnimalFootball/Resources/Monkey/peel.png";AssetDatabase.ImportAsset(peel);t=(TextureImporter)AssetImporter.GetAtPath(peel);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=256;t.SaveAndReimport();}
        public static Sprite[] Frames(){var a=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();return Names.Select(n=>a.Single(s=>s.name==n)).ToArray();}
        public static void Build(){Rules();ArenaSceneBuilder.BuildWeb();}
        static void Check(bool v,string message){if(!v)throw new Exception("Trex: "+message);}
        public static void Rules(){var sim=new ArenaSimulation(AnimalKind.Monkey,AnimalKind.Goat);var g=sim.State;g.kickoff=0;var a=g.players[0];var q=g.players[1];a.x=500;a.y=380;a.fx=1;a.fy=0;q.x=650;q.y=380;g.ball.x=1000;g.ball.y=650;
            Check(sim.Action(0,"skill")&&a.cd.skill==5,"throw cooldown");for(int i=0;i<20;i++)sim.Tick(.02f);Check(g.bananas.Count==1&&g.bananas[0].phase=="trap"&&g.bananas[0].arm>0&&q.vx>0,"direct hit plants peel");var b=g.bananas[0];q.x=b.x;q.y=b.y;q.vx=q.vy=q.knockGuard=q.stun=0;for(int i=0;i<20;i++)sim.Tick(.02f);Check(g.bananas.Count==0&&q.stun>0,"trap consumes on hit");q.x=1296;q.y=79;q.vx=q.vy=q.stun=q.knockGuard=0;g.ball.held="parked";a.energy=100;Check(sim.Action(0,"ult"),"ultimate cast");for(int i=0;i<120;i++)sim.Tick(.02f);Check(g.bananas.Count==12&&g.bananas.TrueForAll(v=>v.phase=="trap"),"twelve scattered traps");for(int i=0;i<400;i++)sim.Tick(.02f);Check(g.bananas.Count==0,"traps expire");Debug.Log("MONKEY_RULES_PASS");}
    }
}
