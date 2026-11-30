using UnityEngine;
using UnityEngine.Rendering;

namespace AnimalFootball
{
    public sealed class AnimalView : MonoBehaviour
    {
        public AnimalKind kind;
        public Transform facing;
        public Animator animator;
        public SpriteRenderer teamRing, aura;
        public SortingGroup sortingGroup;
        public string CurrentMotion { get; private set; } = "Idle";
        int lastMotion = -1, lastCutin = -1;
        float lockedUntil, previousBump, previousSkill, previousStun;
        Vector3 previousPosition;
        bool previousCasting;
        string previousMode;

        public void Present(PlayerState p, MatchState match, bool smooth)
        {
            Vector3 target = ArenaSimulation.World(p.x, p.y);
            bool moving = Vector3.Distance(target, previousPosition) > .008f;
            previousPosition = target;
            transform.position = smooth ? Vector3.Lerp(transform.position, target, 1 - Mathf.Exp(-28 * Time.unscaledDeltaTime)) : target;
            if (Mathf.Abs(p.fx) > .12f) facing.localScale = new Vector3(p.fx < 0 ? -1 : 1, 1, 1);
            sortingGroup.sortingOrder = 100 + Mathf.RoundToInt(p.y);
            teamRing.color = p.side == 0 ? new Color(.65f, 1, .85f, .9f) : new Color(1, .6f, .52f, .9f);
            bool frozen = match.freeze > 0;
            bool casting = frozen && match.cutin != null && match.cutin.playerId == p.id;
            float roll = p.tumble > 0 ? (1 - p.tumble / .55f) * 720 * (p.vx < 0 ? 1 : -1) : 0;
            facing.localRotation = Quaternion.Euler(0, 0, roll);
            facing.localPosition = new Vector3(0, p.tumble > 0 ? Mathf.Abs(Mathf.Sin(p.tumble / .55f * Mathf.PI * 2)) * .35f : 0, 0);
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
                    "charge" => "Cast", "headbutt" => "Attack", "dash" => "Dash", "ram" => "Skill", "slide" => "Skill",
                    "satan" => "Ultimate", "spin" => "Ultimate", "aim" => "Aim", _ => null
                };
                if (continuous != null) { if (CurrentMotion != continuous) Play(continuous, 0); }
                else if (Time.unscaledTime >= lockedUntil)
                {
                    string locomotion = p.stun > 0 ? "Hit" : moving ? "Run" : "Idle";
                    if (CurrentMotion != locomotion) Play(locomotion, 0);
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
