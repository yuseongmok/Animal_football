using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace AnimalFootball
{
    public sealed class ArenaFeel : MonoBehaviour
    {
        ArenaController arena;
        readonly SpriteRenderer[] dust = new SpriteRenderer[48], stars = new SpriteRenderer[12];
        readonly SpriteRenderer[] chargeRings = new SpriteRenderer[4];
        readonly float[] life = new float[48], step = new float[4];
        readonly Vector3[] drift = new Vector3[48];
        readonly int[] impacts = new int[4];
        int cursor, cutin;
        float shake, previousClock, lastVibration = -1;
        Vector3 cameraRest;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void AF_Vibrate(int milliseconds);
#endif
        void Awake()
        {
            arena = GetComponent<ArenaController>(); cameraRest = arena.gameCamera.transform.localPosition;
            for (int i = 0; i < dust.Length; i++) dust[i] = Make("Foot dust " + i, 30);
            for (int i = 0; i < stars.Length; i++) stars[i] = Make("Stun orbit " + i, 1700);
            for (int i = 0; i < 4; i++) { chargeRings[i] = Make("Charge ready ring " + i, 80); chargeRings[i].sprite = arena.ringSprite; }
        }
        SpriteRenderer Make(string name, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(arena.effectsRoot);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = arena.circleSprite; sr.sharedMaterial = arena.spriteMaterial; sr.sortingOrder = order; sr.enabled = false; return sr;
        }
        public void Impact(bool vibrate, float strength, int milliseconds = 70)
        {
            shake = Mathf.Max(shake, strength);
            if (!vibrate || Time.unscaledTime - lastVibration < .25f) return;
            lastVibration = Time.unscaledTime;
#if UNITY_WEBGL && !UNITY_EDITOR
            AF_Vibrate(milliseconds);
#elif UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
        void LateUpdate()
        {
            var match = arena.Match; if (match == null) return;
            if (match.clock < previousClock) { cutin = 0; System.Array.Clear(impacts, 0, impacts.Length); }
            previousClock = match.clock;
            float dt = Time.unscaledDeltaTime;
            if (arena.InMatch && match.cutin != null && match.freeze > 0 && match.cutin.id != cutin)
            { cutin = match.cutin.id; Impact(match.cutin.side == arena.LocalSide, .12f); }
            for (int i = 0; i < 4; i++)
            {
                if (i >= match.players.Count) { chargeRings[i].enabled = false; for (int j = 0; j < 3; j++) stars[i * 3 + j].enabled = false; continue; }
                var p = match.players[i];
                if (p.impactId > impacts[i]) { impacts[i] = p.impactId; if (arena.InMatch) Impact(i == arena.LocalSide, .22f); }
                Vector3 feet = ArenaSimulation.World(p.x, p.y) + Vector3.down * .15f;
                var chargeRing = chargeRings[i]; chargeRing.enabled = arena.InMatch && !FoxView.Hidden(match,p,arena.LocalSide) && p.mode == "charge";
                bool full = p.bumpCharge >= .999f;
                float pulse = full ? 1 + Mathf.Sin(match.clock * 12) * .08f : .65f + p.bumpCharge * .35f;
                chargeRing.transform.position = feet; chargeRing.transform.localScale = new Vector3(pulse, pulse * .4f, 1);
                chargeRing.color = full ? new Color(1, .85f, .08f, .95f) : new Color(.2f, .9f, 1, .35f + p.bumpCharge * .4f);
                if (arena.InMatch && !FoxView.Hidden(match,p,arena.LocalSide) && match.freeze <= 0 && match.goalDelay <= 0 && match.kickoff <= 0 && p.stun <= 0 && p.runSpeed > 100)
                {
                    step[i] -= dt;
                    if (step[i] <= 0)
                    {
                        step[i] = .085f; int slot = cursor++ % dust.Length;
                        dust[slot].transform.position = feet + new Vector3((slot % 2 == 0 ? -.19f : .19f), 0, 0);
                        drift[slot] = new Vector3(-p.fx * .5f + (slot % 3 - 1) * .15f, p.fy * .5f + .25f, 0);
                        life[slot] = .4f;
                    }
                }
                for (int j = 0; j < 3; j++)
                {
                    var star = stars[i * 3 + j]; star.enabled = arena.InMatch && !FoxView.Hidden(match,p,arena.LocalSide) && p.stun > 0 && !match.players.Exists(owner=>owner.animal=="trex"&&owner.mode=="mawhold"&&owner.id==p.grabbedBy);
                    float angle = match.clock * 7 + j * Mathf.PI * 2 / 3;
                    star.transform.position = feet + new Vector3(Mathf.Cos(angle) * .42f, 1.55f + Mathf.Sin(angle) * .15f, 0);
                    star.transform.localScale = Vector3.one * .065f; star.color = new Color(1, .85f, .12f);
                }
            }
            for (int i = 0; i < dust.Length; i++)
            {
                if (!arena.InMatch) life[i] = 0;
                if (match.freeze <= 0) life[i] = Mathf.Max(0, life[i] - dt);
                dust[i].enabled = life[i] > 0; if (life[i] <= 0) continue;
                if (match.freeze <= 0) dust[i].transform.position += drift[i] * dt;
                dust[i].transform.localScale = Vector3.one * (.055f + (.4f - life[i]) * .2f);
                dust[i].color = new Color(.72f, .52f, .29f, life[i] * 1.1f);
            }
            shake = Mathf.Max(0, shake - dt * .85f);
            if (!arena.InMatch) shake = 0;
            arena.gameCamera.transform.localPosition = cameraRest + new Vector3(Mathf.Sin(Time.unscaledTime * 91), Mathf.Cos(Time.unscaledTime * 113), 0) * shake;
        }
        void OnDisable() { if (arena != null && arena.gameCamera != null) arena.gameCamera.transform.localPosition = cameraRest; }
    }
}
