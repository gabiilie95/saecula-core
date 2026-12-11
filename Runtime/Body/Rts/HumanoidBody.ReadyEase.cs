using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The shield arm's snap when he sets off, raises the guard or puts the sword away (leader animation pass, docs/plans/leader-anim-audit.md; measured by the shot set `leaderaudit`, 2026-12-07).
    // Standing at ease or alert the board has its own place (HumanoidBody.Readiness: ReadyShield, by the share ReadyStill). That share came in over ReadyStillIn seconds but FELL AT ONCE: the first
    // two frames of a start took it from 1 to 0 (the pace passes 0.6 m/s in two frames), a guard or a sheathing in one. Measured on the leader with the long sword and the scutum: the board 27 cm
    // forward in two frames at every start (the left forearm 28 and 35 degrees in a frame), 19 cm up and 11 cm forward in one frame as the guard goes up (40 degrees), 61 degrees as the sword is put away.
    // Now the share falls over ReadyStillOut seconds (a blow's own fall is the quicker ReadyStillOutBlow: under a blow the board must be the guard's, HumanoidBody.Readiness' note of 2026-11-22).
    // Off with ANCIENT_READY_EASE=0: it falls at once, as before.
    public partial class HumanoidBody
    {
        public static bool ReadyEaseOn = Switches.Bool("ANCIENT_READY_EASE", true, false);          // on in play, off in a batch run unless 1 (the recorded figures of the board's sections are the old fall's)
        public static float ReadyStillOut = 0.16f, ReadyStillOutBlow = 0.06f;

        // The share as it is shown this frame, given where it was and where the state wants it (lower).
        float ReadyStillFall(float shown, float raw, float dt)
        {
            if (!ReadyEaseOn) return raw;
            return Mathf.MoveTowards(shown, raw, dt / Mathf.Max(0.02f, Acting && guardGoal <= 0f ? ReadyStillOutBlow : ReadyStillOut));
        }
    }
}
