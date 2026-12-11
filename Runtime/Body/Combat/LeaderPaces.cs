using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // The leader's three paces (plan docs/plans/combat-feel-formations-plan.md section 5.5, stage G1; the owner, 2026-11-19). His old normal pace of 5 m/s was a brisk run, which no loop looked right at (a jog
    // stretched to it bounced, a run slowed to it read as a sprint in slow motion): the pace was the fault. With ANCIENT_PACES he has
    //   walk  1.6 m/s   the walk key (Z), as it was
    //   jog   3.6 m/s   the default travel pace (CommanderController.walkSpeed)
    //   run   5.2 m/s   the sprint key held, at a small wind cost
    //   burst 7   m/s   the first moment of a sprint, which fades to the run (CommanderController.sprintSpeed is the burst: it is the cap the host checks); one a second and a half after the key was let go
    // On in play, off in a batch run (the sections that were made at 5 and 8 m/s keep their numbers; the sections of this stage switch it on). Off gives today's 5 m/s jog and 8 m/s sprint.
    // The legs follow the real speed (HumanoidBody.Gait: each loop at its own pace, the blend of the leader's loops at these paces in HumanoidBody.PacesGait), so nothing here touches a clip.
    public static class LeaderPaces
    {
        public static bool On = Switches.Bool("ANCIENT_PACES", true, false);
        public const float Walk = 1.6f, Jog = 3.6f, Run = 5.2f, Burst = 7f;
        public const float OldWalk = 5f, OldSprint = 8f;                       // (what they were; Awake only changes a controller that still has these)
        public static float BurstHold = 0.9f, BurstFade = 0.7f, BurstRearm = 1.5f;      // seconds the burst holds, then eases to the run; the key must be up this long before another burst
        public static float RunDrain = 4.5f, BurstDrain = 9f;                  // wind a second (the old sprint cost 7 at 8 m/s)

        // The pace of a sprint held for `held` seconds with a burst of `burst` still to give (1: a whole one).
        public static float SprintPace(float sinceStart, bool burstOwed)
        {
            if (!burstOwed) return Run;
            float t = sinceStart - BurstHold;
            return t <= 0f ? Burst : t >= BurstFade ? Run : Mathf.Lerp(Burst, Run, t / BurstFade);
        }
        public static float SprintDrain(float sinceStart, bool burstOwed) => !burstOwed || sinceStart > BurstHold + BurstFade ? RunDrain : sinceStart <= BurstHold ? BurstDrain : Mathf.Lerp(BurstDrain, RunDrain, (sinceStart - BurstHold) / BurstFade);
    }
}
