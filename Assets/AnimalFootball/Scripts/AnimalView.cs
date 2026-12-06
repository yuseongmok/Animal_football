using UnityEngine;
using UnityEngine.Rendering;

namespace AnimalFootball
{
    public sealed class AnimalView : MonoBehaviour
    {
        public AnimalKind kind; ArenaController visibilityArena;
        public Transform facing;
        public SpriteRenderer groundPose, transitionPose;
        SpriteRenderer[] standingParts;
        float groundAngle, entryClock, exitClock;
        bool wasGroundActive, recovering;
        public float GroundWeight { get; private set; }
        public float TransitionWeight { get; private set; }
        public float StandingWeight { get; private set; } = 1;
        public void PresentGroundPose(PlayerState p, MatchState match, float dt)
        {
            if (groundPose == null || transitionPose == null) return;
            if (standingParts == null) standingParts = facing.GetComponentsInChildren<SpriteRenderer>(true);
            bool active = (kind == AnimalKind.Penguin && p.mode == "slide") || (kind == AnimalKind.Giraffe && p.mode == "spin");
            bool interrupted = match.phase != "playing" || match.goalDelay > 0 || p.stun > 0 || (!active && !string.IsNullOrEmpty(p.mode));
            dt = match.freeze > 0 ? 0 : Mathf.Max(0, dt);
            if (interrupted) { active = recovering = wasGroundActive = false; entryClock = exitClock = 0; }
            if (active && !wasGroundActive)
            { entryClock = 0; recovering = false; groundAngle = p.fx < 0 ? 180 : 0; }
            if (!active && wasGroundActive)
            {
                recovering = true; exitClock = 0;
                // Restore upright rig while the dedicated recovery art remains visible.
                if (animator != null && animator.enabled) Play("Idle", 0);
            }
            float prone = 0, transition = 0, standing = 1;
            if (active)
            {
                entryClock += dt;
                standing = 1 - Mathf.Clamp01(entryClock / .07f);
                prone = Mathf.Clamp01((entryClock - .10f) / .12f);
                transition = 1 - standing - prone;
                if (kind == AnimalKind.Giraffe) groundAngle += dt * 650 * Mathf.SmoothStep(0, 1, entryClock / .25f);
            }
            else if (recovering)
            {
                exitClock += dt;
                float lift = Mathf.Clamp01((exitClock - .10f) / .12f);
                standing = Mathf.Clamp01((exitClock - .22f) / .10f);
                prone = 1 - lift; transition = lift * (1 - standing);
                if (kind == AnimalKind.Giraffe) groundAngle += dt * 650 * Mathf.Clamp01(1 - exitClock / .10f);
                if (exitClock >= .32f) recovering = false;
            }
            wasGroundActive = active;
            GroundWeight = prone; TransitionWeight = transition; StandingWeight = standing;
            groundPose.enabled = prone > 0; transitionPose.enabled = transition > 0;
            groundPose.color = new Color(1, 1, 1, prone); transitionPose.color = new Color(1, 1, 1, transition);
            foreach (var part in standingParts) { var color = part.color; color.a = standing; part.color = color; }
            float sign = p.fx < 0 ? -1 : 1;
            transitionPose.transform.localScale = new Vector3(sign, 1, 1);
            transitionPose.transform.localPosition = new Vector3(0, kind == AnimalKind.Penguin ? .36f : .18f, 0);
            transitionPose.transform.localRotation = Quaternion.identity;
            if (kind == AnimalKind.Giraffe)
            {
                groundPose.transform.localRotation = Quaternion.Euler(0, 0, groundAngle);
                groundPose.transform.localScale = Vector3.one;
                groundPose.transform.localPosition = new Vector3(0, .12f, 0);
            }
            else
            {
                groundPose.transform.localRotation = Quaternion.Euler(0, 0, -p.fy * p.fx * 12);
                groundPose.transform.localScale = new Vector3(sign, 1, 1);
                groundPose.transform.localPosition = new Vector3(0, .25f, 0);
            }
        }
        public Animator animator;
        public SpriteRenderer teamRing, aura;
        public SortingGroup sortingGroup;
        public string CurrentMotion { get; private set; } = "Idle";
        int lastMotion = -1, lastCutin = -1;
        float lockedUntil, previousBump, previousSkill, previousStun;
        Vector3 previousPosition;
        bool previousCasting;
        string previousMode;

