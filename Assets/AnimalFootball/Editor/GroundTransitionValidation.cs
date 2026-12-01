using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace AnimalFootball.Editor
{
 public static class GroundTransitionValidation
 {
  static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
  public static void Prepare()
  {
   ArenaSceneBuilder.RebuildGroundPoses();EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
   var arena=UnityEngine.Object.FindFirstObjectByType<ArenaController>();arena.ui.gameObject.SetActive(false);
   foreach(var actor in arena.scenePlayers)actor.gameObject.SetActive(false);arena.ballRoot.gameObject.SetActive(false);
   for(int row=0;row<2;row++)for(int column=0;column<4;column++)
   {
    var kind=row==0?AnimalKind.Penguin:AnimalKind.Giraffe;
    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AnimalFootball/Prefabs/"+kind+".prefab");
    var view=UnityEngine.Object.Instantiate(prefab).GetComponent<AnimalView>();view.animator.enabled=false;
    view.transform.position=new Vector3(-9+column*6,row==0?2.2f:-3,0);view.transform.localScale=Vector3.one*1.3f;
    var state=new ArenaSimulation(kind,AnimalKind.Goat,120).State;var p=state.players[0];string mode=row==0?"slide":"spin";
    Check(view.transitionPose!=null && view.transitionPose.sprite!=null,"Missing transition art");
    p.mode=mode;view.PresentGroundPose(p,state,.08f);Check(view.TransitionWeight>.99f,"Entry crouch missing");
    state.freeze=.7f;var before=view.groundPose.transform.localRotation;view.PresentGroundPose(p,state,.5f);
    Check(view.TransitionWeight>.99f && view.groundPose.transform.localRotation==before,"Freeze advanced transition");state.freeze=0;
    view.PresentGroundPose(p,state,.3f);Check(view.GroundWeight>.99f && view.StandingWeight==0,"Full prone state missing");
    p.mode="";view.PresentGroundPose(p,state,.18f);Check(view.TransitionWeight>.5f,"Recovery crouch missing");
    p.stun=.4f;view.PresentGroundPose(p,state,.01f);Check(view.StandingWeight==1 && !view.groundPose.enabled && !view.transitionPose.enabled,"Hit failed to interrupt recovery");p.stun=0;
    p.mode=mode;view.PresentGroundPose(p,state,.3f);p.mode="";view.PresentGroundPose(p,state,.4f);
    Check(view.StandingWeight==1 && !view.transitionPose.enabled,"Standing recovery failed");
    p.mode=mode;view.PresentGroundPose(p,state,column==0?.08f:.3f);
    if(column>=2){p.mode="";view.PresentGroundPose(p,state,column==2?.20f:.4f);}
    if(row==1 && column==1)view.groundPose.transform.localRotation=Quaternion.identity;
    Check(Mathf.Abs(view.StandingWeight+view.TransitionWeight+view.GroundWeight-1)<.001f,"Pose weights invalid");
   }
   Directory.CreateDirectory("Validation");var target=new RenderTexture(1400,760,24);target.Create();arena.gameCamera.aspect=1400f/760;arena.gameCamera.orthographicSize=7.6f;
   RenderPipeline.SubmitRenderRequest(arena.gameCamera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
   RenderTexture.active=target;var image=new Texture2D(1400,760,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1400,760),0,0);image.Apply();File.WriteAllBytes("Validation/Ground-Transition-Sequence.png",image.EncodeToPNG());RenderTexture.active=null;
   UnityEngine.Object.DestroyImmediate(image);target.Release();UnityEngine.Object.DestroyImmediate(target);
   Debug.Log("GROUND_TRANSITION_VALIDATION_PASS: entry, freeze, prone, recovery, interruption, reentry, restoration");
  }
  public static void Build(){Prepare();EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);ArenaSceneBuilder.BuildWeb();}
 }
}
