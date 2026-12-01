using UnityEngine;

namespace AnimalFootball
{
    // Fixed pools and cached bones; presentation never modifies simulation state.
    public sealed class GoatPolish : MonoBehaviour
    {
        ArenaController arena;
        readonly AnimalView[] views = new AnimalView[4];
        readonly Transform[] heads = new Transform[4], bodies = new Transform[4], paws = new Transform[4];
        readonly SpriteRenderer[][] parts = new SpriteRenderer[4][];
        readonly SpriteRenderer[] eyes = new SpriteRenderer[8], particles = new SpriteRenderer[40], echoes = new SpriteRenderer[8];
        readonly Vector3[] velocity = new Vector3[40];
        readonly float[] life = new float[40], duration = new float[40], size = new float[40], echoLife = new float[8];
        readonly float[] spawn = new float[4], previousStun = new float[4], flash = new float[4];
        readonly string[] previousMode = new string[4];
        int particleCursor, echoCursor;
        float previousClock;
        void Awake()
        {
            arena = GetComponent<ArenaController>();
            for (int i = 0; i < particles.Length; i++) particles[i] = Make("Goat ground dust", arena.circleSprite, 35);
            for (int i = 0; i < echoes.Length; i++) echoes[i] = Make("Satan head echo", null, 90);
            for (int i = 0; i < eyes.Length; i++) eyes[i] = Make("Satan red eye", arena.circleSprite, 6);
        }
        SpriteRenderer Make(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(arena.effectsRoot, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sharedMaterial = arena.spriteMaterial;
            sr.sortingOrder = order; sr.enabled = false; return sr;
        }
        void Bind(int i, AnimalView view)
        {
            views[i] = view; heads[i] = bodies[i] = paws[i] = null;
            parts[i] = null; flash[i] = spawn[i] = previousStun[i] = 0; previousMode[i] = "";
            if (view == null || view.kind != AnimalKind.Goat) return;
            heads[i] = view.facing.Find("Motion/Head"); bodies[i] = view.facing.Find("Motion/Body"); paws[i] = view.facing.Find("Motion/BackLeg");
            parts[i] = view.facing.GetComponentsInChildren<SpriteRenderer>();
        }
        void Dust(Vector3 position, Vector3 direction, bool strong)
        {
            int slot = particleCursor++ % particles.Length;
            particles[slot].transform.position = position;
            velocity[slot] = direction + new Vector3((slot % 5 - 2) * .18f, .2f, 0);
            life[slot] = duration[slot] = strong ? .42f : .24f; size[slot] = strong ? .18f : .07f;
        }
        void LateUpdate()
        {
            var match = arena.Match; if (match == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f);
            bool playing = arena.InMatch && match.phase == "playing" && match.goalDelay <= 0;
            if (!playing || match.clock < previousClock)
            {
                System.Array.Clear(life, 0, life.Length); System.Array.Clear(echoLife, 0, echoLife.Length);
                for (int i = 0; i < 4; i++) { spawn[i] = flash[i] = 0; previousMode[i] = ""; previousStun[i] = 0; }
            }
            previousClock = match.clock;
            for (int i = 0; i < 4; i++)
            {
                if (i >= match.players.Count) { eyes[i * 2].enabled = eyes[i * 2 + 1].enabled = false; continue; }
                var view = arena.scenePlayers[i];
                if (views[i] != view) Bind(i, view);
                eyes[i * 2].enabled = eyes[i * 2 + 1].enabled = false;
                if (view == null || view.kind != AnimalKind.Goat || heads[i] == null) continue;
                var p = match.players[i];
                bool satan = playing && (p.mode == "satan" || (match.freeze > 0 && match.cutin != null && match.cutin.playerId == p.id));
                if (playing && p.stun > previousStun[i] + .05f) flash[i] = .12f;
                flash[i] = Mathf.Max(0, flash[i] - dt);
                foreach (var sr in parts[i]) sr.color = flash[i] > 0 ? new Color(1, .58f, .48f) : Color.white;
                if (playing && p.mode == "charge" && p.stun <= 0 && match.freeze <= 0)
                {
                    float strength = Mathf.Clamp01(p.bumpCharge), paw = Mathf.Sin(match.clock * 22);
                    heads[i].localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-8, -32, strength));
                    bodies[i].localScale = new Vector3(1 + strength * .06f, 1 - strength * .10f, 1);
                    paws[i].localRotation = Quaternion.Euler(0, 0, paw * 26 * strength);
                }
                for (int j = 0; j < 2; j++)
                {
                    var eye = eyes[i * 2 + j]; eye.enabled = satan;
                    if (!satan) continue;
                    eye.transform.position = heads[i].TransformPoint(new Vector3(j == 0 ? -.002f : .335f, j == 0 ? .32f : .335f, 0));
                    eye.transform.localScale = Vector3.one * .065f;
                    eye.color = new Color(1, .08f, .12f, .9f);
                    eye.sortingOrder = view.sortingGroup.sortingOrder + 1;
                }
                if (playing && match.freeze <= 0 && p.stun <= 0)
                {
                    var direction = new Vector3(-p.fx, p.fy, 0);
                    var feet = ArenaSimulation.World(p.x, p.y) + Vector3.down * .1f;
                    bool rushing = p.mode == "satan" || p.mode == "ram";
                    spawn[i] -= dt;
                    if ((rushing || p.mode == "charge") && spawn[i] <= 0)
                    {
                        spawn[i] = rushing ? .055f : .15f;
                        Dust(feet + direction * .35f, direction * (rushing ? 1.3f : .5f), rushing);
                        if (p.mode == "satan")
                        {
                            int slot = echoCursor++ % echoes.Length; var echo = echoes[slot];
                            echo.sprite = heads[i].GetComponent<SpriteRenderer>().sprite;
                            echo.transform.SetPositionAndRotation(heads[i].position, heads[i].rotation);
                            echo.transform.localScale = heads[i].lossyScale;
                            echo.sortingOrder = view.sortingGroup.sortingOrder - 1; echoLife[slot] = .18f;
                        }
                    }
                    if (p.mode == "headbutt" && previousMode[i] != "headbutt")
                        for (int n = 0; n < (p.bumpCharge > .8f ? 6 : 2); n++) Dust(feet, new Vector3((n % 3 - 1) * 1.4f, (n / 3 - .5f) * .5f, 0), p.bumpCharge > .8f);
                }
                previousStun[i] = p.stun; previousMode[i] = p.mode;
            }
            for (int i = 0; i < particles.Length; i++)
            {
                if (match.freeze <= 0) life[i] = Mathf.Max(0, life[i] - dt);
                var sr = particles[i]; sr.enabled = life[i] > 0; if (!sr.enabled) continue;
                if (match.freeze <= 0) sr.transform.position += velocity[i] * dt;
                sr.transform.localScale = Vector3.one * (size[i] + (duration[i] - life[i]) * .4f);
                sr.color = new Color(.77f, .62f, .37f, life[i] / duration[i] * .55f);
            }
            for (int i = 0; i < echoes.Length; i++)
            {
                if (match.freeze <= 0) echoLife[i] = Mathf.Max(0, echoLife[i] - dt);
                echoes[i].enabled = echoLife[i] > 0; echoes[i].color = new Color(1, .18f, .32f, echoLife[i] * 1.4f);
            }
        }
    }
}
