using UnityEngine;

namespace Ancient.Rts
{
    // A woman in a long gown stands with her feet together (ANCIENT_SKIRT_HANG; Rts/SkirtHangLogic.cs, docs/plans/gown-drape-findings.md). The library's idle stands with the ankles some 30 cm
    // apart and one foot forward: the stance the gowns' wide bell was modelled to cover. With the gown hanging from the cloth simulation (Rts/SkirtHang.cs sets `gownStance` on the body that wears
    // one) the feet are brought in to SkirtHangLogic.Feet where she stands, as a man at ease's are (ApplyL2Ease: a two-bone solve of each leg, the feet's own turn kept), eased in as she comes to
    // rest and gone at once when she moves off (a solve on a stride's legs would turn the knees). Not in the saddle, in an action, at work or in a fighting stance.
    public partial class HumanoidBody
    {
        public bool gownStance;                                // set by SkirtHang.Carry for a body that wears a hanging gown, cleared when its clothes are made again
        float gownW;
        public float GownStanceNow => gownW;

        void ApplyGownStance()
        {
            if (!gownStance && gownW <= 0f) return;
            bool want = gownStance && SkirtHangLogic.On && !mounted && speedNow <= StandSpeed && stance == Stance.Civil && stanceWeight[(int)Stance.Civil] > 0.99f && !Acting && !InWork && !GownPoseLow();
            gownW = Mathf.MoveTowards(gownW, want ? 1f : 0f, Time.deltaTime * LocalTime * (speedNow > StandSpeed ? 12f : 2.5f));
            if (gownW <= 0.001f || !FindLegs()) return;
            Vector3 right = transform.right, fwd = transform.forward, pl = ankleL.position, pr = ankleR.position;
            float ahead = Vector3.Dot(pr - pl, fwd);                              // (the idle's one foot before the other: brought to within a third of the feet's width, the same way)
            float d = SkirtHangLogic.FeetIn(Vector3.Dot(pr - pl, right), SkirtHangLogic.Feet * ScaleY, gownW);
            float a = SkirtHangLogic.FeetIn(Mathf.Abs(ahead), SkirtHangLogic.Feet * ScaleY / 3f, gownW) * Mathf.Sign(ahead);
            if (d <= 0f && a == 0f) return;
            Quaternion fl = ankleL.rotation, fr = ankleR.rotation;
            SolveTwoBone(hipL, kneeL, ankleL, pl + right * d + fwd * a, hipL.position + fwd, 1f);
            SolveTwoBone(hipR, kneeR, ankleR, pr - right * d - fwd * a, hipR.position + fwd, 1f);
            ankleL.rotation = fl; ankleR.rotation = fr;
        }

        // A held pose that is not a standing one (sitting, kneeling, crouching, lying): its legs are the pose's.
        bool GownPoseLow()
        {
            if (!InPose) return false;
            string c = PoseClip;
            return c != null && (c.Contains("Sit") || c.Contains("Kneel") || c.Contains("Crouch") || c.Contains("Lie") || c.Contains("Sleep") || c.Contains("Lying"));
        }
    }
}
