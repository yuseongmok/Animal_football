using UnityEngine;

namespace AnimalFootball
{
    public sealed class PenguinPolish : MonoBehaviour
    {
        ArenaController arena;
        readonly SpriteRenderer[] shards = new SpriteRenderer[48], wakes = new SpriteRenderer[4];
        readonly float[] life = new float[48], clocks = new float[4];
        readonly Vector3[] drift = new Vector3[48];
        readonly AnimalView[] views = new AnimalView[4];
        readonly Transform[] leftWing = new Transform[4], rightWing = new Transform[4];
        readonly bool[] casting = new bool[4];
        int cursor;
        float previousClock, trailClock;
        Texture2D texture;
        Sprite crystal;
        void Awake()
        {
            arena = GetComponent<ArenaController>();
            texture = new Texture2D(16, 24, TextureFormat.RGBA32, false);
            for (int y = 0; y < 24; y++) for (int x = 0; x < 16; x++)
                texture.SetPixel(x, y, Mathf.Abs(x - 7.5f) / 7.5f + Mathf.Abs(y - 11.5f) / 11.5f < 1 ? Color.white : Color.clear);
            texture.Apply(); crystal = Sprite.Create(texture, new Rect(0, 0, 16, 24), new Vector2(.5f, .5f), 24);
            for (int i = 0; i < shards.Length; i++) shards[i] = Make("Penguin ice shard", crystal, 1350);
            for (int i = 0; i < 4; i++) wakes[i] = Make("Penguin slide wake", arena.ringSprite, 40);
        }
        SpriteRenderer Make(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(arena.effectsRoot, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sharedMaterial = arena.spriteMaterial; sr.sortingOrder = order; sr.enabled = false; return sr;
        }
        void Emit(Vector3 point, Vector3 velocity, bool burst)
        {
            int i = cursor++ % shards.Length;
            shards[i].transform.position = point; shards[i].transform.localScale = Vector3.one * (burst ? .14f : .075f);
            life[i] = burst ? .42f : .26f; drift[i] = velocity;
        }
        void LateUpdate()
        {
            var match = arena.Match; if (match == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            bool active = arena.InMatch && match.phase == "playing" && match.goalDelay <= 0;
            if (!active || match.clock < previousClock)
            {
                System.Array.Clear(life, 0, life.Length); casting[0] = casting[1] = false; clocks[0] = clocks[1] = trailClock = 0;
            }
            previousClock = match.clock;
            for (int i = 0; i < 4; i++)
            {
                if (i >= match.players.Count) { wakes[i].enabled = false; continue; }
                var view = arena.scenePlayers[i]; var p = match.players[i]; wakes[i].enabled = false;
                if (view != views[i])
                {
                    views[i] = view; casting[i] = false; clocks[i] = 0;
                    leftWing[i] = view != null ? view.facing.Find("Ground plane/Motion/LeftArm") : null;
                    rightWing[i] = view != null ? view.facing.Find("Ground plane/Motion/RightArm") : null;
                }
                if (!active || view == null || view.kind != AnimalKind.Penguin) continue;
                bool cast = match.freeze > 0 && match.cutin != null && match.cutin.playerId == p.id;
                var feet = ArenaSimulation.World(p.x, p.y);
                if (casting[i] && !cast && match.freeze <= 0)
                {
                    for (int n = 0; n < 14; n++)
                    {
                        float angle = n * Mathf.PI * 2 / 14;
                        Emit(feet + Vector3.up * .5f, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 2.2f, true);
                    }
                    UISound.Cue("ice");
                }
                casting[i] = cast;
                if (match.freeze <= 0 && p.stun <= 0 && p.mode == "charge" && leftWing[i] != null && rightWing[i] != null)
                {
                    float lift = 20 + 45 * Mathf.Clamp01(p.bumpCharge) + Mathf.Sin(match.clock * 16) * 5;
                    leftWing[i].localRotation = Quaternion.Euler(0, 0, -lift); rightWing[i].localRotation = Quaternion.Euler(0, 0, lift);
                }
                bool sliding = p.mode == "slide" && p.stun <= 0;
                wakes[i].enabled = sliding;
                if (sliding)
                {
                    var direction = new Vector3(-p.fx, p.fy, 0);
                    wakes[i].transform.position = feet + direction * .25f;
                    wakes[i].transform.localScale = new Vector3(1.1f, .22f, 1);
                    wakes[i].color = new Color(.65f, .94f, 1, .3f);
                    if (match.freeze <= 0)
                    {
                        clocks[i] -= dt;
                        if (clocks[i] <= 0) { clocks[i] = .07f; Emit(feet + direction * .4f, direction * 1.1f + Vector3.up * .25f, false); }
                    }
                }
            }
            if (active && match.freeze <= 0)
            {
                trailClock -= dt;
                if (trailClock <= 0)
                {
                    trailClock = .055f;
                    foreach (var shot in match.projectiles)
                        Emit(ArenaSimulation.World(shot.x, shot.y), new Vector3(-shot.vx, shot.vy, 0).normalized * .8f, false);
                }
            }
            for (int i = 0; i < shards.Length; i++)
            {
                if (match.freeze <= 0) life[i] = Mathf.Max(0, life[i] - dt);
                var sr = shards[i]; sr.enabled = life[i] > 0; if (!sr.enabled) continue;
                if (match.freeze <= 0) { sr.transform.position += drift[i] * dt; sr.transform.Rotate(0, 0, dt * (i % 2 == 0 ? 180 : -180)); }
                sr.color = new Color(.7f, .96f, 1, Mathf.Min(.8f, life[i] * 3));
            }
        }
        void OnDestroy() { if (crystal != null) Destroy(crystal); if (texture != null) Destroy(texture); }
    }
}
