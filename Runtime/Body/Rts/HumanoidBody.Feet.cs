using UnityEngine;

namespace Ancient.Rts
{
    // Feet that point where the figure is going. The Mixamo walk and run clips, retargeted onto these bodies, plant the feet toes-out ("clown
    // feet"). Once the animator has run, a foot that is on the ground and pointing roughly the way the body faces has most of its toe-out turned
    // back. A foot in the air (trailing, pointing down or back) is left to the animation.
    public partial class HumanoidBody
    {
        public static bool StraightenFeet = true;
        public static float FootStraighten = 0.92f;        // the share of the toe-out (beyond a natural few degrees) that is taken out
        public const float FootNaturalOut = 4f;           // degrees of toe-out that look natural and are left alone

        Transform footL, footR, toesL, toesR;

        void FindFeet()
        {
            footL = Bone(HumanBodyBones.LeftFoot); footR = Bone(HumanBodyBones.RightFoot);
            toesL = Bone(HumanBodyBones.LeftToes); toesR = Bone(HumanBodyBones.RightToes);
            if (foreign) ForeignToes();          // (a figure whose toes are not mapped: a point at the ball of each foot stands in, see HumanoidBody.Foreign)
        }

        // How far a foot points out from the way the body faces, in degrees seen from above (positive = toes out, negative = toes in), given the
        // vector from the ankle to the toes, and how much it counts as planted and pointing forward (0 to 1). Pure maths, nothing moves.
        public static float ToeOutAngle(Vector3 ankleToToes, Vector3 facing, bool left, out float planted)
        {
            planted = 0f;
            float len = ankleToToes.magnitude;
            if (len < 1e-4f) return 0f;
            Vector3 flat = Vector3.ProjectOnPlane(ankleToToes, Vector3.up);
            Vector3 fwd = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
            if (flat.sqrMagnitude < 1e-8f) return 0f;
            float level = flat.magnitude / len;                                   // 1 when the foot lies flat, 0 when it points down
            float ahead = Vector3.Dot(flat.normalized, fwd);
            planted = Mathf.InverseLerp(0.45f, 0.75f, level) * Mathf.InverseLerp(-0.4f, 0.1f, ahead);      // flat on the ground, and not pointing back (a splayed foot still counts)
            float yaw = Vector3.SignedAngle(fwd, flat, Vector3.up);               // positive: turned to the figure's right
            return left ? -yaw : yaw;
        }

        // How much a foot should be turned back about the vertical (degrees; positive turns the left foot's toes inward, so it is the toe-out beyond
        // the natural few degrees, scaled by how planted the foot is and by FootStraighten).
        public static float FootTurn(Vector3 ankleToToes, Vector3 facing, bool left)
        {
            float outAngle = ToeOutAngle(ankleToToes, facing, left, out float planted);
            float excess = outAngle - FootNaturalOut;
            return planted <= 0f || excess <= 0f ? 0f : excess * FootStraighten * planted;
        }

        // The same, for this body's own foot as animated now.
        public float ToeOut(bool left, out float planted)
        {
            planted = 0f;
            if (footL == null) FindFeet();
            var foot = left ? footL : footR; var toes = left ? toesL : toesR;
            if (foot == null || toes == null) return 0f;
            return ToeOutAngle(toes.position - foot.position, LegsForward, left, out planted);
        }

        // Called every frame after the animator.
        void ApplyFeet()
        {
            if (!StraightenFeet || FootStraighten <= 0f || mounted || animator == null) return;
            float k = InWork ? 1f - fullCh.weight : 1f;            // a work stance turns its feet out on purpose (HumanoidBody.Work)
            if (k <= 0f) return;
            Straighten(true, k);
            Straighten(false, k);
        }

        void Straighten(bool left, float k)
        {
            if (footL == null) FindFeet();
            var foot = left ? footL : footR; var toes = left ? toesL : toesR;
            if (foot == null || toes == null) return;
            float turn = FootTurn(toes.position - foot.position, LegsForward, left) * k;
            if (turn <= 0f) return;
            // A turn about the vertical, toward the way the body faces: the left foot's toes are out to the left (negative yaw), the right's to the right.
            foot.rotation = Quaternion.AngleAxis(left ? turn : -turn, Vector3.up) * foot.rotation;
        }
    }
}
