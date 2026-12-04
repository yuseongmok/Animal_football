using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor {
 public static class UnicornAuthoring {
  const string Sheet="Assets/AnimalFootball/Resources/Unicorn/poses.png";
  static readonly string[] Names={"unicorn-idle","unicorn-charge","unicorn-cast","unicorn-rear","unicorn-stomp","unicorn-recover"};
  public static void ImportArt(){AssetDatabase.ImportAsset(Sheet);var t=(TextureImporter)AssetImporter.GetAtPath(Sheet);t.GetSourceTextureWidthAndHeight(out int w,out int h);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.spritePixelsPerUnit=w/3f/2.8f;t.textureCompression=TextureImporterCompression.Compressed;
   var f=new SpriteMetaData[6];for(int i=0;i<6;i++)f[i]=new SpriteMetaData{name=Names[i],rect=new Rect(i%3*w/3,(1-i/3)*h/2,w/3,h/2),alignment=9,pivot=new Vector2(.5f,.1f)};t.spritesheet=f;t.SaveAndReimport();
   void Single(string path,int size){AssetDatabase.ImportAsset(path);var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.maxTextureSize=size;imp.textureCompression=TextureImporterCompression.Compressed;imp.SaveAndReimport();}
   Single("Assets/AnimalFootball/Resources/Cutins/unicorn-character.png",1024);
  }
  public static Sprite[] Frames(){var a=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();return Names.Select(n=>a.Single(s=>s.name==n)).ToArray();}
  public static void Build(){Rules();ArenaSceneBuilder.BuildWeb();}
  static void Check(bool v,string s){if(!v)throw new Exception( "Unicorn: "+s);}
  public static void Rules(){var sim=new ArenaSimulation(AnimalKind.Unicorn,AnimalKind.Goat);var g=sim.State;var p=g.players[0];var q=g.players[1];p.x=400;p.y=300;p.fx=1;q.x=570;q.y=300;g.ball.held="parked";
   Check(sim.Action(0,"skill"),"star cast");for(int i=0;i<20;i++)sim.Tick(.02f);Check(q.grabbedBy!=null&&q.grabbedBy.StartsWith("vortex:") ,"capture player");for(int i=0;i<40;i++)sim.Tick(.02f);Check(q.grabbedBy==null&&q.knockGuard>0,"release");Check(g.vortices.Count==0,"vortex expires");
   p.x=400;p.y=300;p.mode="";p.energy=100;p.fx=1;p.fy=0;Check(sim.Action(0,"ult"),"rainbow cast");for(int i=0;i<70;i++)sim.Tick(.02f);Check(g.rainbows.Count==1&&ArenaSimulation.OnRainbow(g,p),"road buff");p.cd.skill=5;p.input.x=1;float before=p.x;sim.Tick(.02f);Check(p.x-before>5.5f&&Mathf.Abs(p.cd.skill-4.97f)<.001f,"speed and recovery");q.x=p.x;q.y=p.y;Check(!ArenaSimulation.OnRainbow(g,q),"enemy no buff");Check(g.rainbows[0].backLength>300,"two-sided road");p.input.x=0;p.x=400;p.y=300;q.x=700;q.y=300;q.stun=q.ultGuard=q.knockGuard=0;q.vx=q.vy=0;g.rainbows[0].meteorTimer=99;g.starMeteors.Clear();g.starMeteors.Add(new StarMeteorState{id=999,road=g.rainbows[0].id,owner=p.id,side=p.side,x=q.x,y=q.y,life=.01f});sim.Tick(.02f);Check(q.vx>650&&g.starMeteors.Count==0,"meteor impact");Debug.Log("UNICORN_RULES_PASS");
  }
 }
}
