using UnityEngine;
using System.Collections.Generic;
namespace AnimalFootball
{
    public sealed class UISound : MonoBehaviour
    {
        static UISound instance;
        AudioSource source;
        AudioClip click, win;
        readonly Dictionary<string, AudioClip> cues = new Dictionary<string, AudioClip>();
        void Awake()
        {
            instance = this; if(GetComponent<GameAudio>()==null)gameObject.AddComponent<GameAudio>(); source = gameObject.AddComponent<AudioSource>(); source.playOnAwake = false; source.volume = .16f;
            click = Tone(false); win = Tone(true);
            MakeCue("swing", .12f, 320, 90, .12f);
            MakeCue("heavy", .22f, 160, 45, .3f);
            MakeCue("hit", .1f, 220, 75, .4f);
            MakeCue("bump_clean", .22f, 440, 95, .22f);
            MakeCue("bump_glance", .11f, 1100, 550, .55f);
            MakeCue("bump_light", .08f, 280, 170, .08f);
            MakeCue("ready", .2f, 880, 1320, 0);
            MakeCue("ultimate", .48f, 90, 560, .15f);
            MakeCue("ice", .28f, 1500, 650, .18f);
            MakeCue("rabbit_land", .2f, 210, 65, .22f);
            MakeCue("goal", .65f, 523, 1046, .02f);
            MakeCue("victory", .85f, 523, 1046, 0);
            MakeCue("draw", .45f, 440, 660, 0);
            MakeCue("defeat", .5f, 440, 220, 0);
        }
        void MakeCue(string name, float seconds, float from, float to, float noise)
        {
            const int rate = 24000;
            var samples = new float[Mathf.CeilToInt(seconds * rate)];
            float phase = 0; uint seed = 17;
            for (int i = 0; i < samples.Length; i++)
            {
                float progress = (float)i / samples.Length;
                float pitch = Mathf.Lerp(from, to, progress);
                if (name == "goal" || name == "victory") pitch = from * (progress < .25f ? 1 : progress < .5f ? 1.25f : progress < .75f ? 1.5f : 2);
                phase += pitch * Mathf.PI * 2 / rate;
                seed = unchecked(seed * 1664525u + 1013904223u);
                float hiss = (seed & 65535) / 32767.5f - 1;
                float envelope = Mathf.Min(1, i / 120f) * Mathf.Pow(1 - progress, 1.4f);
                samples[i] = (Mathf.Sin(phase) * .6f + Mathf.Sin(phase * 2) * .12f + hiss * noise) * envelope * .65f;
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false); clip.SetData(samples, 0); cues.Add(name, clip);
        }
        public static void Cue(string name)
        {
            if(GameAudio.Play(name))return;
            if (instance != null && instance.cues.TryGetValue(name, out var clip)) instance.source.PlayOneShot(clip);
        }
        static AudioClip Tone(bool success)
        {
            int count = success ? 12000 : 2400; var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / 24000f, frequency = success ? (i < 4000 ? 523 : i < 8000 ? 659 : 784) : 720 - t * 3000;
                samples[i] = Mathf.Sin(t * frequency * Mathf.PI * 2) * Mathf.Min(1, i / 100f) * (1 - (float)i / count) * .45f;
            }
            var clip = AudioClip.Create(success ? "Success chime" : "Button pop", count, 1, 24000, false); clip.SetData(samples, 0); return clip;
        }
        public static void Play(bool success) { if(!success&&GameAudio.Play("click"))return; if (instance != null) instance.source.PlayOneShot(success ? instance.win : instance.click); }
        void OnDestroy() { if (instance == this) instance = null; Destroy(click); Destroy(win); foreach (var clip in cues.Values) Destroy(clip); }
    }
}
