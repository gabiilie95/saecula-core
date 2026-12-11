using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A forearm does not turn over about its own length in a frame (docs/plans/leader-legs-findings.md, the arm faults). The audit's seventh run: with a gladius and no shield the sword forearm turns
    // 179 degrees in ONE frame in the third blow's wind-up (stand_chain f96, walk_chain f120, guard_then_chain f136) while the hand and the blade go on smoothly: the forearm's twist under a hand that
    // stays where it is (the retarget shares the wrist's turn between the hand and the forearm, and the share wraps round); the shield forearm does 65 to 78 in a frame when a blow or a wound's clip
    // takes the arm over, and 58 re-guarding out of a chain. In every case the hand is right and only the forearm's turn about the line from elbow to wrist jumps.
    // After all the other passes, for the leader's two arms: the forearm's twist against the upper arm (the swing and twist of its turn about the elbow-to-wrist line) may change by no more than
    // ForearmTwistRate a second; the hand (and a board hung on the forearm) is put back as it was, so nothing that is held moves. A jump is paid out over a few frames instead.
    // Nothing runs for anybody else. ANCIENT_FOREARM_TWIST=0: the forearm as the passes left it.
    public partial class HumanoidBody
    {
        public static bool ForearmTwistOn = Switches.Bool("ANCIENT_FOREARM_TWIST", true, false);
        public static float ForearmTwistRate = 720f;           // degrees a second (12 a frame at 60)
        public static long ForearmTwistHeld;                   // frames a forearm's twist was held back (what was done)

        Transform ftUpL, ftForeL, ftHandL, ftUpR, ftForeR, ftHandR;
        Vector3 ftAxisL, ftAxisR; float ftShownL, ftShownR; int ftFrame = -10; bool ftFound;
        public float ForearmTwistLagL { get; private set; }    // how far each forearm's twist is behind the pose now (degrees)
        public float ForearmTwistLagR { get; private set; }

        // The twist of `fore` against `upper` about the forearm's own line (`axis`, in the forearm's frame), in degrees, -180 to 180.
        public static float ForearmTwistOf(Transform upper, Transform fore, Vector3 axis)
        {
            Quaternion q = Quaternion.Inverse(upper.rotation) * fore.rotation;
            float along = q.x * axis.x + q.y * axis.y + q.z * axis.z;
            return Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(along, q.w) * Mathf.Rad2Deg);
        }

        // One arm, one frame: `shown` goes toward the pose's twist by `maxStep` degrees at most and the forearm is turned about its line to it; the hand (and `keep`, if given) keeps its turn and place.
        // Returns how far the twist is still behind (degrees, unsigned).
        public static float ForearmTwistStep(Transform upper, Transform fore, Transform hand, Vector3 axis, ref float shown, bool fresh, float maxStep, Transform keep = null)
        {
            float now = ForearmTwistOf(upper, fore, axis);
            if (!fresh) { shown = now; return 0f; }
            shown += Mathf.Clamp(Mathf.DeltaAngle(shown, now), -maxStep, maxStep);
            float by = Mathf.DeltaAngle(now, shown);
            if (Mathf.Abs(by) < 0.05f) { shown = now; return 0f; }
            Quaternion handRot = hand.rotation; Vector3 keepPos = default; Quaternion keepRot = default;
            if (keep != null) { keepPos = keep.position; keepRot = keep.rotation; }
            fore.rotation = fore.rotation * Quaternion.AngleAxis(by, axis);
            hand.rotation = handRot;
            if (keep != null) keep.SetPositionAndRotation(keepPos, keepRot);
            return Mathf.Abs(by);
        }

        // From LateUpdate, after every other pass.
        void ForearmTwistSlew()
        {
            if (!ForearmTwistOn || !legsFollow || animator == null) { ftFrame = -10; return; }
            if (!ftFound)
            {
                ftFound = true;
                ftUpL = Bone(HumanBodyBones.LeftUpperArm); ftForeL = Bone(HumanBodyBones.LeftLowerArm); ftHandL = Bone(HumanBodyBones.LeftHand);
                ftUpR = Bone(HumanBodyBones.RightUpperArm); ftForeR = Bone(HumanBodyBones.RightLowerArm); ftHandR = Bone(HumanBodyBones.RightHand);
                if (ftForeL != null && ftHandL != null) ftAxisL = ftForeL.InverseTransformPoint(ftHandL.position).normalized;
                if (ftForeR != null && ftHandR != null) ftAxisR = ftForeR.InverseTransformPoint(ftHandR.position).normalized;
            }
            if (ftUpL == null || ftForeL == null || ftHandL == null || ftUpR == null || ftForeR == null || ftHandR == null || ftAxisL.sqrMagnitude < 0.5f || ftAxisR.sqrMagnitude < 0.5f) return;
            bool fresh = ftFrame == Time.frameCount - 1;
            ftFrame = Time.frameCount;
            float step = ForearmTwistRate * Time.deltaTime;
            Transform board = guardShield != null && guardShield.IsChildOf(ftForeL) && !guardShield.IsChildOf(ftHandL) ? guardShield : null;
            ForearmTwistLagL = ForearmTwistStep(ftUpL, ftForeL, ftHandL, ftAxisL, ref ftShownL, fresh, step, board);
            ForearmTwistLagR = ForearmTwistStep(ftUpR, ftForeR, ftHandR, ftAxisR, ref ftShownR, fresh, step);
            if (ForearmTwistLagL > 0f || ForearmTwistLagR > 0f) ForearmTwistHeld++;
        }
    }
}
