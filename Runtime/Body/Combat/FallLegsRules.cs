using UnityEngine;

namespace Ancient.Combat
{
    // A fall owns the legs (ANCIENT_FALL_LEGS; measured by the shot set npcaudit, run 2 of 2026-12-10, docs/plans/npc-audit-run.md). The fix-ups of a man who STANDS (the at-ease stance's ankles brought in, the
    // idle's weight shift, the feet a recoil or a catch step holds where they stood) fade out over a few tenths of a second, by their own clocks. A knock-down begins in a tenth: for the rest of that time they
    // solved the legs of a body on its way to the ground toward places a standing man's feet had, with a knee pole "ahead of the hip", and a thigh or a shin turned 120 to 179 degrees in one frame.
    // The rule, with no engine: what a standing fix-up keeps of its weight while a clip of the whole body that is no standing reaction has `share` of the pose.
    public static class FallLegsRules
    {
        public const float GoneAt = 0.5f;          // the clip's share of the pose at which a standing fix-up has let go of the legs altogether

        public static float Keep(float share)
        {
            if (share <= 0f) return 1f;
            if (share >= GoneAt) return 0f;
            float t = share / GoneAt;
            return 1f - t * t * (3f - 2f * t);
        }

        // The ground lift (HumanoidBody.Ground, RaiseLeg) is not a standing fix-up: a falling or a lying man's foot is still kept out of the floor. But it bends the knee toward a pole "where the knee is, 30 cm
        // forward of the body", which is right for a man on his feet and turns the knee of a leg that lies along the ground: in the line soldier's death (npcaudit run 2) a lift of 6 mm turned his right shin
        // 22, 29 and 34 degrees for three frames and let it go in one (43 degrees). In a fall the pole's forward part shrinks with the same rule, down to PoleFloor (a little is kept, so a straight leg
        // still knows which way to bend): the lift then bends the knee in the plane it is in.
        public const float PoleFloor = 0.06f;
        public static float PoleKeep(float share) => Mathf.Max(PoleFloor, Keep(share));
    }
}
