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
                var clips=(Dictionary<string,AudioClip>)Field(sound,"clips");if(clips.Count<GameAudio.Files.Count)return;
                var a=sound.GetComponent<ArenaController>();var f=a.GetComponent<ArenaFrontEnd>();var music=(AudioSource)Field(sound,"music");
                if(step==0){foreach(var key in GameAudio.Files.Keys)if(!GameAudio.Play(key))throw new Exception("Cue unavailable "+key);f.Show(FrontScreen.Lobby);changed=EditorApplication.timeSinceStartup;step++;return;}
                if(EditorApplication.timeSinceStartup-changed<2)return;
                string expected=step==1?"lobby":step==2?"shop":"match";
                if(music.clip==null||music.clip.name!=expected||!music.isPlaying)throw new Exception("Music route failed "+expected);
                if(step==1)f.Show(FrontScreen.Shop);
                else if(step==2)a.StartMatch(ArenaMode.Practice);
                else{
                    var m=a.Match;var loop=(AudioSource)Field(sound,"shellLoop");var update=typeof(GameAudio).GetMethod("UpdateShellLoop",BindingFlags.NonPublic|BindingFlags.Instance);
                    void Loop(){update.Invoke(sound,new object[]{m});}
                    void Check(bool v,string msg){if(!v)throw new Exception("Shell audio: "+msg);}
                    m.phase="playing";m.kickoff=m.freeze=m.goalDelay=0;m.shells.Clear();m.shells.Add(new ShellState{owner=m.players[0].id,life=4});Loop();Check(loop.loop&&loop.isPlaying&&loop.clip.name=="turtle_spin","starts and loops");
                    m.freeze=.7f;Loop();Check(!loop.isPlaying,"cutin pauses");m.freeze=0;Loop();Check(loop.isPlaying,"resumes");
                    m.shells.Add(new ShellState{owner=m.players[1].id,life=4});Loop();Check(loop.isPlaying,"multiple shells share one loop");m.shells.RemoveAt(0);Loop();Check(loop.isPlaying,"remaining shell continues");
                    m.goalDelay=1;Loop();Check(!loop.isPlaying&&loop.clip==null,"goal stops");m.goalDelay=0;Loop();Check(loop.isPlaying,"restart");m.shells.Clear();Loop();Check(!loop.isPlaying,"return stops");
                    m.shells.Add(new ShellState{owner=m.players[0].id,life=4});m.phase="finished";Loop();Check(!loop.isPlaying,"finish stops");m.phase="playing";Loop();sound.enabled=false;Check(!loop.isPlaying,"disable stops");
                    Check(GameAudio.Play("trex_spit"),"spit aliases loaded bite clip");
                    sound.enabled=true;m.phase="playing";m.freeze=m.goalDelay=m.kickoff=0;m.players[0].mode="cat_punch";m.players[0].modeTime=1.5f;
                    var catUpdate=typeof(GameAudio).GetMethod("UpdateCatLoop",BindingFlags.NonPublic|BindingFlags.Instance);
                    void Cat(){catUpdate.Invoke(sound,new object[]{m});}
                    Cat();var cat=(AudioSource)Field(sound,"catLoop");Check(cat.isPlaying&&cat.loop,"cat loop starts");m.freeze=.5f;Cat();Check(!cat.isPlaying,"cat pauses");m.freeze=0;Cat();Check(cat.isPlaying,"cat resumes");m.goalDelay=1;Cat();Check(!cat.isPlaying,"cat goal stops");m.goalDelay=0;m.players[0].mode="";Cat();Check(cat.clip==null,"cat end stops");m.players[0].mode="cat_punch";Cat();sound.enabled=false;Check(!cat.isPlaying,"cat disable stops");
                    Debug.Log("AUDIO_RUNTIME_PASS: all "+GameAudio.Files.Count+" MP3s decoded; music routes and shell loop start/pause/resume/return/goal/finish/disable passed");SessionState.SetBool(Key,false);EditorApplication.Exit(0);return;}
                step++;changed=EditorApplication.timeSinceStartup;
            }catch(Exception e){Debug.LogException(e);SessionState.SetBool(Key,false);EditorApplication.Exit(1);}
        }
    }
}

