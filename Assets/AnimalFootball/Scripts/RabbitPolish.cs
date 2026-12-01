using UnityEngine;

namespace AnimalFootball
{
    public sealed class RabbitPolish : MonoBehaviour
    {
        ArenaController arena;
        readonly LineRenderer[] ranges = new LineRenderer[4];
        readonly SpriteRenderer[] trails = new SpriteRenderer[24];
        readonly float[] lives = new float[24], emit = new float[4];
        SpriteRenderer landing;
        float landingLife, previousClock;
        int cursor;
        V2 flightTarget;
        void Awake()
        {
            arena = GetComponent<ArenaController>();
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Rabbit aim range"); go.transform.SetParent(arena.effectsRoot, false);
                var line = go.AddComponent<LineRenderer>(); line.sharedMaterial = arena.spriteMaterial;
                line.useWorldSpace = false; line.loop = true; line.positionCount = 64; line.startWidth = line.endWidth = .035f;
                line.startColor = line.endColor = new Color(1, .55f, .78f, .5f); line.sortingOrder = 45; line.enabled = false;
                for (int n = 0; n < 64; n++) { float angle = n * Mathf.PI * 2 / 64; line.SetPosition(n, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * (ArenaSimulation.RabbitRange / 50)); }
                ranges[i] = line;
            }
            for (int i = 0; i < trails.Length; i++) trails[i] = Make("Rabbit dash streak", arena.circleSprite, 50);
            landing = Make("Rabbit landing wave", arena.ringSprite, 1450);
        }
        SpriteRenderer Make(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(arena.effectsRoot, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sharedMaterial = arena.spriteMaterial; sr.sortingOrder = order; sr.enabled = false; return sr;
        }
        void LateUpdate()
        {
            var m = arena.Match; if (m == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            bool active = arena.InMatch && m.phase == "playing" && m.goalDelay <= 0;
            if (!active || m.clock < previousClock) { System.Array.Clear(lives, 0, lives.Length); flightTarget = null; landingLife = 0; emit[0] = emit[1] = 0; }
            previousClock = m.clock;
            for (int i = 0; i < 4; i++)
            {
                if (i >= m.players.Count) { ranges[i].enabled = false; continue; }
                var p = m.players[i]; bool rabbit = p.animal == "rabbit";
                ranges[i].enabled = active && rabbit && p.mode == "aim";
                ranges[i].transform.position = ArenaSimulation.World(p.x, p.y);
                if (!active || !rabbit || m.freeze > 0 || p.stun > 0) continue;
                emit[i] -= dt;
                if (p.mode == "dash" && emit[i] <= 0)
                {
                    emit[i] = .04f; int slot = cursor++ % trails.Length;
                    var trail = trails[slot]; trail.transform.position = ArenaSimulation.World(p.x - p.fx * 15, p.y - p.fy * 15);
                    trail.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-p.fy, p.fx) * Mathf.Rad2Deg);
                    trail.transform.localScale = new Vector3(.55f, .07f, 1); lives[slot] = .22f;
                }
            }
            if (active)
            {
                if (m.ball.flight != null) flightTarget = m.ball.flight.to;
                else if (flightTarget != null)
                {
                    landing.transform.position = ArenaSimulation.World(flightTarget.x, flightTarget.y); flightTarget = null; landingLife = .45f;
                    UISound.Cue("rabbit_land");
                }
            }
            for (int i = 0; i < trails.Length; i++)
            {
                if (m.freeze <= 0) lives[i] = Mathf.Max(0, lives[i] - dt);
                trails[i].enabled = lives[i] > 0; trails[i].color = new Color(1, .75f, .88f, lives[i] * 2.5f);
            }
            if (m.freeze <= 0) landingLife = Mathf.Max(0, landingLife - dt);
            landing.enabled = landingLife > 0;
            landing.transform.localScale = Vector3.one * (.4f + (1 - landingLife / .45f) * 2.1f);
            landing.color = new Color(1, .65f, .82f, landingLife * 1.7f);
        }
    }
}
