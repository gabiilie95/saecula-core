using Ancient.Core;
using Ancient.Rts;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // A slower sprint (job sp1; the owner, 2026-11-23: "sprint needs to be slowed down a bit, animation looks bad running that fast"). Measured (smoke section sprintpace) with the MoCap set on: the sprint key
    // built up to 6.0 m/s, the capture run loop's own pace (6.09 at the leader's scale), so the loop ran at its natural rate with no Endurance and at 1.07 (Iron Lungs, +0.5) to 1.23 (+1.5) with it, because the
    // skill bonus was added on top without a limit. Now the key builds up to Run (5.4, the loop at 0.89 of its pace), and the pace with the bonus never passes Ceiling (5.9, the loop at 0.97): what the
    // skill gives beyond that is paid back as wind (SprintDrainMult). With the MoCap set off the same ceiling is the old burst, 7 m/s (the loop there is played at 0.83 to 1.0 already, so nothing slower).
    // The same numbers in the field and the hub (one CommanderController); the host's speed check reads Ceiling too (CommanderController.SprintLimit).
    public static class SprintEase
    {
        public static bool On = Switches.Bool("ANCIENT_SPRINT_EASE", true, true);
        public const float Run = 5.4f, Ceiling = 5.9f, OldRun = 6.0f;
    }
}
