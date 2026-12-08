using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
 [InitializeOnLoad] public static class MapArrivalValidation
 {
  const string Key="MapArrivalValidation";static int index;static bool selected;static double start;
  static readonly string[] Maps={"stadium","jungle","glacier","mushroom","beach"};
  static MapArrivalValidation(){EditorApplication.update+=Tick;}
  public static void Run(){ArenaSceneBuilder.BuildAll();SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
  static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
  static void Tick(){if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
   try{if(start==0)start=EditorApplication.timeSinceStartup;if(EditorApplication.timeSinceStartup-start>100)throw new Exception("Map arrival preview timeout");
    var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a==null||a.ui==null)return;var intro=a.ui.GetComponent<IdentityAndMatchIntro>();if(intro==null||a.GetComponent<BeachPresentation>()==null)return;
    var f=a.GetComponent<ArenaFrontEnd>();f.enabled=false;f.opening.SetActive(false);f.account.SetActive(false);f.home.SetActive(false);f.store.SetActive(false);AudioListener.volume=0;intro.enabled=false;
    if(!selected){intro.ShowMapPreview("teams",Maps[index]);a.ui.transform.Find("Match versus introduction/Preview controls").gameObject.SetActive(false);selected=true;return;}
    var panel=(MapArrivalPanel)typeof(IdentityAndMatchIntro).GetField("mapArrival",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(intro);if(!panel.ArtworkReady)return;
    void Capture(string name,float t,int w=1400,int h=760){a.ui.GetComponent<CanvasScaler>().matchWidthOrHeight=(float)w/h>=1400f/760?1:0;intro.RenderIntro(t);Canvas.ForceUpdateCanvases();ArenaValidation.CaptureRuntime(a,name,w,h);}
    Capture("Map-Arrival-"+Maps[index],1.2f);Capture("Map-Arrival-"+Maps[index]+"-Mobile",1.2f,844,390);
    var cover=a.ui.transform.Find("Match versus introduction");var map=cover.Find("Map arrival introduction");Check(map.gameObject.activeSelf,"map hidden too early");
    Check(map.Find("Arena name").GetComponent<Text>().text==ArenaSimulation.MapName(Maps[index]),"wrong map title");
    Check(map.Find("Selected arena background").GetComponent<Image>().sprite!=null,"missing background");
    Check(!intro.PresentationComplete,"ready before intro complete");
    if(index==4){for(int k=0;k<36;k++)Capture("Map-Arrival-Sequence-"+k.ToString("D2"),k*.13f,844,390);Capture("Map-Arrival-To-Versus",3.5f);}
    intro.RenderIntro(3.5f);Check(!map.gameObject.activeSelf,"map obstructs versus");
    typeof(IdentityAndMatchIntro).GetField("introStarted",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(intro,true);typeof(IdentityAndMatchIntro).GetField("began",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(intro,Time.unscaledTime-7);Check(intro.PresentationComplete,"ready after intro completion");
    intro.ClosePreview();Check(!intro.IsShowing,"preview did not close");selected=false;index++;if(index<Maps.Length)return;
    Debug.Log("MAP_ARRIVAL_PASS: all five backgrounds/names, mobile/PC, map-to-versus transition, readiness, preview cleanup");SessionState.SetBool(Key,false);EditorApplication.Exit(0);
   }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
  }
 }
}
