using UnityEngine;

namespace Ancient.Combat
{
    // "Quick cancels" (docs/plans/anim-pipeline-streamline.md, stage B2; owner decided 2026-12-10: the leader's controls answer at once, the wind-up keeps its weight). How soon the leader on foot
    // gets OUT of a light blow: the guard comes up earlier in its recovery, a roll pressed at the very start of its raise gives the blow up unstruck, and his feet are his own again in the last third
    // of the recovery. No tell is shortened, no damage, stamina cost or poise changed; heavy, crushing and finishing blows keep their own rules. The numbers and the decisions only, no engine: the
    // controller asks through one-line hooks (CommanderController.QuickCancel), the switch is MeleeFeel.QuickCancel (ANCIENT_QUICK_CANCEL), the checks are Dev/CancelPureChecks.cs (area `cancel`).
    public static class CancelRules
    {
        public const float GuardFromLight = 0.20f;       // the guard can be raised from this share of a light blow's recovery (MeleeFeel.GuardFrom, 0.35, without the switch)
        public const float RollCancelShare = 0.40f;      // a roll pressed in this first share of a light blow's anticipation gives the blow up (after it the blow is committed, as ever)
        public const float MoveFreeFrom = 2f / 3f;       // from this share of a light blow's recovery he walks at his full pace (MeleeFeel.WalkRecovery, 0.85, before it and without the switch)

        // The share of the recovery from which the guard may be raised. A move's own rule (Move.cancelGuard, not negative) always stands; a light blow with the switch on is let out at
        // GuardFromLight, never later than the usual share (a usual share tuned lower still wins).
        public static float GuardFrom(bool on, bool light, float moveOwn, float normal)
        {
            if (moveOwn >= 0f) return moveOwn;
            return on && light ? Mathf.Min(normal, GuardFromLight) : normal;
        }

        // Does a roll pressed now give the blow up? Only a light blow, only with the switch on, only in the first RollCancelShare of its anticipation (0 the press, 1 the contact).
        public static bool RollCancels(bool on, bool light, float anticipationShare)
        {
            return on && light && anticipationShare >= 0f && anticipationShare < RollCancelShare;
        }

        // His walking pace as a share of the full one: `normal` (the pace the blow leaves him) until MoveFreeFrom of a light blow's recovery (0 the contact, 1 its end), then the full pace; never
        // slower than `normal`.
        public static float WalkMult(bool on, bool light, float recoveryShare, float normal)
        {
            return on && light && recoveryShare >= MoveFreeFrom ? Mathf.Max(normal, 1f) : normal;
        }

        // Where `now` is between `from` and `from + length`, 0 to 1 (a length of nothing counts as over).
        public static float Share(float now, float from, float length)
        {
            return length > 1e-5f ? Mathf.Clamp01((now - from) / length) : 1f;
        }
    }
}
