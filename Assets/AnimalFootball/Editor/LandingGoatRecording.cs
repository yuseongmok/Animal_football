using System;
using System.IO;
using System.Reflection;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor {
 // Editor-only recording of the actual game scene; never included in player builds.
 [InitializeOnLoad] public static class LandingGoatRecording {
  const string Key="LandingGoatRecording.Active";
  static int phase,frame;static double next,start,last;static bool fired;static ArenaController arena;
  static LandingGoatRecording(){EditorApplication.update+=Tick;}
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
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
   try{
    if(arena==null){arena=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(arena?.Match==null)return;next=EditorApplication.timeSinceStartup+4;return;}
    double now=EditorApplication.timeSinceStartup;if(now<next)return;
    if(phase==0||phase==2){arena.GetComponent<ArenaFrontEnd>().OpenLobby();arena.selectedAnimal=AnimalKind.Goat;arena.opponentAnimal=AnimalKind.Penguin;arena.StartMatch(ArenaMode.LocalVersus);var g=arena.Match;g.kickoff=0;g.players[0].name="GOAT";g.players[1].name="PENGUIN";g.players[0].x=phase==0?530:350;g.players[0].y=380;g.players[0].fx=1;g.players[0].fy=0;g.players[0].energy=100;g.players[1].x=phase==0?625:620;g.players[1].y=380;g.ball.x=phase==0?670:740;g.ball.y=420;g.ball.vx=g.ball.vy=0;phase++;frame=0;fired=false;start=now;last=now;Directory.CreateDirectory("Validation/GoatVideoStable/"+(phase==1?"skill":"ultimate"));next=now+.1;return;}
    double elapsed=now-start;
    if(!fired&&elapsed>=.65){arena.Act(phase==1?"skill":"ult");fired=true;Debug.Log("GOAT_VIDEO_ACTION "+(phase==1?"skill":"ult"));}
    if(now-last<1.0/24)return;last=now;
    string clip=phase==1?"skill":"ultimate";string stem="GoatVideoStable/"+clip+"/frame-"+frame.ToString("D4");
    CaptureStable(stem);
    File.AppendAllText("Validation/GoatVideoStable/"+clip+"/timestamps.csv",frame+","+elapsed.ToString("F6",CultureInfo.InvariantCulture)+"\n");frame++;
    if(elapsed>(phase==1?4.5:5.5)){Debug.Log("GOAT_VIDEO_CLIP "+clip+" frames="+frame);if(phase==1){phase=2;next=now+.2;}else{SessionState.SetBool(Key,false);Debug.Log("GOAT_VIDEO_DONE");EditorApplication.Exit(0);}}
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
 }
}

