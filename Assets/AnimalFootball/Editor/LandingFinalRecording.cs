using System;
using System.IO;
using System.Reflection;
using System.Globalization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor {
 // Editor-only recording of the actual game scene; never included in player builds.
 [InitializeOnLoad] public static class LandingFinalRecording {
  const string Key="LandingFinalRecording.Active";
  static int phase,frame;static double next,start,last;static bool fired;static ArenaController arena;
  static LandingFinalRecording(){EditorApplication.update+=Tick;}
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
  static int clipIndex,actions;static bool setup;static readonly AnimalKind[] animals={AnimalKind.Monkey,AnimalKind.Fox,AnimalKind.Cat,AnimalKind.Unicorn,AnimalKind.Rudolph};
  static string Clip=>animals[clipIndex/2].ToString().ToLower()+ (clipIndex%2==0?"-skill":"-ultimate");
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
   try{
    if(arena==null){arena=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(arena?.Match==null)return;next=EditorApplication.timeSinceStartup+3;return;}
    double now=EditorApplication.timeSinceStartup;if(now<next)return;
    bool ult=clipIndex%2==1;var animal=animals[clipIndex/2];
    if(!setup){arena.GetComponent<ArenaFrontEnd>().OpenLobby();arena.selectedAnimal=animal;arena.opponentAnimal=AnimalKind.Goat;arena.StartMatch(ArenaMode.LocalVersus);var g=arena.Match;g.kickoff=0;UnityEngine.Random.InitState(31+clipIndex);
     var p=g.players[0];var q=g.players[1];p.name=animal.ToString().ToUpper();q.name="GOAT";p.x=450;p.y=380;p.fx=1;p.fy=0;p.energy=100;q.x=660;q.y=380;g.ball.x=740;g.ball.y=425;
     if(animal==AnimalKind.Monkey){q.x=700;g.ball.x=850;g.ball.y=450;}
     if(animal==AnimalKind.Fox){q.x=ult?850:680;g.ball.x=ult?700:790;g.ball.y=ult?380:405;}
     if(animal==AnimalKind.Cat){q.x=ult?720:650;g.ball.x=770;g.ball.y=420;}
     if(animal==AnimalKind.Unicorn){q.x=680;g.ball.x=690;g.ball.y=435;}
     if(animal==AnimalKind.Rudolph){q.x=ult?740:640;g.ball.x=ult?920:680;g.ball.y=ult?380:440;
      if(ult){g.mode="teams";g.players.Add(new PlayerState{id="ally",animal="penguin",name="ALLY",side=2,x=350,y=500});g.players.Add(new PlayerState{id="rival",animal="rabbit",name="RIVAL",side=3,x=1050,y=380});typeof(ArenaController).GetMethod("SpawnPlayers",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(arena,null);}}
     g.ball.vx=g.ball.vy=0;frame=0;actions=0;start=last=now;setup=true;Directory.CreateDirectory("Validation/FinalVideo/"+Clip);next=now+.12;return;}
    double elapsed=now-start;
    if(actions==0&&elapsed>=.65){arena.Act(ult?"ult":"skill");actions++;Debug.Log("FINAL_ACTION "+Clip);}
    if(now-last<1.0/24)return;last=now;
    string stem="FinalVideo/"+Clip+"/frame-"+frame.ToString("D4");CaptureStable(stem);
    var a=arena.Match.players[0];var b=arena.Match.players[1];
    File.AppendAllText("Validation/FinalVideo/"+Clip+"/timestamps.csv",frame+","+elapsed.ToString("F6",CultureInfo.InvariantCulture)+"\n");
    File.AppendAllText("Validation/FinalVideo/"+Clip+"/states.csv",frame+","+a.mode+","+b.stun+","+a.stealth+","+b.grabbedBy+","+arena.Match.bananas.Count+","+arena.Match.rainbows.Count+","+arena.Match.trees.Count+","+(arena.Match.players.Count>2?arena.Match.players[2].rideBy:"")+"\n");frame++;
    if(elapsed>(ult?(animal==AnimalKind.Unicorn?8:6.5):4.5)){Debug.Log("FINAL_DONE "+Clip+" frames="+frame);clipIndex++;setup=false;next=now+.2;if(clipIndex==10){SessionState.SetBool(Key,false);EditorApplication.Exit(0);}}
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
 }
}
