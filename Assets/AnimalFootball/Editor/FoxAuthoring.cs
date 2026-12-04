using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor {
 public static class FoxAuthoring {
  const string Sheet="Assets/AnimalFootball/Resources/Fox/poses.png";
  static readonly string[] Names={"fox-idle","fox-launch","fox-run","fox-magic"};
  public static void ImportArt(){AssetDatabase.ImportAsset(Sheet);var t=(TextureImporter)AssetImporter.GetAtPath(Sheet);t.GetSourceTextureWidthAndHeight(out int w,out int h);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.spritePixelsPerUnit=w/2f/2.8f;t.textureCompression=TextureImporterCompression.Compressed;
   var f=new SpriteMetaData[4];for(int i=0;i<4;i++)f[i]=new SpriteMetaData{name=Names[i],rect=new Rect(i%2*w/2,(1-i/2)*h/2,w/2,h/2),alignment=9,pivot=new Vector2(.55f,i<2?.13f:.22f)};t.spritesheet=f;t.SaveAndReimport();
   const string cut="Assets/AnimalFootball/Resources/Cutins/fox-character.png";AssetDatabase.ImportAsset(cut);t=(TextureImporter)AssetImporter.GetAtPath(cut);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.SaveAndReimport();
  }
  public static Sprite[] Frames(){var a=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();return Names.Select(n=>a.Single(s=>s.name==n)).ToArray();}
  public static void Build(){Rules();ArenaSceneBuilder.BuildWeb();}
  static void Check(bool v,string message){if(!v)throw new Exception("Fox: "+message);}
  public static void Rules(){var sim=new ArenaSimulation(AnimalKind.Fox,AnimalKind.Goat);var g=sim.State;g.kickoff=0;var p=g.players[0];var q=g.players[1];p.x=500;p.y=200;p.fx=1;p.fy=0;q.x=650;q.y=200;g.ball.x=850;g.ball.y=200;
   Check(sim.Action(0,"skill")&&p.stealth>0&&p.cd.skill==7,"afterimage cast");for(int i=0;i<10;i++)sim.Tick(.02f);Check(q.stun>0&&q.vx>0,"clone hits enemy");for(int i=0;i<20;i++)sim.Tick(.02f);Check(g.ball.vx>0,"clone hits ball");for(int i=0;i<40;i++)sim.Tick(.02f);Check(p.stealth==0&&g.foxClones.Count==0,"stealth and clone expiry");
   q.x=1296;q.y=79;q.vx=q.vy=q.stun=0;g.ball.x=700;g.ball.y=380;g.ball.vx=g.ball.vy=0;p.energy=100;Check(sim.Action(0,"ult"),"ultimate");for(int i=0;i<80;i++)sim.Tick(.02f);Check(g.foxTrick!=null&&g.foxTrick.fakes.Count==2&&g.foxTrick.mix==0,"two mixed fake balls");var b=g.foxTrick.fakes[0];q.x=b.x;q.y=b.y;q.knockGuard=q.ultGuard=0;sim.Tick(.02f);Check(!b.active&&q.stun>0,"fake explodes on enemy");for(int i=0;i<350;i++)sim.Tick(.02f);Check(g.foxTrick==null,"trick expires");Debug.Log("FOX_RULES_PASS");
  }
 }
}
