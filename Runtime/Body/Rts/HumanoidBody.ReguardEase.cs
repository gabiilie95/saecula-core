using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The guard's arm comes in slowly out of a blow (docs/plans/leader-legs-findings.md, the arm faults; the action layers are HumanoidBody.Actions). An upper-body action fades in over FadeIn (0.1 s,
    // six frames). When the guard is raised as a blow's whole-body take is still fading out, the shield arm under the board's solve changes from the blow's arm to the block's in those six frames, and
    // the two leave the forearm about 195 degrees apart about its own length (the solve turns the bones the shortest way from the pose it is given and keeps the pose's twist): with the board held to
    // the shoulder's pace (HumanoidBody.BoardSlew) the forearm still turned 20, 40, 58, 41 and 35 degrees in five frames while the board hardly moved (measured: the audit's sixth run,
    // guard_then_chain f154 to f158). Here the guard's clip, when it starts while a whole-body action is still on, fades in over ReguardFadeIn instead: the same turn over three times the frames.
    // The leader with a shield on his arm only (see ReguardApplies); the board's own rise (guardW), the block's rules and a guard raised from standing are untouched. ANCIENT_REGUARD_EASE=0: the old fade.
    public partial class HumanoidBody
    {
        public static bool ReguardEaseOn = Switches.Bool("ANCIENT_REGUARD_EASE", true, false);
        public static float ReguardFadeIn = Ancient.Combat.ResponseTable.ReguardIn;              // seconds, against FadeIn's 0.1
        public static long ReguardEased;                       // guards that came in slowly (what was done)

        bool reguardSlow;
        public bool ReguardSlow => reguardSlow;

        // Only behind a board. The audit's eighth run (2026-12-07): with a shield the eased fade is harmless (the forearm's worst turn re-guarding 44.5 degrees with it, 46.5 without), but with a
        // sword alone the slow clip under the parry's own quick arm pose (HumanoidBody.NoShieldBlock) made the re-guard worse: forearm 104 and upper arm 89 degrees in a frame, 44 and 41 without it.
        public static bool ReguardApplies(bool on, bool leader, bool guarding, bool shieldOnArm) => on && leader && guarding && shieldOnArm;

        // From Tick, for the upper-body channel: the fade-in this frame.
        float ReguardFade(Channel ch, float fadeIn)
        {
            if (!ch.Active || !ch.hold || ch.weight >= 1f || !ReguardApplies(ReguardEaseOn, legsFollow, guardGoal > 0f, shieldCarried && guardShield != null)) { reguardSlow = false; return fadeIn; }
            if (!reguardSlow && ch.weight < 0.25f && fullCh.Active && fullCh.weight > 0.05f) { reguardSlow = true; ReguardEased++; }
            return reguardSlow ? Mathf.Max(fadeIn, ReguardFadeIn) : fadeIn;
        }
    }
}
