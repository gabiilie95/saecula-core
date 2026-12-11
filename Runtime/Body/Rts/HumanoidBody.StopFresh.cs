using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The stop step's note of the feet, kept fresh (HumanoidBody.Stop, docs/plans/leader-legs-findings.md finding 4). The stop step notes where each planted foot is only while the pace is over
    // StopMovingAbove (1.0 m/s) and holds the feet when it falls under StopStoppedBelow (0.5). A body that goes on between the two (the leader behind his guard walks at 0.86) was noted
    // nowhere, so when it stopped the foot was held at the place it had when the body last went faster than 1 m/s, seconds ago and out of the leg's reach: the foot went 45 cm along the ground
    // and 36 cm up in one frame and hung there for a third of a second (measured: the audit's guard_strafe, f294). Here the feet are noted between the two paces as well, every frame, so the
    // place held is where the foot is. (The crowd's bodies ask the pose of the stop's own frame, L2StopBegin; the leader's used the old note.) ANCIENT_STOP_FRESH=0: the old note.
    public partial class HumanoidBody
    {
        public static bool StopFreshOn = Switches.Bool("ANCIENT_STOP_FRESH", true, false);
        public static long StopFreshNotes;                     // frames the feet were noted between the two paces (what was done)

        // Called by ApplyStopStep once the pace is not over StopMovingAbove.
        void StopNoteSlow(float v, float s)
        {
            if (!StopFreshOn || !stopWasMoving || v < StopStoppedBelow) return;
            Note(stopL, true, ankleL, s); Note(stopR, false, ankleR, s);
            StopFreshNotes++;
        }
    }
}
