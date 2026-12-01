using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace AnimalFootball.Editor
{
 public static class GroundPoseValidation
 {
  public static void Prepare()
  {
   ArenaSceneBuilder.RebuildGroundPoses();
   EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);
   var arena=UnityEngine.Object.FindFirstObjectByType<ArenaController>();
   arena.ui.gameObject.SetActive(false);
   foreach(var actor in arena.scenePlayers) actor.gameObject.SetActive(false);
   arena.ballRoot.gameObject.SetActive(false);
   for(int i=0;i<4;i++)
   {
    bool penguin=i<2; string animal=penguin?"Penguin":"Giraffe";
    var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/AnimalFootball/Prefabs/"+animal+".prefab");
    var view=UnityEngine.Object.Instantiate(prefab).GetComponent<AnimalView>(); view.animator.enabled=false;
    view.transform.position=new Vector3(-8+i*5,0,0);view.transform.localScale=Vector3.one*1.4f;
    if(view.groundPose==null||view.groundPose.sprite==null)throw new Exception("Missing dedicated sprite");
    var state=new ArenaSimulation(penguin?AnimalKind.Penguin:AnimalKind.Giraffe,AnimalKind.Goat,120).State;
    var p=state.players[0];p.mode=penguin?"slide":"spin";
    view.PresentGroundPose(p,state,.4f);
    if(!view.groundPose.enabled)throw new Exception("Pose not visible");
    foreach(var sr in view.facing.GetComponentsInChildren<SpriteRenderer>())if(sr.color.a>.01f)throw new Exception("Standing art leaked");
    if(i%2==1)view.groundPose.transform.localRotation=Quaternion.Euler(0,0,penguin?0:90);
    p.mode="";view.PresentGroundPose(p,state,.4f);
    if(view.groundPose.enabled)throw new Exception("Pose failed to restore standing state");
    p.mode=penguin?"slide":"spin";view.PresentGroundPose(p,state,.4f);
    if(!penguin)view.groundPose.transform.localRotation=Quaternion.Euler(0,0,i%2==0?0:90);
   }
   Directory.CreateDirectory("Validation");var target=new RenderTexture(1400,760,24);target.Create();arena.gameCamera.aspect=1400f/760;arena.gameCamera.orthographicSize=7.6f;
   RenderPipeline.SubmitRenderRequest(arena.gameCamera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
   RenderTexture.active=target;var image=new Texture2D(1400,760,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1400,760),0,0);image.Apply();File.WriteAllBytes("Validation/Dedicated-Ground-Poses.png",image.EncodeToPNG());RenderTexture.active=null;
   UnityEngine.Object.DestroyImmediate(image);target.Release();UnityEngine.Object.DestroyImmediate(target);
   Debug.Log("DEDICATED_GROUND_POSES_PASS");
  }
  public static void Build(){Prepare();EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);ArenaSceneBuilder.BuildWeb();}
 }
}
