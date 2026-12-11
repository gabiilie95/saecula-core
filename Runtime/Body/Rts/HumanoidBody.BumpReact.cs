using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A bump shows on the body (the owner, 2026-12-10: "animations ... which react to you, so if you bump into something"; stage P1 of docs/plans/anim-behaviour-audit.md). Until now the leader walking into a man had his
    // pace cut and the camera shaken (CommanderController.Bodies) and neither body showed anything. Now the meeting gives the reaction springs (HumanoidBody.ReactionSprings) a kick sized by Combat/BumpRules.cs: the
    // leader's trunk and head go on along his way and settle back, the man he walked into is shoved away from him and settles. The springs stay the leader's for blows (a soldier STRUCK still gets none: that is
    // the pipeline plan's stage B4); a bump opens them for the one kick by `springGuest`. Needs ANCIENT_REACTION_SPRINGS on (it is, in play). Same gates as the springs: a body at the Full animation level, on
    // foot; in the leader's own eyes at FpReactScale. Cosmetic and local: nothing here touches the hit resolution, the wire or the saves. ANCIENT_BUMP_REACT=0: as before.
    public partial class HumanoidBody
    {
        public static bool BumpReactOn = Switches.Bool("ANCIENT_BUMP_REACT", true, false);
        public static float BumpScale = 1f;                      // the size of every bump's kick (0: none)
        public static long BumpLeaderKicks, BumpOtherKicks;      // what was done (the tests count)

        float bumpKickAt = -9f;
        bool springGuest;                                        // true only inside BumpKick: this one kick is allowed on a body that is not the leader's

        // `dir`: the way the body is thrown (the leader: the way he was going; the man walked into: away from the leader). `peak`: BumpRules.Peak or OtherPeak. False when nothing was started.
        public bool BumpKick(Vector3 dir, float peak, bool leader)
        {
            if (!BumpReactOn || BumpScale <= 0f || peak <= 0.01f) return false;
            if (!BumpRules.Due(Time.unscaledTime, bumpKickAt)) return false;
            springGuest = true;
            bool ok = SpringKick(dir, Mathf.Clamp01(peak * BumpScale), false);
            springGuest = false;
            if (!ok) return false;
            bumpKickAt = Time.unscaledTime;
            if (leader) BumpLeaderKicks++; else BumpOtherKicks++;
            return true;
        }
    }
}
