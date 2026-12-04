using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad]
    public static class OctopusReceiverPreview
    {
        const string Key="OctopusReceiverPreview";static int step;static double next;
        static OctopusReceiverPreview(){EditorApplication.update+=Tick;}
        public static void Run(){EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void ValidateMask(ArenaController a,string name,int width,int height)
        {
            var ink=a.ui.hud.GetComponentInChildren<InkScreen>();
            if(ink.raycastTarget||!ink.material.shader.isSupported)throw new Exception("Ink mask shader or touch protection invalid");
            var bounds=(Rect)typeof(InkScreen).GetField("renderedBounds",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(ink);
            var safes=ink.material.GetVectorArray("_SafeRects");
            int count=ink.material.GetInt("_SafeCount");
            if(count<7)throw new Exception("Missing UI protection");
            var image=new Texture2D(2,2);image.LoadImage(System.IO.File.ReadAllBytes("Validation/"+name+".png"));
            ink.enabled=false;
            try { ArenaValidation.CaptureRuntime(a,name+"-Clear",width,height); }
            finally { ink.enabled=true; }
            var clear=new Texture2D(2,2);clear.LoadImage(System.IO.File.ReadAllBytes("Validation/"+name+"-Clear.png"));
            int samples=0;
            foreach(var offset in new[]{Vector2.zero,Vector2.left*.55f,Vector2.right*.55f,Vector2.up*.55f,Vector2.down*.55f})
                for(int n=0;n<count;n++){
                    var safe=safes[n];float radius=Mathf.Min(safe.z,safe.w);
                    float x=safe.x+offset.x*radius,y=safe.y+offset.y*radius;
                    int px=Mathf.Clamp(Mathf.RoundToInt((x-bounds.xMin)/bounds.width*width),0,width-1),py=Mathf.Clamp(Mathf.RoundToInt((y-bounds.yMin)/bounds.height*height),0,height-1);
                    var c=image.GetPixel(px,py);var expected=clear.GetPixel(px,py);
                    if(Mathf.Max(Mathf.Abs(c.r-expected.r),Mathf.Abs(c.g-expected.g),Mathf.Abs(c.b-expected.b))>.035f)throw new Exception("Ink covers control pixels at "+n+" "+px+","+py+" rect="+safe+" bounds="+bounds+" offset="+offset+" colors="+c+"/"+expected);
                    samples++;
                }
            UnityEngine.Object.DestroyImmediate(image);UnityEngine.Object.DestroyImmediate(clear);
            Debug.Log("INK_UI_MASK_PASS: "+samples+" rendered control pixels match clear view; rounded shader supported; raycasts disabled");
        }
        static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
            try{var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.Match==null)return;AudioListener.volume=0;
                if(step==0){step++;next=EditorApplication.timeSinceStartup+3;return;}
                if(step==1){a.GetComponent<ArenaFrontEnd>().OpenLobby();a.selectedAnimal=AnimalKind.Penguin;a.opponentAnimal=AnimalKind.Octopus;a.StartMatch(ArenaMode.Practice);var g=a.Match;g.kickoff=0;g.players[0].name="먹물에 맞은 나";g.players[1].name="상대 문어";g.players[1].x=730;g.players[1].y=380;g.players[1].fx=-1;g.players[1].fy=0;g.players[1].energy=100;g.ball.x=700;g.ball.y=180;var sim=(ArenaSimulation)typeof(ArenaController).GetField("simulation",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(a);if(!sim.Action(1,"ult"))throw new Exception("Opponent cast failed");step++;next=EditorApplication.timeSinceStartup+1.28;return;}
                if(a.Match.players[0].ink<=0||a.Match.goalDelay>0)throw new Exception("Receiver ink missing or obscured by goal");
                ArenaValidation.CaptureRuntime(a,"Octopus-Soft-Ink-PC",1400,760);ValidateMask(a,"Octopus-Soft-Ink-PC",1400,760);ArenaValidation.CaptureRuntime(a,"Octopus-Soft-Ink-Mobile",844,390);ValidateMask(a,"Octopus-Soft-Ink-Mobile",844,390);Debug.Log("OCTOPUS_RECEIVER_PREVIEW_PASS: opponent ultimate hit local penguin; ink active; no goal overlay");SessionState.SetBool(Key,false);EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
