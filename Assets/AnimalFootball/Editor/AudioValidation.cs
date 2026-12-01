using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace AnimalFootball.Editor
{
    [InitializeOnLoad]
    public static class AudioValidation
    {
        const string Key="AnimalFootball.AudioValidation";
        static double began, changed; static int step; static bool requested;
        static AudioValidation(){EditorApplication.update+=Tick;}
        public static void Run(){GameAudioBuild.Prepare();EditorSceneManager.OpenScene(ArenaSceneBuilder.ScenePath);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;}
        static object Field(object o,string name)=>o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);
        static void Tick()
        {
            if(!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying)return;
            if(began==0)began=EditorApplication.timeSinceStartup;
            try{
                var sound=UnityEngine.Object.FindFirstObjectByType<GameAudio>();
                if(EditorApplication.timeSinceStartup-began>65)throw new Exception("Audio validation timeout at step "+step);
                if(sound==null)return;
                if(!requested){requested=true;AudioListener.volume=0;foreach(var key in GameAudio.Files.Keys)sound.StartCoroutine((IEnumerator)typeof(GameAudio).GetMethod("Load",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(sound,new object[]{key}));}
                var clips=(Dictionary<string,AudioClip>)Field(sound,"clips");if(clips.Count<20)return;
                var a=sound.GetComponent<ArenaController>();var f=a.GetComponent<ArenaFrontEnd>();var music=(AudioSource)Field(sound,"music");
                if(step==0){foreach(var key in GameAudio.Files.Keys)if(!GameAudio.Play(key))throw new Exception("Cue unavailable "+key);f.Show(FrontScreen.Lobby);changed=EditorApplication.timeSinceStartup;step++;return;}
                if(EditorApplication.timeSinceStartup-changed<2)return;
                string expected=step==1?"lobby":step==2?"shop":"match";
                if(music.clip==null||music.clip.name!=expected||!music.isPlaying)throw new Exception("Music route failed "+expected);
                if(step==1)f.Show(FrontScreen.Shop);
                else if(step==2)a.StartMatch(ArenaMode.Practice);
                else{Debug.Log("AUDIO_RUNTIME_PASS: all 20 external MP3s decoded, cues dispatched, lobby/shop/match playback routes passed");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}
                step++;changed=EditorApplication.timeSinceStartup;
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}
