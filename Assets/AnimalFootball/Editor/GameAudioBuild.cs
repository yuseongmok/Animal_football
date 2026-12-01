using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace AnimalFootball.Editor
{
    public sealed class GameAudioBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report){Prepare();}
        [MenuItem("Animal Football/Prepare Audio")]
        public static void Prepare()
        {
            Directory.CreateDirectory("Assets/StreamingAssets/Audio");
            long bytes=0;
            foreach(var pair in GameAudio.Files){
                string path="Assets/AnimalFootball/Sounds/"+pair.Value+".mp3";
                if(!File.Exists(path))throw new Exception("Missing audio: "+path);
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if(clip==null||clip.length<=0)throw new Exception("Invalid audio: "+path);
                File.Copy(path,"Assets/StreamingAssets/Audio/"+pair.Key+".mp3",true);bytes+=new FileInfo(path).Length;
                Debug.Log("AUDIO_FILE "+pair.Key+" seconds="+clip.length.ToString("F2"));
            }
            AssetDatabase.Refresh();Debug.Log("AUDIO_PASS: "+GameAudio.Files.Count+" clips, external bytes="+bytes);
        }
        public static void Build(){Prepare();ArenaSceneBuilder.BuildWeb();}
    }
}
