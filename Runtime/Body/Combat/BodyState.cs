using UnityEngine;

namespace Ancient.Combat
{
    // What a body is doing, as ONE named state, and how long the change from each state to each takes (docs/plans/anim-pipeline-streamline.md, stage A5; the owner, 2026-12-10: "a unified pipeline, and
    // blend animations nicely between states"). The body's state was spread over flags in a dozen partial files (the pace, mounted, the guard's goal, each action channel's idle/work/loop/phased/hold),
    // and every action came in, took over and went out at the same three flat times whatever it followed and whatever followed it. Here the flags are read into one state (Resolve), and the three times
    // are looked up by the state it comes from and the state it goes to (In, Cross, Out). No engine in it: the pure-logic area `bodystate` checks it.
    //
    // The table starts from the flat times (Combat/ResponseTable.cs) and differs from them in four places, each for a reason:
    //   a wound that cuts across a blow or a guard comes in and takes over fast (a hit must read in the frame it lands, not blend through the half-finished swing);
    //   an action let go because he moves off goes out fast (the legs have already answered; the arms should not trail);
    //   a wound's end settles into standing slowly (a man gathers himself);
    //   an idle variant cut short by anything is crossed slowly out, as it came in.
    // Everything else is the flat time it was, so with the switch on (ANCIENT_STATE_BLENDS, Rts/HumanoidBody.State.cs) only those four changes of state look different.
    public enum BodyStateId { Stand, Move, Guard, Blow, Wound, Work, Pose, Idle, Ride, Dead }

    public enum ActionKind { None, Other, Blow, Wound, Work, Pose, Idle, Death }

    public struct BodyFacts
    {
        public float speed;               // metres a second, the pace the legs are blended by
        public bool mounted, guarding;
        public ActionKind action;         // the action that shows most now
    }

    public static class BodyState
    {
        public const int Count = 10;
        public const float MoveAbove = 0.35f, MoveBelow = 0.2f;      // under way above the first; standing again below the second (between: as he was)

        // The four deliberate times (seconds).
        public const float WoundCuts = 0.06f;         // a wound comes in over a blow or a guard, and takes over from a blow's clip
        public const float OutToMove = 0.12f;         // an action let go as he moves off
        public const float WoundSettles = 0.24f;      // a wound's end, into standing or the guard
        public const float IdleCross = 0.30f;         // an idle variant cut short is crossed out this slowly

        /// <summary>What kind of action a clip is, by its name alone (the packs' naming: Hit_*, *Impact*, *React*, get_hit; *Death*; the blows' families).</summary>
        public static ActionKind NameKind(string clip)
        {
            if (string.IsNullOrEmpty(clip)) return ActionKind.None;
            if (clip.Contains("Death") || clip.Contains("death")) return ActionKind.Death;
            if (clip.StartsWith("Hit") || clip.Contains("Impact") || clip.Contains("React") || clip.Contains("get_hit")) return ActionKind.Wound;
            if (clip.StartsWith("Sword_Attack") || clip.StartsWith("Sword_Slash") || clip.StartsWith("Sword_Heavy") || clip.StartsWith("Sword_Light") || clip.StartsWith("Sword_Regular") || clip.StartsWith("Sword_Kick")
                || clip.StartsWith("Melee_") || clip.StartsWith("Stab_") || clip.StartsWith("Punch_")) return ActionKind.Blow;
            return ActionKind.Other;
        }

        /// <summary>The kind of the action in a channel: its flags first (an idle variant, a work stroke, a kept pose, a blow in phases), then its clip's name.</summary>
        public static ActionKind KindOf(ActionKind byName, bool idle, bool work, bool loop, bool blow, bool wound)
        {
            if (byName == ActionKind.None) return ActionKind.None;
            if (byName == ActionKind.Death) return ActionKind.Death;
            if (wound || byName == ActionKind.Wound) return ActionKind.Wound;
            if (idle) return ActionKind.Idle;
            if (work) return ActionKind.Work;
            if (loop) return ActionKind.Pose;
            if (blow || byName == ActionKind.Blow) return ActionKind.Blow;
            return ActionKind.Other;
        }

