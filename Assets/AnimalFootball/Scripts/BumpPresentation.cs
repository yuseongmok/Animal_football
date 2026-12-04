using UnityEngine;

namespace AnimalFootball
{
    // Presentation only: circles use the same offset/radius as the authoritative hit test.
    [DefaultExecutionOrder(100)]
    public sealed class BumpPresentation : MonoBehaviour
    {
        ArenaController arena;
        ArenaFeel feel;
        readonly LineRenderer[] ranges = new LineRenderer[4], directions = new LineRenderer[4];
        readonly float[] previousCooldown = new float[4], attack = new float[4];
        int eventId;
        float clock;
        void Awake()
        {
            arena = GetComponent<ArenaController>(); feel = GetComponent<ArenaFeel>();
            for (int i = 0; i < 4; i++) { ranges[i] = Line("Headbutt contact area", 65, true); directions[i] = Line("Headbutt forward strike", 2, false); }
        }
        LineRenderer Line(string name, int count, bool loop)
        {
            var go = new GameObject(name); go.transform.SetParent(arena.effectsRoot);
            var line = go.AddComponent<LineRenderer>(); line.sharedMaterial = arena.spriteMaterial;
            line.useWorldSpace = true; line.positionCount = count; line.loop = loop;
            line.startWidth = line.endWidth = .035f; line.sortingOrder = 85; line.enabled = false;
            return line;
        }
        public static Color HitColor(string quality) => quality == "clean" ? new Color(1, .8f, .12f) : quality == "glance" ? new Color(.35f, .85f, 1) : new Color(.9f, .95f, 1);
        void LateUpdate()
        {
            var m = arena.Match; if (m == null) return;
            bool playing = arena.InMatch && m.phase == "playing" && m.goalDelay <= 0;
            if (!playing || m.clock < clock) { eventId = m.eventId; System.Array.Clear(attack, 0, 4); }
            clock = m.clock;
            for (int i = 0; i < 4; i++)
            {
                if (i >= m.players.Count) { ranges[i].enabled = directions[i].enabled = false; continue; }
                var p = m.players[i];
                if (playing && p.cd.bump > previousCooldown[i] + .25f) attack[i] = .28f;
                previousCooldown[i] = p.cd.bump;
                if (m.freeze <= 0) attack[i] = Mathf.Max(0, attack[i] - Time.unscaledDeltaTime);
                bool visible = playing && !FoxView.Hidden(m,p,arena.LocalSide) && !p.forfeited && (p.mode == "charge" || p.mode == "headbutt" || attack[i] > 0);
                ranges[i].enabled = directions[i].enabled = visible;
                if (!visible) continue;
                Vector3 origin = arena.scenePlayers[i] != null ? arena.scenePlayers[i].transform.position : ArenaSimulation.World(p.x, p.y);
                Vector3 forward = new Vector3(p.fx, -p.fy, 0);
                Vector3 center = origin + forward * (24f / 50);
                Color color = p.stun > 0 ? new Color(.6f, .6f, .6f, .4f) : p.bumpCharge >= .7f ? HitColor("clean") : HitColor("glance");
                color.a = attack[i] > 0 ? .95f : i == arena.LocalSide ? .65f : .3f;
                ranges[i].startColor = ranges[i].endColor = color;
                directions[i].startColor = directions[i].endColor = color;
                for (int j = 0; j < 65; j++) { float a = j * Mathf.PI * 2 / 65; ranges[i].SetPosition(j, center + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (48f / 50)); }
                float stroke = attack[i] > 0 ? Mathf.Sin((1 - attack[i] / .28f) * Mathf.PI) : .5f;
                directions[i].SetPosition(0, origin + forward * .22f);
                directions[i].SetPosition(1, center + forward * (.4f + stroke * .56f));
                directions[i].startWidth = attack[i] > 0 ? .16f : .045f; directions[i].endWidth = .02f;
                // Only the visual rig recoils. The player and its collision shape remain stationary.
                var view = arena.scenePlayers[i];
                if (view != null && attack[i] > 0 && p.stun <= 0 && m.freeze <= 0)
                {
                    view.facing.localPosition += forward * (stroke * .18f);
                    view.facing.localRotation *= Quaternion.Euler(0, 0, -stroke * 12 * (p.fx < 0 ? -1 : 1));
                }
            }
            foreach (var e in m.effects)
            {
                if (e.id <= eventId) continue;
                eventId = e.id;
                if (!playing || e.type != "bump_hit") continue;
                UISound.Cue("bump_" + e.quality);
                if (e.side == arena.LocalSide)
                    feel.Impact(true, e.quality == "clean" ? .10f : e.quality == "glance" ? .025f : .015f, e.quality == "clean" ? 65 : e.quality == "glance" ? 18 : 10);
            }
        }
    }
}
