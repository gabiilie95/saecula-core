using UnityEngine;

namespace Ancient.Rts
{
    // Sitting down and getting up with UAL1's three clips (Rts/CombatExtras.cs): the seat's loop is taken after Sitting_Enter has put the figure on it, and a pose that ends with Sitting_Exit stands him up. Over the
    // ordinary pose machinery (HumanoidBody.Pose): the only state is one clip name and one time, read once a frame in TickActions.
    public partial class HumanoidBody
    {
        string seatThen; float seatThenLeft;          // (the seat's loop comes when the sit-down has played out on the body's own clock, the dt it is animated with: a body animated by hand, the tests' stage, sits down too)

        // The seated loop `clip` kept up until PoseEnd; with `enter` after Sitting_Enter (held on its last frame, which is the loop's first). False when the clip is not in the library.
        public bool PoseSeat(string clip, bool enter)
        {
            seatThen = null; seatEnter = null;
            var entry = enter ? Clip(CombatExtras.SitEnter) : null;
            if (entry == null || Clip(clip) == null || !Play(CombatExtras.SitEnter, entry.length, true)) return PoseLoop(clip);
            seatThen = clip; seatThenLeft = entry.length;
            return true;
        }

        // Up off the seat: Sitting_Exit over the pose, which ends in the standing pose. False when there is no such clip (the pose is then ended as usual).
        // The same with another pair of takes (Village Life's chair: Rts/LifePoses.cs): `enterClip` into `clip`, and up with `exitClip`.
        string seatEnter;
        public bool PoseSeatVia(string enterClip, string clip, bool enter)
        {
            seatThen = null; seatEnter = null;
            var entry = enter && enterClip != null ? Clip(enterClip) : null;
            if (entry == null || Clip(clip) == null || !Play(enterClip, entry.length, true)) return PoseLoop(clip);
            seatThen = clip; seatThenLeft = entry.length; seatEnter = enterClip;
            return true;
        }

        public bool PoseStandUpVia(string exitClip)
        {
            seatThen = null; seatEnter = null;
            var exit = exitClip != null ? Clip(exitClip) : null;
            return exit != null && Play(exitClip, exit.length);
        }

        public bool PoseStandUp()
        {
            seatThen = null;
            var exit = Clip(CombatExtras.SitExit);
            return exit != null && Play(CombatExtras.SitExit, exit.length);
        }

        void TickSeat(float dt)
        {
            if (seatThen == null) return;
            seatThenLeft -= dt;
            if (seatThenLeft > 0f) return;
            string clip = seatThen; seatThen = null;
            if (ActionClip(true, out _) == (seatEnter ?? CombatExtras.SitEnter)) PoseLoop(clip, true);          // (the same pose to the frame: no ease-in)
        }
    }
}
