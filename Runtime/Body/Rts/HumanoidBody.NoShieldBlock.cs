using Ancient.Combat;
using UnityEngine;

namespace Ancient.Rts
{
    // The leader's guard with a weapon and NO shield (owner, 2026-11-20; Combat/BlockStyle.cs): the shield's block clip raised the empty left arm. Here the arms are placed after the animator by the same
    // two-bone solve the fist guard uses: the sword hand high before the body with the blade lying across it, the free hand back and low (a one-handed blade), or both hands on the shaft (a spear).
    // Blended in and out over ParryBlend. A clip named BlockNoShield (the owner may film one) stands this layer down. Cosmetic and local. Cost: two solves and a rotation a frame while it is up (nothing otherwise).
    public partial class HumanoidBody
    {
        public static float ParryBlend = Ancient.Combat.ResponseTable.Parry;                                                   // seconds up and down
        float parryGoal, parryW;
        BlockPose parryPose = BlockPose.Parry;
        Transform parryWeapon;
        Transform parryUpperL, parryForeL, parryHandL, parryUpperR, parryForeR, parryHandR;

        public void SetParry(bool on, BlockPose pose, Transform weapon) { parryGoal = on ? 1f : 0f; if (on) { parryPose = pose; parryWeapon = weapon; } }
        public float ParryWeight => parryW;
        public bool ParryUp => parryGoal > 0f;
        // The tests read where the hands and the blade are (world space); null/zero when the layer is down.
        public float ParryLeftHandHeight => parryHandL == null ? 0f : (parryHandL.position.y - transform.position.y) / Mathf.Max(0.01f, ScaleY);
        public float ParryChestHeight => 1.25f;
        /// <summary>How far the second fist's middle is from its place on the hilt (metres at full height; -1 when it is not on the hilt): for the tests.</summary>
        public float ParrySecondGap { get; private set; } = -1f;
        public Vector3 ParryBladeDir => parryWeapon == null ? Vector3.zero : parryWeapon.forward;

        void ApplyParry()
        {
            if (parryGoal <= 0f && parryW <= 0f) return;
            parryW = Mathf.MoveTowards(parryW, parryGoal, Time.deltaTime / Mathf.Max(0.02f, StatePosture(Ancient.Combat.PostureKind.Parry, parryW, parryGoal, ParryBlend)));
            if (parryUpperL == null)
            {
                parryUpperL = Bone(HumanBodyBones.LeftUpperArm); parryForeL = Bone(HumanBodyBones.LeftLowerArm); parryHandL = Bone(HumanBodyBones.LeftHand);
                parryUpperR = Bone(HumanBodyBones.RightUpperArm); parryForeR = Bone(HumanBodyBones.RightLowerArm); parryHandR = Bone(HumanBodyBones.RightHand);
            }
            float w = Mathf.SmoothStep(0f, 1f, parryW);
            if (mounted || parryUpperR == null || parryUpperL == null || parryHandR == null || parryHandL == null || parryWeapon == null) return;
            if (w <= 0.001f) return;
            float sway = Mathf.Sin(Time.time * 1.9f) * BlockStyle.SwayMetres; float aw = w * BlockStyle.ArmWeight;
            Vector3 atR = transform.TransformPoint(BlockStyle.HiltAt(parryPose) + new Vector3(0f, sway, 0f));
            SolveTwoBone(parryUpperR, parryForeR, parryHandR, atR, parryUpperR.position - transform.up * 1.0f + transform.right * 0.25f - transform.forward * 0.05f, aw);
            // The weapon turned across the body: the hand carries it, so the hand is turned by what the weapon needs.
            Vector3 want = transform.TransformDirection(BlockStyle.BladeDir(parryPose));
            Quaternion turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(parryWeapon.forward, want), w);
            parryHandR.rotation = turn * parryHandR.rotation;
            if (BlockStyle.SecondOnHilt(parryPose))
            {
                // Both hands on the hilt (ANCIENT_PARRY_TWO_HANDS): the second fist closes on the pommel end, behind the sword hand along the blade's own line as the hand now holds it.
                Vector3 fist = parryWeapon.position - parryWeapon.forward * (BlockStyle.SecondHandBack * ScaleY);
                Vector3 poleL = parryUpperL.position - transform.up * 1.0f - transform.right * 0.25f - transform.forward * 0.15f;
                for (int pass = 0; pass < 2; pass++)          // (twice: the fist's middle is along the forearm, which the first solve turns; at the full weight, so the fist is ON the hilt wherever the clip has the arm)
                    SolveTwoBone(parryUpperL, parryForeL, parryHandL, fist - (parryHandL.position - parryForeL.position).normalized * (FistAlong * ScaleY), poleL, w);
                leftWorkGrip = Mathf.Max(leftWorkGrip, w);          // (the fingers close on it: HumanoidBody.Hands)
                ParrySecondGap = (FistMiddle(HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm) - fist).magnitude / Mathf.Max(0.01f, ScaleY);
                return;
            }
            ParrySecondGap = -1f;
            Vector3 atL = BlockStyle.IsHold(parryPose) ? parryWeapon.position + want * (parryPose == BlockPose.Haft ? 0.3f : 0.55f) : transform.TransformPoint(BlockStyle.LeftHandAt(parryPose) + new Vector3(0f, -sway * 0.7f, sway * 0.5f));
            SolveTwoBone(parryUpperL, parryForeL, parryHandL, atL, parryUpperL.position - transform.up * 1.0f - transform.right * 0.25f - transform.forward * 0.15f, aw);
        }
    }
}