        /// <summary>The state without any action: riding, guarding, under way or standing (`was` settles the band between the two paces).</summary>
        public static BodyStateId Base(float speed, bool mounted, bool guarding, BodyStateId was)
        {
            if (mounted) return BodyStateId.Ride;
            if (guarding) return BodyStateId.Guard;
            if (speed > MoveAbove) return BodyStateId.Move;
            if (speed < MoveBelow) return BodyStateId.Stand;
            return was == BodyStateId.Move ? BodyStateId.Move : BodyStateId.Stand;
        }

        /// <summary>The one state of a body from its facts. An action of no named kind (a gesture, a roll) leaves him in his base state.</summary>
        public static BodyStateId Resolve(in BodyFacts f, BodyStateId was)
        {
            switch (f.action)
            {
                case ActionKind.Death: return BodyStateId.Dead;
                case ActionKind.Wound: return BodyStateId.Wound;
                case ActionKind.Blow: return BodyStateId.Blow;
                case ActionKind.Work: return BodyStateId.Work;
                case ActionKind.Pose: return BodyStateId.Pose;
                case ActionKind.Idle: return f.mounted || f.guarding || f.speed > MoveAbove ? Base(f.speed, f.mounted, f.guarding, was) : BodyStateId.Idle;
            }
            // (the band between the paces is read against the last BASE state: a blow that ends while he drifts leaves him as he was before it)
            return Base(f.speed, f.mounted, f.guarding, was == BodyStateId.Move ? BodyStateId.Move : BodyStateId.Stand);
        }

        static BodyStateId StateOf(ActionKind k) => k == ActionKind.Death ? BodyStateId.Dead : k == ActionKind.Wound ? BodyStateId.Wound : k == ActionKind.Blow ? BodyStateId.Blow : k == ActionKind.Work ? BodyStateId.Work
            : k == ActionKind.Pose ? BodyStateId.Pose : k == ActionKind.Idle ? BodyStateId.Idle : BodyStateId.Stand;

        /// <summary>Seconds for an action of kind `to` to come in, when the body was in `from` as it began. `flat` is the time the layer used before (returned when the switch is off or the pair has no rule).</summary>
        public static float In(bool on, BodyStateId from, ActionKind to, float flat)
        {
            if (!on) return flat;
            if (to == ActionKind.Wound && (from == BodyStateId.Blow || from == BodyStateId.Guard)) return Mathf.Min(flat, WoundCuts);
            return flat;
        }

        /// <summary>Seconds for an action of kind `to` to take over, inside a layer, from the one of kind `from` that it cuts short.</summary>
        public static float Cross(bool on, ActionKind from, ActionKind to, float flat)
        {
            if (!on) return flat;
            if (to == ActionKind.Wound && from == ActionKind.Blow) return Mathf.Min(flat, WoundCuts);
            if (from == ActionKind.Idle && to != ActionKind.Wound && to != ActionKind.Blow && to != ActionKind.Death) return Mathf.Max(flat, IdleCross);
            return flat;
        }

        /// <summary>Seconds for an action of kind `from` to go out, into the base state `to` he is in underneath it.</summary>
        public static float Out(bool on, ActionKind from, BodyStateId to, float flat)
        {
            if (!on) return flat;
            if (from == ActionKind.Idle || from == ActionKind.Work || from == ActionKind.Death) return flat;       // (their own eases are theirs)
            if (to == BodyStateId.Move) return Mathf.Min(flat, OutToMove);
            if (from == ActionKind.Wound && (to == BodyStateId.Stand || to == BodyStateId.Guard)) return Mathf.Max(flat, WoundSettles);
            return flat;
        }

        /// <summary>Is the state one an action makes (the others are what he is in underneath).</summary>
        public static bool IsAction(BodyStateId s) => s == BodyStateId.Blow || s == BodyStateId.Wound || s == BodyStateId.Work || s == BodyStateId.Pose || s == BodyStateId.Idle || s == BodyStateId.Dead;

        /// <summary>The state an action of this kind puts a standing body in (for logs and tests).</summary>
        public static BodyStateId For(ActionKind k) => StateOf(k);
    }
}