        public void Present(PlayerState p, MatchState match, bool smooth, Vector2? predicted = null)
        {
            if(visibilityArena==null)visibilityArena=FindFirstObjectByType<ArenaController>();
            Vector3 target = predicted.HasValue ? ArenaSimulation.World(predicted.Value.x, predicted.Value.y) : ArenaSimulation.World(p.x, p.y);
            bool moving = Vector3.Distance(target, previousPosition) > .008f;
            previousPosition = target;
            transform.position = smooth && !predicted.HasValue ? Vector3.Lerp(transform.position, target, 1 - Mathf.Exp(-28 * Time.unscaledDeltaTime)) : target;
            facing.localScale = new Vector3(Mathf.Abs(p.fx) > .12f ? (p.fx < 0 ? -1 : 1) : Mathf.Sign(facing.localScale.x), 1, 1);
            sortingGroup.sortingOrder = 100 + Mathf.RoundToInt(p.y);
            teamRing.color = FourPlayerPresentation.SeatColor(match.mode == "teams" ? p.side % 2 : p.side);
            bool frozen = match.freeze > 0;
            bool casting = frozen && match.cutin != null && match.cutin.playerId == p.id;
            float roll = p.thrownTime > 0 ? (1-p.thrownTime)*1080*(p.vx<0?1:-1) : p.tumble > 0 ? (1 - p.tumble / .55f) * 720 * (p.vx < 0 ? 1 : -1) : 0;
            facing.localRotation = Quaternion.Euler(0, 0, roll);
            float springLift=p.springTime>0?Mathf.Sin(Mathf.PI*Mathf.Clamp01(1-p.springTime/Mathf.Max(.01f,p.springDuration)))*(p.springDuration>.5f?1.4f:.45f):0;
            facing.localPosition = new Vector3(0,springLift+( p.tumble > 0 ? Mathf.Abs(Mathf.Sin(p.tumble / .55f * Mathf.PI * 2)) * .35f + p.lift/50 : p.lift/50), 0);
            animator.speed = frozen && !casting ? 0 : 1;
            if (casting && lastCutin != match.cutin.id) { lastCutin = match.cutin.id; Play("Cast", .7f); }
            if (!frozen)
            {
                if (p.motionId != lastMotion && p.motionId > 0) { lastMotion = p.motionId; Play(p.motion, Duration(p.motion)); }
                else if (previousCasting && kind == AnimalKind.Penguin) Play("Ultimate", .8f);
                else if (previousMode == "aim" && p.mode != "aim" && kind == AnimalKind.Rabbit) Play("Kick", .75f);
                // Authoritative server snapshots also work without Unity-only animation fields.
                else if (p.cd.bump > previousBump + .25f) Play("Attack", .4f);
                else if (p.cd.skill > previousSkill + .2f) Play("Skill", .5f);
                else if (p.stun > previousStun + .1f) Play("Hit", .25f);

                string continuous = p.mode switch
                {
                    "tree_cast" => "Skill", "sleigh" => "Ultimate", "sleigh_passenger" => "Run", "star_cast" => "Skill", "rainbow_cast" => "Ultimate", "cat_hunt" => "Skill", "cat_recover" => "Skill", "cat_punch" => "Ultimate", "charge" => "Cast", "headbutt" => "Attack", "dash" => "Dash", "ram" => "Skill", "slide" => "Skill", "hook" => "Skill", "ink" => "Ultimate", "trunk" => "Skill", "eleaim" => "Aim", "eledive" => "Kick", "elerecover" => "Kick",
                    "satan" => "Ultimate", "spin" => "Ultimate", "aim" => "Aim", _ => null
                };
                if (continuous != null) { if (CurrentMotion != continuous) Play(continuous, 0); }
                else if (Time.unscaledTime >= lockedUntil)
                {
                    string locomotion = p.stun > 0 ? "Hit" : moving ? "Run" : "Idle";
                    if (CurrentMotion != locomotion) Play(locomotion, 0);
                }
            }
            PresentGroundPose(p, match, Time.unscaledDeltaTime);
            if (kind == AnimalKind.Octopus) GetComponent<OctopusView>().Present(p, match);
            if (kind == AnimalKind.Turtle) GetComponent<TurtleView>().Present(p, match);
            if (kind == AnimalKind.Elephant) GetComponent<ElephantView>().Present(p, match);
            if(kind==AnimalKind.Rudolph)GetComponent<RudolphView>().Present(p,match);
            if(kind==AnimalKind.Unicorn)GetComponent<UnicornView>().Present(p,match);
            if(kind==AnimalKind.Cat)GetComponent<CatView>().Present(p,match);
            if(kind==AnimalKind.Fox)GetComponent<FoxView>().Present(p,match);
            if(kind==AnimalKind.Monkey)GetComponent<MonkeyView>().Present(p,match);
            if(kind==AnimalKind.Trex)GetComponent<TrexView>().Present(p,match);
            transform.localScale=FoxView.Hidden(match,p,visibilityArena.LocalSide)||match.players.Exists(owner=>owner.animal=="trex"&&owner.mode=="mawhold"&&owner.id==p.grabbedBy)?Vector3.zero:Vector3.one;
            teamRing.enabled=true;
            // Contact-only recoil: authoritative position and hitbox do not move.
            if(visibilityArena.InMatch&&match.goalDelay<=0&&p.tumble<=0){
                EffectState tap=null;foreach(var e in match.effects)if(e.type=="cat_tap"&&e.targetId==p.id&&(tap==null||e.id>tap.id))tap=e;
                if(tap!=null){float age=.16f-tap.life,k=Mathf.Clamp01(1-age/.12f),sign=(tap.id%2==0?1:-1);
                    facing.localPosition+=new Vector3(Mathf.Cos(tap.angle)*.10f*k, -Mathf.Sin(tap.angle)*.10f*k+.035f*k,0);
                    facing.localRotation*=Quaternion.Euler(0,0,sign*9*k);
                    var size=facing.localScale;size.x*=1-.11f*k;size.y*=1+.09f*k;facing.localScale=size;
                }
            }
            previousBump = p.cd.bump; previousSkill = p.cd.skill; previousStun = p.stun;
            previousCasting = casting; previousMode = p.mode;
            if (kind == AnimalKind.Goat && !frozen && CurrentMotion == "Run") animator.speed = Mathf.Lerp(.9f, 1.4f, Mathf.InverseLerp(220, 340, p.runSpeed));
            if (kind == AnimalKind.Penguin && !frozen && CurrentMotion == "Run") animator.speed = Mathf.Lerp(.85f, 1.3f, Mathf.InverseLerp(220, 340, p.runSpeed));
            bool powered = p.mode == "satan" || p.mode == "spin" || casting;
            aura.enabled = powered;
            if (powered)
            {
                aura.color = kind == AnimalKind.Goat ? new Color(.8f, .3f, 1, .35f) : new Color(1, .85f, .3f, .3f);
                float size = 1.8f + Mathf.Sin(Time.unscaledTime * 18) * .12f;
                aura.transform.localScale = new Vector3(size, size * .5f, 1);
            }
        }
        static float Duration(string motion)
        {
            return motion switch { "Attack" => .4f, "Skill" => .55f, "Ultimate" => .8f, "Cast" => .7f, "Kick" => .75f, "Hit" => .25f, _ => 0 };
        }
        public void Preview(string motion)
        {
            animator.speed = 1; Play(motion, 2);
        }
        void Play(string motion, float duration)
        {
            bool groundTransition = kind == AnimalKind.Giraffe && (motion == "Ultimate" || CurrentMotion == "Ultimate");
            bool slideTransition = kind == AnimalKind.Penguin && (motion == "Skill" || CurrentMotion == "Skill");
            CurrentMotion = motion;
            animator.CrossFadeInFixedTime(Animator.StringToHash(motion), groundTransition ? .14f : slideTransition ? .1f : .045f, 0, 0);
            lockedUntil = Time.unscaledTime + duration;
        }
    }
}
