using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The leader's feet at a run point where he goes (the owner, 2026-11-09: "feet still angled to the left when normal running"; the numbers are in docs/plans/leader-fixes-findings.md). The run clips (Loco_Run, Sword_Run) hold
    // both feet turned the same way off the line of travel, about 30 degrees to the left in the civil run: the planted left foot points out to the left, the planted right foot points in to the left, and the kicked-up
    // foot behind the knee points back and to the left, so from behind the raised foot's toes are out to the left. The older fixes turn back only a planted foot's toe-OUT (HumanoidBody.Feet: the left foot's) and the swing foot's
    // angle to its own shin (HumanoidBody.FootIk), neither the right foot's toe-in nor the whole foot's turn. After them (the turn is the last word on the foot's heading, so it comes after the foot IK too), for the leader at a run only (legsFollow, a pace over RunMinPace, the walking loops owning the legs),
    // each foot is turned about the vertical at the ankle until it points along the line of travel, with a runner's few degrees of toe-out: forward for a foot on the ground or swinging forward, back for the kicked-up one, the two
    // blended through the sideways, eased in and out with the run, the legs left as they are. Cosmetic and local; nothing here touches the hit resolution, the wire or the saves.
    // Cost: two angles and two rotations a frame for the one leader figure at a run. ANCIENT_RUN_FEET=0: as before.
    public partial class HumanoidBody
    {
        public static bool RunFeetOn = Switches.Raw("ANCIENT_RUN_FEET") != "0";
        public static float RunFeetOut = 4f, RunFeetShare = 0.9f, RunFeetMax = 70f;        // degrees of toe-out a foot keeps, the share of its turn taken out, and the most it is turned
        
        float runFeetW, runFeetTurnL, runFeetTurnR;
        public float RunFeetWeight => runFeetW;

        // After the foot IK, whose swing pose would hold the turn back to its angles against the shin (and ApplyFeet, which straightens a planted toe-out for everybody): the leader's feet turned along the way he runs.
        void ApplyRunFeet()
        {
            bool want = RunFeetOn && legsFollow && !mounted && !backward && !InWork && cadenceSpeed > RunMinPace && animator != null;
            float goal = want ? LoopLegWeight() * (1f - ActionWeight) : 0f;
            runFeetW = Mathf.MoveTowards(runFeetW, goal, Time.deltaTime * 4f);
            if (runFeetW <= 0.01f) { runFeetTurnL = runFeetTurnR = 0f; return; }
            if (footL == null) FindFeet();
            if (footL == null || footR == null || toesL == null || toesR == null) return;
            runFeetTurnL = RunFeetTurn(true, footL, toesL, runFeetTurnL);
            runFeetTurnR = RunFeetTurn(false, footR, toesR, runFeetTurnR);
        }

        float RunFeetTurn(bool left, Transform foot, Transform toes, float held)
        {
            Vector3 up = transform.up, v = toes.position - foot.position, flat = Vector3.ProjectOnPlane(v, up);
            float len = v.magnitude, level = len > 1e-4f ? flat.magnitude / len : 0f;
            float turn = 0f;
            if (level > 0.2f)
            {
                float th = Vector3.SignedAngle(LegsForward, flat, up);                         // the toes' heading against the way the legs face, positive to the right
                float fwd = left ? -RunFeetOut : RunFeetOut, back = left ? -(180f - RunFeetOut) : 180f - RunFeetOut;
                float ahead = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.35f, 0.35f, Mathf.Cos(th * Mathf.Deg2Rad)));          // 1 for a foot pointing the way he runs (on the ground or swinging forward), 0 for the kicked-up one pointing back; the turns are blended through the sideways (which a foot passes in a frame at the toe-off), so none jumps
                float want = Mathf.Lerp(Mathf.DeltaAngle(th, back), Mathf.DeltaAngle(th, fwd), ahead);
                float sure = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.45f, level));          // (a foot pointing steeply down has no heading to speak of)
                turn = Mathf.Clamp(want, -RunFeetMax, RunFeetMax) * RunFeetShare * sure;
            }
            float ease = 1f - Mathf.Exp(-Time.deltaTime * 60f);
            held = Mathf.Lerp(held, turn, ease);                                                // (a frame behind the clip at most: the leap from the ground to the swing is not a snap)
            float t = held * runFeetW;
            if (Mathf.Abs(t) > 0.1f) foot.rotation = Quaternion.AngleAxis(t, up) * foot.rotation;
            return held;
        }
    }
}
