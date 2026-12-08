using System;
using System.IO;
using System.Reflection;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor {
 // Editor-only recording of the actual game scene; never included in player builds.
 [InitializeOnLoad] public static class LandingInkRecording {
  const string Key="LandingInkRecording.Active";
  static int phase,frame;static double next,start,last;static bool fired;static ArenaController arena;
  static LandingInkRecording(){EditorApplication.update+=Tick;}
  public static void Run(){EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}

  static float ArtTop(SpriteRenderer part,float current) => (float)typeof(ArenaController).Assembly.GetType("AnimalFootball.NameplateArtBounds").GetMethod("Top",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{part,current});
  static void CaptureStable(string stem){
   var cam=arena.gameCamera;var canvas=arena.ui.GetComponent<Canvas>();
   var rt=new RenderTexture(960,520,24);rt.Create();cam.targetTexture=rt;cam.aspect=960f/520;cam.orthographicSize=7.6f;
   canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=1;canvas.sortingOrder=5000;
   Canvas.ForceUpdateCanvases();
   // Position world labels in canvas coordinates directly. Screen pixel coordinates
   // alternate with the editor Game View size when recording to a render texture.
   var hud=(RectTransform)arena.ui.hud.transform;
   foreach(var t in hud.GetComponentsInChildren<UnityEngine.UI.Text>()){
    Vector3 world;float above=0;
    if(t.name.StartsWith("Goal owner ")){int i=int.Parse(t.name.Substring(11));if(i>1)continue;world=GameObject.Find(i==0?"Left goal":"Right goal").transform.position+Vector3.up*2.4f;}
    else if(t.name.StartsWith("Player name ")){int i=int.Parse(t.name.Substring(12));if(i>=arena.Match.players.Count)continue;var view=arena.scenePlayers[i];world=view.transform.position;foreach(var r in view.facing.GetComponentsInChildren<SpriteRenderer>(true))world.y=ArtTop(r,world.y);world.y=ArtTop(view.groundPose,world.y);world.y=ArtTop(view.transitionPose,world.y);above=t.rectTransform.sizeDelta.y*.5f+4;}
    else continue;
    var v=cam.WorldToViewportPoint(world);var h=t.rectTransform.sizeDelta*.5f;
    t.rectTransform.anchoredPosition=new Vector2(Mathf.Clamp(hud.rect.xMin+v.x*hud.rect.width,hud.rect.xMin+h.x+8,hud.rect.xMax-h.x-8),Mathf.Clamp(hud.rect.yMin+v.y*hud.rect.height+above,hud.rect.yMin+h.y+8,hud.rect.yMax-h.y-8));
   }
   Canvas.ForceUpdateCanvases();
   UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});
   var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(960,520,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,960,520),0,0);tex.Apply();File.WriteAllBytes("Validation/"+stem+".png",tex.EncodeToPNG());RenderTexture.active=old;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);
  }
  static int clipIndex=1,actions;static bool setup;static readonly AnimalKind[] animals={AnimalKind.Octopus,AnimalKind.Elephant,AnimalKind.Turtle,AnimalKind.Trex};
  static string Clip=>animals[clipIndex/2].ToString().ToLower()+ (clipIndex%2==0?"-skill":"-ultimate");
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
   try{
    if(arena==null){arena=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(arena?.Match==null)return;next=EditorApplication.timeSinceStartup+3;return;}
    double now=EditorApplication.timeSinceStartup;if(now<next)return;
    bool ult=clipIndex%2==1;var animal=animals[clipIndex/2];
    if(!setup){arena.GetComponent<ArenaFrontEnd>().OpenLobby();arena.selectedAnimal=animal;arena.opponentAnimal=AnimalKind.Goat;arena.StartMatch(ArenaMode.LocalVersus);var g=arena.Match;g.kickoff=0;
     var p=g.players[0];var q=g.players[1];p.name=animal.ToString().ToUpper();q.name="GOAT";p.x=450;p.y=380;p.fx=1;p.fy=0;p.energy=100;q.x=600;q.y=380;g.ball.x=740;g.ball.y=440;
     if(animal==AnimalKind.Octopus){p.x=ult?500:600;q.x=ult?710:840;g.ball.x=ult?750:930;}
     if(animal==AnimalKind.Elephant){q.x=ult?760:580;g.ball.x=ult?800:720;g.ball.y=ult?425:380;}
     if(animal==AnimalKind.Turtle){p.x=ult?450:500;q.x=ult?720:580;q.y=ult?450:380;g.ball.x=ult?860:560;g.ball.y=ult?495:430;}
     if(animal==AnimalKind.Trex&&ult){p.x=600;q.x=750;g.ball.x=850;}
     g.ball.vx=g.ball.vy=0;
     if(animal==AnimalKind.Octopus&&ult){typeof(ArenaController).GetProperty("LocalSide").SetValue(arena,1);typeof(ArenaController).GetProperty("Mode").SetValue(arena,ArenaMode.MotionLab);}
     frame=0;actions=0;start=last=now;setup=true;Directory.CreateDirectory("Validation/InkVideo/"+Clip);next=now+.12;return;}
    double elapsed=now-start;
    if(actions==0&&elapsed>=.65){arena.Act(ult?"ult":"skill");actions++;Debug.Log("NEXT_ACTION "+Clip);}
    if(animal==AnimalKind.Elephant&&ult&&arena.Match.players[0].mode=="eleaim"){
     arena.Match.players[0].aim=ArenaSimulation.ElephantTarget(arena.Match.players[0],720,360);
     if(elapsed>2.3&&actions==1){arena.Act("ult");actions++;}
    }
    if(now-last<1.0/24)return;last=now;
    string stem="InkVideo/"+Clip+"/frame-"+frame.ToString("D4");CaptureStable(stem);
    var a=arena.Match.players[0];var b=arena.Match.players[1];
    File.AppendAllText("Validation/InkVideo/"+Clip+"/timestamps.csv",frame+","+elapsed.ToString("F6",CultureInfo.InvariantCulture)+"\n");
    File.AppendAllText("Validation/InkVideo/"+Clip+"/states.csv",frame+","+a.mode+","+b.stun+","+b.ink+","+b.grabbedBy+","+b.pulledBy+","+arena.Match.shells.Count+"\n");frame++;
    if(elapsed>(ult?6.5:4.5)){Debug.Log("NEXT_DONE "+Clip+" frames="+frame);clipIndex++;setup=false;next=now+.2;if(clipIndex==2){SessionState.SetBool(Key,false);EditorApplication.Exit(0);}}
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
 }
}
