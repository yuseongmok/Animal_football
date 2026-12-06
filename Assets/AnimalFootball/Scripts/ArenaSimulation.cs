using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimalFootball
{
    public enum AnimalKind { Goat, Penguin, Rabbit, Giraffe, Octopus, Elephant, Turtle, Trex, Monkey, Fox, Cat, Unicorn, Rudolph }

    public static class AnimalInfo
    {
        public static readonly string[] Ids = { "goat", "penguin", "rabbit", "giraffe", "octopus", "elephant", "turtle", "trex", "monkey", "fox", "cat", "unicorn", "rudolph" };
        public static readonly string[] Names = { "염소", "펭귄", "토끼", "기린", "문어", "코끼리", "거북이", "티라노", "원숭이", "여우", "고양이", "유니콘", "루돌프" };
        public static readonly string[] Skills = { "들이받기", "썰매", "대시", "넥슬라이스", "촉수 당기기", "코가손", "숨기", "포식", "투척", "잔상", "사냥", "별회오리", "트리 소환" };
        public static readonly string[] Ultimates = { "사탄화", "황제펭귄슛", "쩜프킥", "회전회오리", "먹물 폭발", "파멸의 일격", "껍질발사", "포효", "바나나발사", "환영의 공", "냥냥펀치", "무지개길", "산타" };
        public static readonly float[] Cooldowns = { 6, 7, 9, 7, 8, 9, 4, 8, 5, 7, 8, 9, 8 };
        public static readonly int[] Costs = { 0, 0, 300, 450, 600, 750, 900, 1050, 1200, 1350, 1500, 1650, 1800 };
        public static int Index(string id) { int i = Array.IndexOf(Ids, id); return Mathf.Max(0, i); }
    }

    [Serializable] public class V2 { public float x, y; public V2() { } public V2(float x, float y) { this.x = x; this.y = y; } }
    [Serializable] public class Cooldowns { public float dash, bump, skill; }
    [Serializable] public class PlayerState
    {
        public string id, animal, name, mode = "", motion = "Idle";
        public int side, charges, motionId, impactId, inputAck;
        public string rideBy;public float sleighAngle;public bool starFired;public string huntTarget;public int catShots;public bool catFinal;public float stealth;public bool bananaFired;public int bananaShots;
        public float surfTime;
        public float springTime,springDuration,springVX,springVY;
        public float shellAway; public bool shellFired;
        public float runSpeed, tumble, knockGuard, bumpCharge, ultGuard, slideTrail;
        public string carriedBy, pulledBy, hookTarget, grabbedBy, grabTarget;
        public float lift, grabX, grabY, leapX, leapY, grabHold, thrownTime, throwX, throwY; public string throwOwner;
        [NonSerialized] public HashSet<string> throwHits=new HashSet<string>(); public bool grabChecked;
        public float hookX, hookY, hookAt, ink; public int inkId; public bool inkFired;
        public bool bumpReleaseQueued, forfeited, glacierSliding;
        public float x, y, vx, vy, fx = 1, fy, energy = 25, modeTime, stun, chain;
        public Cooldowns cd = new Cooldowns();
        public V2 input = new V2(), aim = new V2();
        [NonSerialized] public Dictionary<string, float> hits = new Dictionary<string, float>();
    }
    [Serializable] public class FlightState { public V2 from, to; public float t; public string owner; }
    [Serializable] public class BallState
    {
        public int lastTouch = -1;
        public float x = 700, y = 380, vx, vy, z;
        public string held;
        public FlightState flight;
    }
    [Serializable] public class IceState { public string owner; public float x, y, r = 43, life = 7f; }
    [Serializable] public class ProjectileState
    {
        public float x, y, vx, vy, life = 2.2f, trail;
        public string owner;
        public int side;
        [NonSerialized] public Dictionary<string, float> hits = new Dictionary<string, float>();
    }
    [Serializable] public class EffectState { public int id, side; public string type, color, quality, targetId; public float x, y, life = .55f, angle; }
    [Serializable] public class CutinState { public int id, side; public string animal, name, playerId; }
    [Serializable] public class RankingEntry { public int side, rank, goals, conceded; public string name; public bool forfeited; }
    [Serializable] public class MatchState
    {
        public List<PlayerState> players = new List<PlayerState>();
        public BallState ball = new BallState();
        public int[] score = new int[2];
        public string mode = "duel";
        public string mapId="stadium";
        public float nextJungleWeb=6,nextJungleBanana=3;
        public List<GlacierIceState> glacierIce=new List<GlacierIceState>();
        public float nextSurf=7,nextCrab=4;public List<SurfWaveState> surfWaves=new List<SurfWaveState>();public List<CrabState> crabs=new List<CrabState>();
        public float nextMushroom=4;public List<MushroomState> mushrooms=new List<MushroomState>();
        public float nextIcicle=7;public List<IcicleState> icicles=new List<IcicleState>();
        public List<JungleWebState> jungleWebs=new List<JungleWebState>();
        public List<JunglePeelState> junglePeels=new List<JunglePeelState>();
        public int[] conceded;
        public RankingEntry[] ranking;
        public int goalId, lastScorer = -1, lastGoal = -1, goalToucher = -1;
        public float remaining = 120, freeze, clock, goalDelay, kickoff;
        public string phase = "playing", pending, reason;
        public int winner = -1, eventId;
        public CutinState cutin;
        public List<TreeState> trees=new List<TreeState>();
        public List<StarMeteorState> starMeteors=new List<StarMeteorState>();
        public List<VortexState> vortices=new List<VortexState>();public List<RainbowState> rainbows=new List<RainbowState>();
        public List<CatPawState> catPaws=new List<CatPawState>();
        public List<FoxCloneState> foxClones=new List<FoxCloneState>();public FoxTrickState foxTrick;
        public List<BananaState> bananas=new List<BananaState>();
        public List<ShellState> shells = new List<ShellState>();
        public List<ProjectileState> projectiles = new List<ProjectileState>();
        public List<IceState> ice = new List<IceState>();
        public List<EffectState> effects = new List<EffectState>();
    }

    /// <summary>Pure match rules; no scene objects, coroutines, or Unity physics dependencies.</summary>
    public sealed partial class ArenaSimulation
    {
        public const float Left = 80, Right = 1320, Top = 55, Bottom = 705, BallRadius = 28;
        public const float RabbitRange = 260;
        public static V2 RabbitTarget(PlayerState p, float x, float y)
        {
            var delta = Vector2.ClampMagnitude(new Vector2(Mathf.Clamp(x, Left + 20, Right - 20) - p.x, Mathf.Clamp(y, Top + 20, Bottom - 20) - p.y), RabbitRange);
            return new V2(p.x + delta.x, p.y + delta.y);
        }
        public MatchState State { get; private set; }
        public ArenaSimulation(AnimalKind a, AnimalKind b, float seconds = 120)
        {
            State = new MatchState { remaining = seconds };
            State.players.Add(NewPlayer("local", a, 0, "PLAYER 1"));
            State.players.Add(NewPlayer("opponent", b, 1, "PLAYER 2"));
        }
        static PlayerState NewPlayer(string id, AnimalKind kind, int side, string name)
        {
            return new PlayerState { id = id, animal = AnimalInfo.Ids[(int)kind], name = name, side = side, charges = kind == AnimalKind.Rabbit ? 3 : 0, x = side == 0 ? 530 : 870, y = 380, fx = side == 0 ? 1 : -1 };
        }
        public static Vector3 World(float x, float y) { return new Vector3((x - 700) / 50, (380 - y) / 50, 0); }
        public static V2 Field(Vector3 world) { return new V2(world.x * 50 + 700, 380 - world.y * 50); }
        static Vector2 Unit(float x, float y) { var v = new Vector2(x, y); return v.sqrMagnitude < .001f ? Vector2.right : v.normalized; }
        static float Distance(float ax, float ay, float bx, float by) { return Vector2.Distance(new Vector2(ax, ay), new Vector2(bx, by)); }
        static void Motion(PlayerState p, string motion) { p.motion = motion; p.motionId++; }

        public void Input(int side, Vector2 movement, V2 aim = null)
        {
            if (side < 0 || side >= State.players.Count) return;
            var p = State.players[side];
            movement = Vector2.ClampMagnitude(movement, 1);
            p.input.x = movement.x; p.input.y = movement.y;
            if (aim != null && p.animal != "elephant" && p.mode != "eledive") p.aim = p.animal == "rabbit" ? RabbitTarget(p, aim.x, aim.y) : p.animal == "elephant" ? ElephantTarget(p, aim.x, aim.y) : new V2(Mathf.Clamp(aim.x, Left + 20, Right - 20), Mathf.Clamp(aim.y, Top + 20, Bottom - 20));
        }
        public bool Action(int side, string action)
        {
            var g = State; var p = g.players[side];if(!string.IsNullOrEmpty(p.rideBy))return false;
            if (action == "bump_cancel") { if (p.mode == "charge") { p.mode = ""; p.bumpReleaseQueued = false; p.bumpCharge = 0; } return true; }
            if (action == "bump_release" && p.mode == "charge" && (g.freeze > 0 || p.stun > 0)) { p.bumpReleaseQueued = true; return true; }
            if (g.phase != "playing" || g.freeze > 0 || g.goalDelay > 0 || g.kickoff > 0 || p.stun > 0 || !string.IsNullOrEmpty(p.grabbedBy) || !string.IsNullOrEmpty(p.pulledBy) || !string.IsNullOrEmpty(p.carriedBy)) return false;
            if(action=="skill"&&p.animal=="turtle"&&p.mode=="hide"){p.mode="";p.modeTime=0;p.ultGuard=0;p.vx=p.vy=0;return true;}
            if(p.mode=="mawhold"){if(action=="skill"){SpitTrex(p);return true;}return false;}
            if (p.mode == "eleaim") { if (action != "ult" || p.modeTime > ElephantAimDuration-.3f) return false; ElephantDive(p); return true; }
            if (p.mode == "aim") { if (action != "ult") return false; LaunchRabbit(p); return true; }
            int animal = AnimalInfo.Index(p.animal);
            if (action == "ult")
            {
                if (p.energy < 100 || p.mode != "" || p.shellAway > 0) return false;
                if(animal==9&&(!string.IsNullOrEmpty(g.ball.held)||g.ball.flight!=null||g.ball.z>0))return false;
                if (animal == 2 && (Distance(p.x, p.y, g.ball.x, g.ball.y) > 100 || g.ball.z > 0 || !string.IsNullOrEmpty(g.ball.held))) return false;
                p.ultGuard = .1f; p.vx = p.vy = p.stun = p.tumble = 0;
                if (animal == 0) { p.fx = p.fx < 0 ? -1 : p.fx > 0 ? 1 : p.side % 2 == 1 ? -1 : 1; p.fy = 0; }
                p.energy = 0; g.freeze = .7f; g.pending = p.id;
                g.cutin = new CutinState { id = ++g.eventId, animal = p.animal, name = p.name, side = side, playerId = p.id };
                Motion(p, "Cast"); return true;
            }
            if (action == "bump_start")
            {
                if (p.cd.bump > 0 || p.mode != "") return false;
                p.mode = "charge"; p.modeTime = 3; p.bumpCharge = 0; p.bumpReleaseQueued = false; Motion(p, "Cast"); return true;
            }
            if (action == "bump_release") { if (p.mode != "charge") return false; ReleaseBump(p); return true; }
            if (action == "bump") { if (p.cd.bump > 0 || p.mode != "") return false; p.bumpCharge = 0; ReleaseBump(p); return true; }
            if (p.mode != "" && p.mode != "slide") return false;
            if (action == "dash")
            {
                if (p.cd.dash > 0) return false;
                if (animal == 2) { if (p.charges <= 0) return false; p.charges--; p.cd.dash = p.charges > 0 ? .24f : 9; if (p.charges == 0) p.cd.skill = 9; } else p.cd.dash = 3; p.mode = "dash"; p.modeTime = .19f; Motion(p, "Dash"); return true;
            }
            if (action != "skill" || animal == 2 || p.cd.skill > 0 || p.shellAway > 0) return false;
            if(animal==10&&!StartCatHunt(p))return false;
            Motion(p, "Skill");
            switch (animal)
            {
                case 0: p.mode = "ram"; p.modeTime = .28f; break;
                case 1: p.mode = "slide"; p.modeTime = 1.6f; p.slideTrail = 0; break;
                case 12:CastTree(p);break;
                case 11:p.mode="star_cast";p.modeTime=.36f;p.starFired=false;p.vx=p.vy=0;break;
                case 9: CastAfterimage(p);break;
                case 8: p.mode="banana_throw";p.modeTime=.4f;p.bananaFired=false;p.vx=p.vy=0;break;
                case 7: p.mode="mawrun";p.modeTime=.28f;p.grabTarget=null;p.vx=p.vy=0;break;
                case 6: p.mode="hide";p.modeTime=2;p.ultGuard=2;var slide=new Vector2(p.input.x,p.input.y).normalized;p.vx=slide.x*300;p.vy=slide.y*300;p.hits.Clear();break;
                case 5: p.mode="trunk"; p.modeTime=ElephantGrabDuration;p.grabTarget=null;p.grabChecked=false;p.vx=p.vy=0;break;
                case 4: p.mode = "hook"; p.modeTime = .65f; p.hookTarget = null; p.hookX=p.x; p.hookY=p.y; p.vx=p.vy=0; break;
                case 3: Push(p, p.x + p.fx * 30, p.y + p.fy * 30, 130, 800, null, true); Effect("sweep", p.x, p.y, Mathf.Atan2(p.fy, p.fx)); break;
            }
            p.cd.skill = AnimalInfo.Cooldowns[animal]; return true;
        }
        void ReleaseBump(PlayerState p)
        {
            p.bumpReleaseQueued = false; p.mode = "headbutt"; p.modeTime = .16f;
            p.cd.bump = .65f; p.runSpeed = 0; p.hits.Clear(); Motion(p, "Attack");
            Effect("arc", p.x, p.y, Mathf.Atan2(p.fy, p.fx));
        }
        void Effect(string type, float x, float y, float angle = 0)
        {
            State.effects.Add(new EffectState { id = ++State.eventId, type = type, x = x, y = y, angle = angle });
            if (State.effects.Count > 40) State.effects.RemoveAt(0);
        }
        public static string BumpQuality(PlayerState p, float x, float y)
        {
            Vector2 d = Unit(x - p.x - p.fx * 24, y - p.y - p.fy * 24);
            float alignment = d.x * p.fx + d.y * p.fy;
            if (alignment < .85f) return "glance";
            return p.bumpCharge >= .7f ? "clean" : "light";
        }
        void Contact(PlayerState p, float x, float y)
        {
            Effect("hit", x, y);
            if (p.mode != "headbutt") return;
            var e = State.effects[State.effects.Count - 1]; e.type = "bump_hit";
            e.side = p.side; e.quality = BumpQuality(p, x, y); e.angle = Mathf.Atan2(p.fy, p.fx);
        }
        void Push(PlayerState owner, float x, float y, float radius, float power, Dictionary<string, float> hitTimes = null, bool heavy = false)
        {
            var hits = hitTimes ?? owner.hits;
            foreach (var p in State.players)
            {
                if (p.ultGuard > 0 || !string.IsNullOrEmpty(p.carriedBy) || !string.IsNullOrEmpty(p.pulledBy) || !string.IsNullOrEmpty(p.grabbedBy) || p.knockGuard > 0 || p.id == owner.id || Distance(x, y, p.x, p.y) > radius + 25) continue;
                if (hits.TryGetValue(p.id, out float until) && until > State.clock) continue;
                hits[p.id] = State.clock + (owner.mode == "headbutt" ? .6f : .22f);
                if (owner.mode == "satan") p.carriedBy = owner.id;
                Vector2 d = Unit(p.x - x, p.y - y); p.vx = d.x * power; p.vy = d.y * power; p.stun = Mathf.Max(p.stun, heavy ? .95f : .24f);
                p.runSpeed = 0; if (p.mode != "charge") { p.mode = ""; p.modeTime = 0; }
                if (State.ball.held == p.id) { State.ball.held = null; State.ball.z = 0; State.ball.x = p.x; State.ball.y = p.y; }
                if (heavy) { p.tumble = .55f; p.knockGuard = 1.2f; p.impactId = ++State.eventId; }
                Motion(p, "Hit"); Contact(owner, p.x, p.y);
            }
            var b = State.ball;
            if (b.z > 0 || !string.IsNullOrEmpty(b.held) || Distance(x, y, b.x, b.y) > radius + BallRadius) return;
            if (hits.TryGetValue("ball", out float end) && end > State.clock) return;
            hits["ball"] = State.clock + (owner.mode == "headbutt" ? .6f : .22f);
            Vector2 direction = Unit(b.x - x, b.y - y);
            if (owner.mode == "satan") { direction = Unit(owner.fx, owner.fy); power = 1900; b.x = owner.x + direction.x * 70; b.y = owner.y + direction.y * 70; }
            b.vx = direction.x * power; b.vy = direction.y * power; b.lastTouch = owner.side;
            owner.energy = Mathf.Min(100, owner.energy + 5); Contact(owner, b.x, b.y);
        }
        void Ultimate(PlayerState p)
        {
            p.hits.Clear(); p.stun = p.tumble = p.vx = p.vy = 0; p.ultGuard = new float[] { 2, 2.2f, 2.55f, 2.3f, .9f, ElephantAimDuration+.85f, 4.7f, 1.1f, 1.6f, 1.1f, 2.4f, 1, 4.1f }[AnimalInfo.Index(p.animal)]; Motion(p, "Ultimate");
            switch (AnimalInfo.Index(p.animal))
            {
                case 0: p.mode = "satan"; p.modeTime = 2; p.fx = p.fx < 0 ? -1 : 1; p.fy = 0; break;
                case 1:
                    float angle = Mathf.Atan2(p.fy, p.fx);
                    for (int i = -1; i <= 1; i += 2)
                        State.projectiles.Add(new ProjectileState { x = p.x, y = p.y, vx = Mathf.Cos(angle + i * .16f) * 620, vy = Mathf.Sin(angle + i * .16f) * 620, owner = p.id, side = p.side });
                    Effect("burst", p.x, p.y); break;
                case 2:
                    p.mode = "aim"; p.modeTime = 1.8f; p.aim = RabbitTarget(p, p.x + p.fx * RabbitRange, p.y + p.fy * RabbitRange);
                    State.ball.held = p.id; State.ball.vx = State.ball.vy = 0; State.ball.z = 60;
                    Motion(p, "Aim"); break;
                case 3: p.mode = "spin"; p.modeTime = 2.3f; break;
                case 12:StartSleigh(p);break;
                case 11:p.mode="rainbow_cast";p.modeTime=.6f;p.starFired=false;break;
                case 10: p.mode="cat_punch";p.modeTime=1.85f;p.catShots=0;p.catFinal=false;break;
                case 9: StartFoxTrick(p);break;
                case 8: p.mode="banana_storm";p.modeTime=1.2f;p.bananaShots=0;break;
                case 7: p.mode="roar";p.modeTime=.85f;break;
                case 6: p.mode="shellthrow";p.modeTime=.35f;p.shellFired=false;p.shellAway=4.55f;break;
                case 5: p.mode="eleaim";p.modeTime=ElephantAimDuration;p.lift=0;p.aim=ElephantTarget(p,p.x,p.y);Motion(p,"Aim");break;
                case 4: p.mode="ink"; p.modeTime=.6f; p.inkFired=false; break;
            }
        }
        void LaunchRabbit(PlayerState p)
        {
            p.ultGuard = .75f;
            p.aim = RabbitTarget(p, p.aim.x, p.aim.y);
            p.mode = ""; p.modeTime = 0; Motion(p, "Kick"); State.ball.held = null; State.ball.lastTouch = p.side;
            State.ball.flight = new FlightState { from = new V2(State.ball.x, State.ball.y), to = new V2(p.aim.x, p.aim.y), owner = p.id };
        }
        public void Tick(float dt)
        {
            var g = State; if (g.phase != "playing") return; dt = Mathf.Clamp(dt, 0, .05f);
            if (g.freeze > 0)
            {
                g.freeze = Mathf.Max(0, g.freeze - dt);
                if (g.freeze == 0) { var p = g.players.Find(v => v.id == g.pending); if (p != null) Ultimate(p); g.pending = null; }
                return;
            }
            if (g.goalDelay > 0) { g.goalDelay -= dt; if (g.goalDelay <= 0) { ResetPositions(); g.kickoff = 3; } return; }
            if (g.kickoff > 0) { g.kickoff = Mathf.Max(0, g.kickoff - dt); return; }
            g.clock += dt; g.remaining = Mathf.Max(0, g.remaining - dt);
            if (g.remaining == 0) { ReleaseRiders();g.phase = "finished"; g.winner = g.score[0] == g.score[1] ? -1 : g.score[0] > g.score[1] ? 0 : 1; return; }
            UpdateBeach(dt);UpdateMushroom(dt);UpdateJungle(dt);UpdateGlacier(dt);CaptureTreePositions();foreach (var p in g.players) UpdatePlayer(p, dt);
            UpdateOctopus(dt);
            UpdateThrownPlayers(dt);
            UpdateElephants(dt);
            UpdateRudolph(dt);UpdateTurtles(dt);UpdateTrexes(dt);UpdateMonkeys(dt);UpdateFoxes(dt);UpdateCats(dt);UpdateUnicorns(dt);
            SyncCarried();
            if (g.players.Count == 2)
            {
                var a = g.players[0]; var p = g.players[1]; float dist = Distance(a.x, a.y, p.x, p.y);
                if (dist < 48 && string.IsNullOrEmpty(a.carriedBy) && string.IsNullOrEmpty(p.carriedBy) && string.IsNullOrEmpty(a.pulledBy) && string.IsNullOrEmpty(p.pulledBy) && string.IsNullOrEmpty(a.grabbedBy) && string.IsNullOrEmpty(p.grabbedBy) && a.thrownTime <= 0 && p.thrownTime <= 0 && a.ultGuard <= 0 && p.ultGuard <= 0) { var n = Unit(p.x - a.x, p.y - a.y); float push = (48 - dist) / 2; a.x -= n.x * push; a.y -= n.y * push; p.x += n.x * push; p.y += n.y * push; }
            }
            foreach (var s in g.projectiles)
            {
                s.x += s.vx * dt; s.y += s.vy * dt; s.life -= dt; s.trail -= dt;
                if (s.trail <= 0) { g.ice.Add(new IceState { x = s.x, y = s.y, owner = s.owner }); s.trail = .12f; }
                var owner = g.players.Find(p => p.id == s.owner); if (owner != null) Push(owner, s.x, s.y, 35, 900, s.hits, true);
                if (s.x < Left || s.x > Right || s.y < Top || s.y > Bottom) s.life = 0;
            }
            g.projectiles.RemoveAll(s => s.life <= 0);
            foreach (var i in g.ice) i.life -= dt;
            g.ice.RemoveAll(i => i.life <= 0); if (g.ice.Count > 90) g.ice.RemoveRange(0, g.ice.Count - 90);
            UpdateBall(dt);TreeObstacles();foreach(var p in g.players){p.x=Mathf.Clamp(p.x,Left+24,Right-24);p.y=Mathf.Clamp(p.y,Top+24,Bottom-24);}
            JungleContacts();MushroomContacts();BeachContacts();foreach (var e in g.effects) e.life -= dt; g.effects.RemoveAll(e => e.life <= 0);
        }
        void UpdatePlayer(PlayerState p, float dt)
        {
            p.cd.dash = Mathf.Max(0, p.cd.dash - dt); p.cd.bump = Mathf.Max(0, p.cd.bump - dt); p.cd.skill = Mathf.Max(0, p.cd.skill - dt*(OnRainbow(State,p)?1.5f:1));
            p.stun = Mathf.Max(0, p.stun - dt); p.tumble = Mathf.Max(0, p.tumble - dt); p.knockGuard = Mathf.Max(0, p.knockGuard - dt); p.energy = Mathf.Min(100, p.energy + dt * 3.4f); p.ultGuard = Mathf.Max(0, p.ultGuard - dt);
            if (p.animal == "rabbit" && p.charges == 0 && p.cd.skill <= 0) { p.charges = 3; p.cd.dash = 0; }
            p.ink=Mathf.Max(0,p.ink-dt);
            if (!string.IsNullOrEmpty(p.rideBy)||p.mode=="sleigh"||!string.IsNullOrEmpty(p.carriedBy) || !string.IsNullOrEmpty(p.pulledBy) || !string.IsNullOrEmpty(p.grabbedBy)) return;
            if ((p.input.x != 0 || p.input.y != 0) && p.mode != "satan" && p.mode != "ram" && p.mode != "headbutt" && p.mode != "hook" && p.mode != "ink" && p.mode != "hide" && p.mode != "shellthrow" && p.mode != "mawrun" && p.mode != "mawhold" && p.mode != "mawspit" && p.mode != "roar" && p.mode != "banana_throw" && p.mode != "banana_storm" && p.mode != "tree_cast" && p.mode != "star_cast" && p.mode != "rainbow_cast" && p.mode != "cat_hunt" && p.mode != "cat_recover" && p.mode != "trunk" && p.mode != "eleaim" && p.mode != "eledive" && p.mode != "elerecover") { var n = Unit(p.input.x, p.input.y); p.fx = n.x; p.fy = n.y; }
            bool icy = State.ice.Exists(i => Distance(i.x, i.y, p.x, p.y) < i.r);
            bool ownIce = p.animal == "penguin" && State.ice.Exists(i => i.owner == p.id && Distance(i.x, i.y, p.x, p.y) < i.r);
            float damping = Mathf.Exp(-(p.thrownTime > 0 ? .65f : p.tumble > 0 ? 3.2f : icy && !ownIce ? 1.3f : OnGlacier(State,p.x,p.y) ? .35f : 9) * dt); p.vx *= damping; p.vy *= damping;
            bool running = p.stun <= 0 && (p.mode == "" || p.mode == "charge") && (p.input.x != 0 || p.input.y != 0);
            p.runSpeed = running ? Mathf.Min(340, Mathf.Max(220, p.runSpeed) + 240 * dt) : 0;
            float speed = p.stun > 0 ? 0 : p.runSpeed, mx = p.input.x, my = p.input.y;
            if (p.mode == "charge" && p.bumpReleaseQueued && p.stun <= 0) ReleaseBump(p);
            switch (p.mode)
            {
                case "charge": p.bumpCharge = Mathf.Min(1, p.bumpCharge + dt); break;
                case "mawrun": case "mawhold": case "mawspit": case "roar": case "banana_throw": case "banana_storm": case "tree_cast": case "star_cast": case "rainbow_cast": case "cat_hunt": case "cat_recover": case "hide": case "shellthrow": case "trunk": case "eleaim": case "eledive": case "elerecover": case "hook": case "ink": case "headbutt": speed = 0; mx = my = 0; break;
                case "cat_punch": speed=40;p.vx=p.vy=0;var catMove=Vector2.ClampMagnitude(new Vector2(mx,my),1);mx=catMove.x;my=catMove.y;break;
                case "dash": speed = 730; mx = p.fx; my = p.fy; break;
                case "ram": speed = 850; mx = p.fx; my = p.fy; break;
                case "satan": speed = 1450; mx = p.fx; my = p.fy; break;
                case "slide": speed = 460; mx = p.fx; my = p.fy; break;
                case "spin": speed = 330; mx = p.fx; my = p.fy; break;
                case "aim": speed = 0; State.ball.x = p.x; State.ball.y = p.y - 25; State.ball.z = 60; break;
            }
            if (icy && !ownIce && (p.mode == "" || p.mode == "charge") && p.stun <= 0) { p.vx += mx * 240 * dt; p.vy += my * 240 * dt; speed = 30; }
            if (ownIce && (p.mode == "" || p.mode == "charge" || p.mode == "slide")) speed *= 1.35f;
            if(OnRainbow(State,p))speed*=1.25f;
            float web=p.ultGuard>0?1:WebMultiplier(State,p.x,p.y);speed*=web;if(web<1){p.vx*=Mathf.Exp(-3.5f*dt);p.vy*=Mathf.Exp(-3.5f*dt);}
            if (p.stun > 0) { speed = 0; mx = my = 0; }
            if(!icy||ownIce)speed=GlacierMove(p,mx,my,speed,dt);else p.glacierSliding=false;
            if(p.springTime>0&&(string.IsNullOrEmpty(p.mode)||p.mode=="charge"))speed=0;
            if(p.surfTime>0&&(string.IsNullOrEmpty(p.mode)||p.mode=="charge"))speed*=.45f;
            p.x += (mx * speed + p.vx) * dt; p.y += (my * speed + p.vy) * dt;
            bool wall = p.x < Left + 24 || p.x > Right - 24 || p.y < Top + 24 || p.y > Bottom - 24;
            p.x = Mathf.Clamp(p.x, Left + 24, Right - 24); p.y = Mathf.Clamp(p.y, Top + 24, Bottom - 24);
            if (p.mode == "headbutt") Push(p, p.x + p.fx * 24, p.y + p.fy * 24, 48, (400 + 650 * p.bumpCharge)*(OnRainbow(State,p)?1.2f:1));
            if (p.mode == "ram" || p.mode == "satan" || p.mode == "spin") Push(p, p.x, p.y, p.mode == "spin" ? 100 : 40, p.mode == "satan" ? 1250 : 800, null, p.mode == "ram" || p.mode == "satan" || p.mode == "spin");
            if (p.mode == "slide") { p.slideTrail -= dt; if (p.slideTrail <= 0) { State.ice.Add(new IceState { x = p.x, y = p.y, owner = p.id }); p.slideTrail = .1f; } }
            if (p.mode != "" && p.mode != "charge" && p.mode != "hook" && p.mode != "ink" && p.mode != "hide" && p.mode != "shellthrow" && p.mode != "mawrun" && p.mode != "mawhold" && p.mode != "mawspit" && p.mode != "roar" && p.mode != "banana_throw" && p.mode != "banana_storm" && p.mode != "tree_cast" && p.mode != "star_cast" && p.mode != "rainbow_cast" && p.mode != "cat_hunt" && p.mode != "cat_recover" && p.mode != "cat_punch" && p.mode != "trunk" && p.mode != "eleaim" && p.mode != "eledive" && p.mode != "elerecover")
            {
                p.modeTime -= dt;
                if (p.modeTime <= 0 || (wall && p.mode == "satan")) { if (p.mode == "aim") LaunchRabbit(p); else p.mode = ""; }
            }
        }
        void SyncCarried()
        {
            foreach(var p in State.players)
            {
                if(string.IsNullOrEmpty(p.carriedBy)) continue;
                var owner=State.players.Find(q=>q.id==p.carriedBy&&!q.forfeited);
                if(owner!=null){p.x=Mathf.Clamp(owner.x+owner.fx*52,Left+24,Right-24);p.y=owner.y;p.vx=p.vy=p.runSpeed=0;}
                if(owner==null||owner.mode!="satan"){p.carriedBy=null;p.stun=.6f;p.tumble=.55f;p.knockGuard=1.2f;p.impactId=++State.eventId;}
                else{p.stun=.1f;p.tumble=0;}
            }
        }
        void UpdateBall(float dt)
        {
            var g = State; var b = g.ball;
            if (b.flight != null)
            {
                var f = b.flight; f.t += dt; float t = Mathf.Clamp01(f.t / .75f);
                b.x = Mathf.Lerp(f.from.x, f.to.x, t); b.y = Mathf.Lerp(f.from.y, f.to.y, t); b.z = Mathf.Sin(t * Mathf.PI) * 170 + 20 * (1 - t);
                if (t >= 1) { var p = g.players.Find(q => q.id == f.owner); b.flight = null; b.z = 0; b.vx = p != null && p.side == 1 ? -950 : 950; b.vy = 0; if (p != null) Push(p, b.x, b.y, 95, 750, null, true); Effect("burst", b.x, b.y); }
                return;
            }
            if (!string.IsNullOrEmpty(b.held)) return;
            if(b.z<=0&&WebMultiplier(g,b.x,b.y)<1){b.vx*=Mathf.Exp(-3.5f*dt);b.vy*=Mathf.Exp(-3.5f*dt);}
            b.x += b.vx * dt; b.y += b.vy * dt; b.vx *= Mathf.Exp(-(OnGlacier(g,b.x,b.y)?.1f:.65f) * dt); b.vy *= Mathf.Exp(-(OnGlacier(g,b.x,b.y)?.1f:.65f) * dt);TreeObstacles();
            if (b.y < Top + BallRadius || b.y > Bottom - BallRadius) { b.y = Mathf.Clamp(b.y, Top + BallRadius, Bottom - BallRadius); b.vy = b.y <= Top + BallRadius ? Mathf.Abs(b.vy) * .9f : -Mathf.Abs(b.vy) * .9f; }
            if (b.x < Left + BallRadius || b.x > Right - BallRadius)
            {
                if (b.y > 280 + BallRadius && b.y < 480 - BallRadius) { int side = b.x < 700 ? 1 : 0; g.score[side]++; g.goalToucher=b.lastTouch; g.lastScorer=side; g.lastGoal=1-side; g.goalId++; ReleaseRiders();g.goalDelay = 1.6f; Effect("goal", b.x, b.y); return; }
                b.x = Mathf.Clamp(b.x, Left + BallRadius, Right - BallRadius); b.vx = b.x <= Left + BallRadius ? Mathf.Abs(b.vx) * .9f : -Mathf.Abs(b.vx) * .9f;
            }
            foreach (var p in g.players)
            {
                if (!string.IsNullOrEmpty(p.rideBy)||p.mode=="sleigh"||!string.IsNullOrEmpty(p.carriedBy) || !string.IsNullOrEmpty(p.pulledBy) || !string.IsNullOrEmpty(p.grabbedBy) || p.mode == "hide" || ElephantAir(p) || p.thrownTime > 0 || Distance(b.x, b.y, p.x, p.y) >= 24 + BallRadius) continue;
                var n = Unit(b.x - p.x, b.y - p.y); b.x = p.x + n.x * (24 + BallRadius); b.y = p.y + n.y * (24 + BallRadius);
                float speed = Mathf.Max(180, new Vector2(b.vx, b.vy).magnitude * .75f); b.vx = n.x * speed + p.input.x * 140; b.vy = n.y * speed + p.input.y * 140;
                b.lastTouch=p.side;
                float bx = b.x, by = b.y;
                b.y = Mathf.Clamp(b.y, Top + BallRadius, Bottom - BallRadius);
                if (!(b.y > 280 + BallRadius && b.y < 480 - BallRadius)) b.x = Mathf.Clamp(b.x, Left + BallRadius, Right - BallRadius);
                if (bx != b.x) b.vx = b.x <= Left + BallRadius ? Mathf.Abs(b.vx) * .9f : -Mathf.Abs(b.vx) * .9f;
                if (by != b.y) b.vy = b.y <= Top + BallRadius ? Mathf.Abs(b.vy) * .9f : -Mathf.Abs(b.vy) * .9f;
                if ((bx != b.x || by != b.y) && p.ultGuard <= 0) { p.x = Mathf.Clamp(b.x - n.x * (24 + BallRadius), Left + 24, Right - 24); p.y = Mathf.Clamp(b.y - n.y * (24 + BallRadius), Top + 24, Bottom - 24); }
            }
        }
        void ResetPositions()
        {
            ResetJungle(State);ResetGlacier(State);ResetMushroom(State);ResetBeach(State);ReleaseRiders();State.trees.Clear();
            foreach (var p in State.players) { p.x = p.side == 0 ? 530 : 870; p.y = 380; p.vx = p.vy = 0; p.mode = ""; p.stun = p.tumble = p.knockGuard = p.runSpeed = p.bumpCharge = 0; p.bumpReleaseQueued = false; p.ultGuard = 0; p.carriedBy = null; p.pulledBy=null; p.hookTarget=null; p.grabbedBy=p.grabTarget=null;p.lift=p.shellAway=0;p.shellFired=false;p.bananaFired=false;p.bananaShots=0;p.stealth=0;p.huntTarget=null;p.catShots=0;p.catFinal=false;p.grabHold=p.thrownTime=0;p.throwOwner=null;p.throwHits.Clear(); p.ink=0; p.slideTrail = 0; p.input = new V2(); Motion(p, "Idle"); }
            State.ball = new BallState(); State.ice.Clear(); State.projectiles.Clear(); State.shells.Clear();State.bananas.Clear();State.foxClones.Clear();State.foxTrick=null;State.catPaws.Clear();State.vortices.Clear();State.starMeteors.Clear();State.rainbows.Clear();
        }
        public void Bot(int side)
        {
            var p = State.players[side]; var b = State.ball; float goal = side == 0 ? Right : Left;
            Vector2 direction = Unit(Mathf.Clamp(b.x + (side == 0 ? -48 : 48), Left + 30, Right - 30) - p.x, b.y - p.y);
            Input(side, direction);
            float distance = Distance(p.x, p.y, b.x, b.y);
            if (distance < 80) { var face = Unit(goal - p.x, 380 - p.y); p.fx = face.x; p.fy = face.y; Action(side, "bump"); }
            else if (distance > 330) Action(side, "dash");
            if (p.energy >= 100 && distance < 150) Action(side, "ult");
            if (p.mode == "aim") p.aim = RabbitTarget(p, goal + (side == 0 ? -45 : 45), 380);
        }
    }
}

