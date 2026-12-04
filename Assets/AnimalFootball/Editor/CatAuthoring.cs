using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace AnimalFootball.Editor {
 public static class CatAuthoring {
  const string Sheet="Assets/AnimalFootball/Resources/Cat/poses.png";
  static readonly string[] Names={"cat-idle","cat-crouch","cat-pounce","cat-punch-left","cat-punch-right","cat-finish"};
  public static void ImportArt(){AssetDatabase.ImportAsset(Sheet);var t=(TextureImporter)AssetImporter.GetAtPath(Sheet);t.GetSourceTextureWidthAndHeight(out int w,out int h);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Multiple;t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.spritePixelsPerUnit=w/3f/2.8f;t.textureCompression=TextureImporterCompression.Compressed;
   var f=new SpriteMetaData[6];for(int i=0;i<6;i++)f[i]=new SpriteMetaData{name=Names[i],rect=new Rect(i%3*w/3,(1-i/3)*h/2,w/3,h/2),alignment=9,pivot=new Vector2(.55f,i==2?.19f:.1f)};t.spritesheet=f;t.SaveAndReimport();
   void Single(string path,int size){AssetDatabase.ImportAsset(path);var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.maxTextureSize=size;imp.textureCompression=TextureImporterCompression.Compressed;imp.SaveAndReimport();}
   Single("Assets/AnimalFootball/Resources/Cutins/cat-character.png",1024);Single("Assets/AnimalFootball/Resources/Cat/paw.png",256);
  }
  public static Sprite[] Frames(){var a=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();return Names.Select(n=>a.Single(s=>s.name==n)).ToArray();}
  public static void Build(){Rules();ArenaSceneBuilder.BuildWeb();}
  static void Check(bool v,string s){if(!v)throw new Exception("Cat: "+s);}
  public static void Rules(){var sim=new ArenaSimulation(AnimalKind.Cat,AnimalKind.Goat);var g=sim.State;var p=g.players[0];var q=g.players[1];p.x=500;p.y=200;p.fx=1;p.fy=0;q.x=300;q.y=200;g.ball.held="parked";
   Check(sim.Action(0,"skill")&&p.huntTarget==q.id&&p.fx<0&&p.cd.skill==8,"nearest behind");for(int i=0;i<18;i++)sim.Tick(.02f);Check(q.stun>0&&q.vx==0&&q.vy==0,"hunt roots without knockback");for(int i=0;i<40;i++)sim.Tick(.02f);Check(q.stun==0,"hunt expires");
   p.mode="";p.x=400;p.y=200;p.fx=1;p.fy=0;q.x=620;q.y=200;q.stun=q.knockGuard=q.ultGuard=0;p.energy=100;Check(sim.Action(0,"ult"),"ultimate");for(int i=0;i<70;i++)sim.Tick(.02f);Check(q.stun>0&&Mathf.Abs(q.x-620)<1&&q.vx==0,"rapid punches hold target in place");for(int i=0;i<75;i++)sim.Tick(.02f);Check(q.x>650&&p.catFinal&&p.catShots==30,"finisher launches after thirty punches");for(int i=0;i<40;i++)sim.Tick(.02f);Check(g.catPaws.Count==0,"projectile expiry");p.energy=100;p.mode="";p.input.x=1;p.input.y=0;p.x=400;p.y=300;q.x=1200;q.y=600;Check(sim.Action(0,"ult"),"steer cast");g.freeze=.001f;sim.Tick(.02f);for(int i=0;i<10;i++)sim.Tick(.02f);Check(Mathf.Abs(p.x-408)<.1f,"crawl speed");p.input.x=0;p.input.y=1;for(int i=0;i<5;i++)sim.Tick(.02f);Check(p.fy==1&&Mathf.Abs(p.y-304)<.1f&&g.catPaws.Exists(s=>s.fy==1)&&g.catPaws.Exists(s=>s.fx==1),"new shots steer, old shots straight");Debug.Log("CAT_RULES_PASS");
  }
 }
}
