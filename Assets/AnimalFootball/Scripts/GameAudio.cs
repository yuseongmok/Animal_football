using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
namespace AnimalFootball
{
    // MP3s stay outside the initial WebGL data archive. Effects warm sequentially;
    // music downloads only when its screen is visited. Originals remain in Sounds.
    public sealed class GameAudio : MonoBehaviour
    {
        public static readonly Dictionary<string,string> Files = new Dictionary<string,string> {
            {"intro","시작 인트로"},{"lobby","로비 브금"},{"shop","동물 상점"},{"search","매칭 브금"},{"match_ready","매칭후 게임 대기시작"},{"match","경기 브금"},
            {"click","버튼누르는 소리"},{"bump","박치기"},{"dash","대쉬"},{"goal","골"},{"countdown","카운트다운"},{"kickoff","경기 시작할때 호루라기"},{"finish","호루라기"},
            {"ultimate","궁극기 컷씬 등장"},{"goat_voice","궁극기 쓸때 염소소리"},{"penguin_voice","궁극기 쓸때 펭귄소리"},{"rabbit_voice","궁극기 쓸때 토끼소리"},
            {"satan","사탄화"},{"penguin_shot","황제펭귄슛"},{"rabbit_shot","쩜프샷"}
        };
        static GameAudio instance;
        readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();
        readonly HashSet<string> loading = new HashSet<string>(), failed = new HashSet<string>();
        readonly Dictionary<string,string> modes = new Dictionary<string,string>();
        AudioSource music, fx, voice; ArenaController arena; string wanted; bool wasInMatch;
        float duckUntil; int cutinId=-1, launchedId=-1; bool finished;
        void Awake(){instance=this;arena=GetComponent<ArenaController>();music=Source(.28f);music.loop=true;fx=Source(.65f);voice=Source(.7f);}
        AudioSource Source(float volume){var s=gameObject.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0;s.volume=volume;return s;}
        IEnumerator Start(){foreach(var key in Files.Keys)if(!IsMusic(key))yield return Load(key);}
        static bool IsMusic(string k)=>k=="intro"||k=="lobby"||k=="shop"||k=="search"||k=="match_ready"||k=="match";
        IEnumerator Load(string key)
        {
            if(clips.ContainsKey(key)||failed.Contains(key))yield break;
            if(loading.Contains(key)){while(loading.Contains(key))yield return null;yield break;}
            loading.Add(key);
            string url=Application.streamingAssetsPath+"/Audio/"+key+".mp3";
            if(!url.Contains("://"))url=new Uri(url).AbsoluteUri;
            using(var request=UnityWebRequestMultimedia.GetAudioClip(url,AudioType.MPEG)){
                request.timeout=20;yield return request.SendWebRequest();
                if(request.result==UnityWebRequest.Result.Success){var clip=DownloadHandlerAudioClip.GetContent(request);if(clip!=null){clip.name=key;clips[key]=clip;}}
                if(!clips.ContainsKey(key)){failed.Add(key);Debug.LogWarning("Audio unavailable: "+key+" "+request.error);}
            }
            loading.Remove(key);
        }
        public static bool Play(string key){if(instance==null||!Files.ContainsKey(key))return false;return instance.PlayLoaded(key);}
        bool PlayLoaded(string key){if(!clips.TryGetValue(key,out var clip))return false;var output=key.EndsWith("_voice")?voice:fx;output.PlayOneShot(clip);duckUntil=Time.unscaledTime+.6f;return true;}
        void Update()
        {
            if(arena==null||arena.ui==null)return;
            var front=GetComponent<ArenaFrontEnd>();var intro=arena.ui.GetComponent<IdentityAndMatchIntro>();var queue=arena.ui.GetComponent<MatchmakingUI>();
            var m=arena.Match;
            string next=arena.InMatch?(m!=null&&m.phase=="finished"?null:"match"):
                intro!=null&&intro.IsShowing?"match_ready":queue!=null&&queue.IsSearching?"search":front!=null&&front.Screen==FrontScreen.Shop?"shop":front!=null&&front.Screen==FrontScreen.Opening?"intro":"lobby";
            if(next!=wanted){wanted=next;if(next!=null)StartCoroutine(Load(next));}
            AudioClip target=null;if(wanted!=null)clips.TryGetValue(wanted,out target);
            float volume=music.clip==target&&target!=null?(Time.unscaledTime<duckUntil||m!=null&&arena.InMatch&&m.freeze>0?.09f:.28f):0;
            music.volume=Mathf.MoveTowards(music.volume,volume,Time.unscaledDeltaTime*.8f);
            if(music.volume<=.001f&&music.clip!=target){music.Stop();music.clip=target;if(target!=null)music.Play();}
            if(!arena.InMatch||m==null){wasInMatch=false;modes.Clear();return;}
            if(!wasInMatch){wasInMatch=true;modes.Clear();cutinId=launchedId=-1;finished=false;}
            if(m.phase=="finished"&&!finished){finished=true;Play("finish");}
            if(m.freeze>0&&m.cutin!=null&&m.cutin.id!=cutinId){cutinId=m.cutin.id;Play(m.cutin.animal+"_voice");}
            foreach(var p in m.players){string key=p.side.ToString();modes.TryGetValue(key,out var before);if(before!=p.mode){if(p.mode=="dash")Play("dash");if(p.mode=="satan")Play("satan");if(before=="aim"&&m.freeze<=0&&m.goalDelay<=0&&m.kickoff<=0)Play("rabbit_shot");}modes[key]=p.mode;}
            // Penguin projectile appears after the shared cutin freeze, not on button press.
            if(m.freeze<=0&&m.cutin!=null&&m.cutin.animal=="penguin"&&cutinId==m.cutin.id&&launchedId!=cutinId){Play("penguin_shot");launchedId=cutinId;}
        }
        void OnDestroy(){if(instance==this)instance=null;foreach(var c in clips.Values)Destroy(c);}
    }
}
