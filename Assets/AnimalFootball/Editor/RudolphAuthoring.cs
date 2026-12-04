using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor {
 public static class RudolphAuthoring {
  const string Sheet="Assets/AnimalFootball/Resources/Rudolph/poses.png";
  static readonly string[] Names={"rudolph-idle","rudolph-charge","rudolph-cast","rudolph-sleigh","rudolph-bank","rudolph-tree"};
  public static void ImportArt(){AssetDatabase.ImportAsset(Sheet);var t=(TextureImporter)AssetImporter.GetAtPath(Sheet);t.GetSourceTextureWidthAndHeight(out int w,out int h);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.spritePixelsPerUnit=w/3f/2.8f;t.textureCompression=TextureImporterCompression.Compressed;
   var f=new SpriteMetaData[6];for(int i=0;i<6;i++)f[i]=new SpriteMetaData{name=Names[i],rect=new Rect(i%3*w/3,(1-i/3)*h/2,w/3,h/2),alignment=9,pivot=new Vector2(.5f,.1f)};t.spritesheet=f;t.SaveAndReimport();
   void Single(string path,int size){AssetDatabase.ImportAsset(path);var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.maxTextureSize=size;imp.textureCompression=TextureImporterCompression.Compressed;imp.SaveAndReimport();}
   Single("Assets/AnimalFootball/Resources/Cutins/rudolph-character.png",1024);
  }
  public static Sprite[] Frames(){var a=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();return Names.Select(n=>a.Single(s=>s.name==n)).ToArray();}
  public static void Build(){Rules();ArenaSceneBuilder.BuildWeb();}
  public static void Rules(){var sim=new ArenaSimulation(AnimalKind.Rudolph,AnimalKind.Goat);var g=sim.State;var p=g.players[0];var q=g.players[1];p.x=400;p.y=300;p.fx=1;p.fy=0;q.x=590;q.y=300;g.ball.held="parked";if(!sim.Action(0,"skill"))throw new Exception("tree cast");for(int i=0;i<26;i++)sim.Tick(.02f);if(g.trees.Count!=1||q.stun<=0)throw new Exception("tree impact");p.mode="";p.energy=100;if(!sim.Action(0,"ult"))throw new Exception("sleigh cast");for(int i=0;i<38;i++)sim.Tick(.02f);if(p.mode!="sleigh")throw new Exception("sleigh active");Debug.Log("RUDOLPH_RULES_PASS");}
 }
}
