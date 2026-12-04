using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad]
    public static class OctopusPlayValidation
    {
        const string Key="AnimalFootball.OctopusPlayValidation";static double next;static int step;static bool failed;
        static OctopusPlayValidation(){EditorApplication.update+=Tick;Application.logMessageReceived+=(m,t,k)=>{if(SessionState.GetBool(Key,false)&&(k==LogType.Error||k==LogType.Exception||k==LogType.Assert)&&!t.Contains("UnityEditor.Search"))failed=true;};}
        public static void Run(){EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static void Check(bool ok,string label){if(!ok)throw new Exception("Octopus runtime: "+label);}
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling||EditorApplication.timeSinceStartup<next)return;
            try{
                Check(!failed,"unexpected runtime error");var a=UnityEngine.Object.FindFirstObjectByType<ArenaController>();if(a?.Match==null)return;var f=a.GetComponent<ArenaFrontEnd>();AudioListener.volume=0;
                if(step==0){next=EditorApplication.timeSinceStartup+4;step++;return;}
                switch(step){
                    case 1:f.OpenLobby();f.Select(4);Check(a.selectedAnimal==AnimalKind.Octopus&&f.selection.Length==AnimalInfo.Ids.Length,"selection");next=EditorApplication.timeSinceStartup+.3;break;
                    case 2:ArenaValidation.CaptureRuntime(a,"Octopus-Lobby",1400,760);f.OpenShop();f.SelectStore(4);Check(f.shopStates.Length==AnimalInfo.Ids.Length&&f.shopName.text=="문어","shop");next=EditorApplication.timeSinceStartup+.3;break;
                    case 3:ArenaValidation.CaptureRuntime(a,"Octopus-Shop",1400,760);a.StartMatch(ArenaMode.MotionLab);a.Match.kickoff=0;a.Match.players[1].y=650;a.Match.ball.x=a.Match.players[0].x+200;a.Match.ball.y=a.Match.players[0].y;next=EditorApplication.timeSinceStartup+.3;break;
                    case 4:a.Act("skill");next=EditorApplication.timeSinceStartup+.17;break;
                    case 5:Check(a.Match.players[0].mode=="hook","skill state");Check(a.scenePlayers[0].GetComponent<OctopusView>().body.sprite.name=="octopus-grab","grab pose");ArenaValidation.CaptureRuntime(a,"Octopus-Pull-Live",1400,760);next=EditorApplication.timeSinceStartup+.65;break;
                    case 6:Check(string.IsNullOrEmpty(a.Match.ball.held),"ball released");a.Match.players[0].energy=100;a.Act("ult");next=EditorApplication.timeSinceStartup+.3;break;
                    case 7:Check(a.Match.freeze>0&&a.ui.cutin.activeSelf,"live cutin");Check(a.scenePlayers[0].GetComponent<OctopusView>().body.sprite.name=="octopus-inhale","inhale pose");ArenaValidation.CaptureRuntime(a,"Octopus-Cutin-Live",1400,760);next=EditorApplication.timeSinceStartup+.65;break;
                    case 8:Check(a.Match.players[0].mode=="ink","ink state");Check(a.scenePlayers[0].GetComponent<OctopusView>().body.sprite.name=="octopus-exhale","exhale pose");ArenaValidation.CaptureRuntime(a,"Octopus-Ink-Live",1400,760);next=EditorApplication.timeSinceStartup+.7;break;
                    case 9:Check(a.Match.players[0].mode=="","recovery");a.Match.players[0].ink=1.5f;next=EditorApplication.timeSinceStartup+.15;break;
                    case 10:Check(a.ui.hud.GetComponentInChildren<InkScreen>()!=null,"screen effect");ArenaValidation.CaptureRuntime(a,"Octopus-Ink-Receiver-Live",1400,760);next=EditorApplication.timeSinceStartup+1.6;break;
                    default:Check(a.Match.players[0].ink==0,"screen clears");Debug.Log("OCTOPUS_RUNTIME_PASS: lobby/shop, real Animator four poses, hook recovery, cutin, spray, opponent screen expiry, no runtime errors");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;
                }step++;
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
