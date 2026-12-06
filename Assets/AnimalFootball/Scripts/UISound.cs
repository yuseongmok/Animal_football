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
            MakeCue("tree_land", .35f, 220, 50, .4f);
            MakeCue("sleigh_hit", .2f, 850, 90, .35f);
            MakeCue("sleigh_wall", .15f, 620, 160, .2f);
            MakeCue("sleigh_bell", .18f, 1350, 1600, .01f);
            MakeCue("star_meteor", .18f, 820, 180, .18f);
            MakeCue("star_meteor_hit", .3f, 1250, 48, .55f);
            MakeCue("star_launch", .28f, 540, 1100, .08f);
            MakeCue("star_catch", .25f, 900, 320, .15f);
            MakeCue("star_release", .22f, 240, 1000, .2f);
            MakeCue("rainbow_open", .7f, 523, 1046, .03f);
            MakeCue("cat_hunt", .2f, 540, 180, .18f);
            MakeCue("cat_paw", .08f, 700, 300, .12f);
            MakeCue("cat_hit0", .065f, 350, 100, .4f);
            MakeCue("cat_hit1", .075f, 430, 130, .35f);
            MakeCue("cat_hit2", .06f, 520, 150, .4f);
            MakeCue("cat_finish", .38f, 320, 55, .5f);
            MakeCue("fox_clone", .24f, 380, 1200, .12f);
            MakeCue("fox_magic", .65f, 450, 1500, .08f);
            MakeCue("fox_pop", .24f, 600, 75, .4f);
            MakeCue("monkey_throw", .12f, 450, 800, .12f);
            MakeCue("monkey_slip", .25f, 780, 95, .3f);
            MakeCue("monkey_storm", .5f, 260, 720, .15f);
            MakeCue("trex_lunge", .2f, 360, 100, .2f);
            MakeCue("trex_bite", .22f, 200, 65, .5f);
            MakeCue("trex_spit", .25f, 150, 650, .4f);
            MakeCue("trex_roar", .7f, 100, 38, .7f);
            MakeCue("turtle_hide", .25f, 300, 120, .1f);
            MakeCue("turtle_throw", .3f, 160, 650, .15f);
            MakeCue("turtle_bounce", .22f, 980, 170, .35f);
            MakeCue("turtle_ball", .19f, 480, 100, .3f);
            MakeCue("turtle_hit", .32f, 170, 45, .65f);
            MakeCue("elephant_grab", .35f, 230, 410, .2f);
            MakeCue("elephant_collision", .22f, 180, 65, .6f);
            MakeCue("elephant_slam", .65f, 110, 42, .8f);
            MakeCue("elephant_drop", .3f, 480, 95, .18f);
            MakeCue("octopus_pull", .3f, 450, 180, .1f);
            MakeCue("octopus_ink", .5f, 130, 70, .6f);
            MakeCue("mushroom_bounce",.3f,180,850,.08f);
            MakeCue("mushroom_wall",.18f,220,600,.06f);
            MakeCue("surf_wave",.55f,230,90,.42f);
            MakeCue("crab_hit",.2f,520,100,.4f);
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
                if(name.StartsWith("turtle_")){envelope*=1.35f;}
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
