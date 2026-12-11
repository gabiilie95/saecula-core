using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // Stairs and slopes under the leader's feet (plan docs/plans/combat-feel-formations-plan.md sections 5.3 and 7.4, stage G3; the owner, 2026-11-19). No new clips: the rules below are numbers the body
    // (Rts/HumanoidBody.FootSteps.cs) and the controller (Combat/CommanderController.Slope.cs) read.
    //   * a slope over 8 degrees: a shorter stride, a lean into the hill (forward uphill, a little back downhill), so that the foot IK corrects centimetres and not the whole posture;
    //   * stairs: at a walk the cadence locks to one tread a step (the stride becomes two treads, whatever the clip's own); the swing foot clears the next tread in an arc;
    //   * over 15 degrees uphill the leader is a tenth slower (a taste call, no wind cost).
    // ANCIENT_FOOT_STEPS: on in play, off in a batch run (the sections that were made without it keep their numbers). Off gives today's gait.
    public static class FootSteps
    {
        public static bool On = Switches.Bool("ANCIENT_FOOT_STEPS", true, false);
        public static float SlopeFrom = 8f, PaceFrom = 15f, PaceRamp = 3f, UphillPace = 0.9f;          // degrees; the pace over PaceFrom (a tenth slower), eased in over PaceRamp
        public static float StrideLeast = 0.85f, StridePerDegree = 0.012f;                              // the stride at the steepest, and what a degree over SlopeFrom takes off
        public static float LeanUp = 0.42f, LeanUpMax = 10f, LeanDown = 0.2f, LeanDownMax = 5f;         // degrees of lean a degree of slope gives (uphill forward, downhill back), and the most
        public static float TreadKLeast = 0.35f;                                                        // the shortest stride a stair may have against the clip's
        public static float EdgeJump = 0.06f;                                                           // metres (full size) the ground under the ball changes in a frame at the edge of a tread
        public static float TreadMin = 0.2f, TreadMax = 1.3f;                                          // the spacing of two edges that is a tread
        public static float ArcMargin = 0.025f;                                                         // metres (full size) the swing foot keeps over the ground ahead of it
        public static float StepPitchMax = 18f;                                                         // degrees the sole is turned to the chord of the ground under heel and ball
        public static float LandMargin = 0.02f, LandMax = 0.15f;                                        // metres (full size) a foot is put past an edge, and the most a foot is moved to be wholly on one tread

        // The stride against the clip's, on a slope of `slope` degrees (either way): 1 under SlopeFrom, then shorter, never under StrideLeast.
        public static float StrideScale(float slope)
        {
            float a = Mathf.Abs(slope) - SlopeFrom;
            if (a <= 0f) return 1f;
            return Mathf.Max(StrideLeast, 1f - StridePerDegree * a * Mathf.SmoothStep(0f, 1f, a / 4f));
        }

        // The lean of the back (degrees, positive forward) on a slope of `slope` degrees, positive uphill.
        public static float Lean(float slope)
        {
            float a = Mathf.Abs(slope);
            float ramp = Mathf.SmoothStep(0f, 1f, (a - SlopeFrom) / 4f);
            return slope >= 0f ? Mathf.Min(LeanUpMax, LeanUp * a * ramp) : -Mathf.Min(LeanDownMax, LeanDown * a * ramp);
        }

        // The pace share: a tenth slower uphill over PaceFrom degrees, eased in over PaceRamp; downhill and the flat are as they were.
        public static float PaceMult(float slope)
        {
            if (slope <= PaceFrom) return 1f;
            return Mathf.Lerp(1f, UphillPace, Mathf.SmoothStep(0f, 1f, (slope - PaceFrom) / PaceRamp));
        }

        // The slope of a rise over a run, in degrees.
        public static float Degrees(float rise, float run) => Mathf.Atan2(rise, Mathf.Max(run, 1e-4f)) * Mathf.Rad2Deg;

        // The share of the clip's stride (metres a cycle, two steps) that puts one step on each tread of `tread` metres: two treads a cycle; never under TreadKLeast, never over 1.
        public static float TreadK(float tread, float clipStride) => clipStride <= 0.01f ? 1f : Mathf.Clamp(2f * tread / clipStride, TreadKLeast, 1f);

        // Whether a spacing of two edges can be a tread.
        public static bool IsTread(float spacing) => spacing >= TreadMin && spacing <= TreadMax;

        // The most a cadence may be of the clip's own: 1.7 with the clip's stride, and up to 2.2 with a stride shortened to the least (a man on stairs steps quicker than on the flat).
        public static float CadenceMax(float k) => Mathf.Lerp(1.7f, 2.2f, Mathf.InverseLerp(1f, TreadKLeast, k));

        // How far the toe is to be lifted for the ground ahead: `clear` is the sole's height over that ground in the clip's pose (negative: under it); 0 when there is room enough.
        public static float ArcLift(float clear, float scale) => Mathf.Max(0f, ArcMargin * scale - clear);

        // The normal the sole is turned to where it spans an edge: the chord of the ground under heel and ball (heights), limited to StepPitchMax, leaning back when the ball is higher. `soleLen`: heel to ball, flat.
        public static float ChordPitch(float gHeel, float gBall, float soleLen) => Mathf.Clamp(Mathf.Atan2(gBall - gHeel, Mathf.Max(soleLen, 1e-3f)) * Mathf.Rad2Deg, -StepPitchMax, StepPitchMax);

        // Whether the ground under heel, mid-sole and ball has the edge of a tread in it (not a slope: on a slope the mid-sole is half way between the two ends, at an edge it is with one of them).
        public static bool IsEdge(float gHeel, float gMid, float gBall, float scale)
        {
            float lo = Mathf.Min(gHeel, Mathf.Min(gMid, gBall)), hi = Mathf.Max(gHeel, Mathf.Max(gMid, gBall)), range = hi - lo;
            return range >= EdgeJump * 0.8f * scale && Mathf.Abs(gMid - (gHeel + gBall) * 0.5f) >= 0.25f * range;
        }

        // How far a foot is to be moved along the sole (metres, positive toward the toes) for the whole sole to be on the higher tread: forward when the ball is the higher (the heel hangs over the lower), back when the heel is
        // (the toes hang). The ground changes at about three quarters of the sole from the heel when the mid-sole is with the heel, a quarter when it is with the ball. Never more than LandMax.
        public static float LandNeed(float gHeel, float gMid, float gBall, float soleLen, float scale)
        {
            if (!IsEdge(gHeel, gMid, gBall, scale)) return 0f;
            bool ballHigher = gBall > gHeel, midWithHeel = Mathf.Abs(gMid - gHeel) < Mathf.Abs(gMid - gBall);
            float edgeAt = midWithHeel ? 0.75f : 0.25f;
            float need = Mathf.Min((ballHigher ? edgeAt : 1f - edgeAt) * soleLen + LandMargin * scale, LandMax * scale);
            return ballHigher ? need : -need;
        }
    }
}
