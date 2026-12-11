using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The seam of the knee fix (HumanoidBody.Legs, docs/plans/leader-anim-audit.md finding 1). SteadyKnees reads which way the knee points round the line from hip to ankle and has two answers:
    // a knee less than 90 degrees off the way the legs face is rolled back round the line, a knee more than 90 off is a hinge bent the wrong way and is mirrored first. The knee ends in the same
    // place either way, but the thigh and the shin end about 150 degrees apart about their own length. On a leg that is all but straight the knee's direction is noise, and when it crossed 90
    // from one frame to the next the whole leg wrung round in a frame and back (measured on the leader: 150 to 160 degrees a frame in the guard's back steps, 50 to 140 for several frames after
    // a hit at a jog, where the additive hit moves the pelvis over legs the foot IK holds). Two rules close the seam, and a leg well bent and well away from it is turned exactly as before:
    //  1. a knee hardly off the line is not rolled: the roll fades in with the bend (nothing under 5 percent of the thigh's length off the line, all of it from 14 percent);
    //  2. which answer a leg gets is remembered: it changes only when the knee is 20 degrees past the seam, so a knee that wavers about 90 keeps its answer.
    // ANCIENT_KNEE_SEAM=0: the old rule.
    public partial class HumanoidBody
    {
        public static bool KneeSeamOn = Switches.Bool("ANCIENT_KNEE_SEAM", true, false);
        public static float KneeSureFrom = 0.05f, KneeSureFull = 0.14f;      // the knee's distance off the hip-to-ankle line, as a share of the thigh's length
        public static float KneeSeamBand = 20f;                              // degrees either side of 90 in which a leg keeps the answer it had
        public static long KneeSeamKept;                                     // frames a leg kept its answer inside the band where the old rule would have changed it (what was done)

        bool kneeBehindL, kneeBehindR;
        public float KneeRollL { get; private set; }                         // the roll about the hip-to-ankle line the fix gave each thigh this frame, in degrees (the tests read them)
        public float KneeRollR { get; private set; }

        // How far the knee's direction can be trusted: 0 on a straight leg, 1 on a bent one. `off` is the knee's distance from the hip-to-ankle line over the thigh's length.
        public static float KneeSure(float off) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(KneeSureFrom, KneeSureFull, off));

        // Whether the knee is taken as behind the line (the hinge's answer), given how far it points off the legs' facing and what it was taken as the frame before.
        public static bool KneeBehind(float absTurn, bool was) => was ? absTurn > 90f - KneeSeamBand : absTurn > 90f + KneeSeamBand;

        // One leg of SteadyKnees. With `seam` false this is the old rule, step for step. Returns the roll it gave the thigh (degrees, after the weight).
        public static float SteadyLeg(Transform hip, Transform knee, Transform ankle, Vector3 forward, float w, bool seam, ref bool behind)
        {
            if (hip == null || knee == null || ankle == null) return 0f;
            Vector3 h = hip.position, a = ankle.position, k = knee.position;
            float turn = KneeTurn(h, k, a, forward);
            bool mirror = SteadyKneesHinge && Mathf.Abs(turn) > 90f;
            float sure = 1f;
            if (seam)
            {
                Vector3 line = a - h, kd0 = k - h;
                float len = kd0.magnitude;
                sure = line.sqrMagnitude > 1e-8f && len > 1e-5f ? KneeSure(Vector3.ProjectOnPlane(kd0, line.normalized).magnitude / len) : 0f;
                if (SteadyKneesHinge)
                {
                    behind = KneeBehind(Mathf.Abs(turn), behind);
                    if (behind != mirror) KneeSeamKept++;
                    mirror = behind;
                }
            }
            if (mirror)
            {
                Vector3 ax = (a - h).normalized, kd = k - h;
                Vector3 mirrored = 2f * Vector3.Dot(kd, ax) * ax - kd;
                var bend = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(kd, mirrored), w);
                var kneeRot = knee.rotation; var footWas = ankle.rotation;
                hip.rotation = bend * hip.rotation;
                knee.rotation = Quaternion.FromToRotation(a - k, a - (h + bend * kd)) * kneeRot;
                ankle.rotation = footWas;
                turn -= 180f * Mathf.Sign(turn);
            }
            float excess = Mathf.Sign(turn) * Mathf.Max(0f, Mathf.Abs(turn) - KneeFreedom) * sure;
            if (Mathf.Abs(excess) < 0.01f) return 0f;
            var footRot = ankle.rotation;
            hip.rotation = Quaternion.AngleAxis(-excess * w, (a - h).normalized) * hip.rotation;
            ankle.rotation = footRot;
            return -excess * w;
        }

        void SteadySeam(Transform hip, Transform knee, Transform ankle, float w)
        {
            bool left = hip == hipL;
            bool behind = left ? kneeBehindL : kneeBehindR;
            float roll = SteadyLeg(hip, knee, ankle, LegsForward, w, true, ref behind);
            if (left) { kneeBehindL = behind; KneeRollL = roll; } else { kneeBehindR = behind; KneeRollR = roll; }
        }
    }
}
