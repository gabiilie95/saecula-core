using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The pack's sword attacks keep a body of our rig upright enough (owner 2026-11-23, "leader attack looks all wrong now": a deep hunch, the chest pitched about 45 degrees, the knees deeply bent, the big scutum swung out
    // and over his back). The takes were filmed on another rig and a lunging fighter; on ours their trunk bends far forward and the shield, which follows the trunk's lean (HumanoidBody.Guard, ShieldTiltFollow), goes with it.
    // While a pack attack plays (Channel.packAtk):
    //   * the trunk's forward pitch (hips to neck, from the body's up) is held to AttackPitchMax degrees: the excess is taken out of the spine bone, so the legs and the hips are the take's, only the lean is limited;
    //   * the hips may sink at most AttackHipsDown metres below where they stood (the stand reactions' hold, was the jab's 10 cm);
    //   * the shield's elbow limit and the shield held out of the line of the blade are the sword blows' (BlowClipPlaying knows the takes).
    // Off with ANCIENT_COMBAT_ATTACK_POSE=0 (the takes as they came). Cost: while a take plays, two bone reads and one rotation a frame; nothing otherwise.
    public partial class HumanoidBody
    {
        public static bool AttackPoseOn = Switches.Bool("ANCIENT_COMBAT_ATTACK_POSE", true, false);
        public static float AttackPitchMax = 18f, AttackHipsDown = 0.06f;
        Transform apHips, apNeck, apSpine;

        // The trunk's pitch now, degrees (hips to neck against the body's up, in the plane of its forward): 0 upright, the sign says which way.
        public float TrunkPitch
        {
            get
            {
                if (animator == null) return 0f;
                if (apHips == null) { apHips = Bone(HumanBodyBones.Hips); apNeck = Bone(HumanBodyBones.Neck) ?? Bone(HumanBodyBones.UpperChest); apSpine = Bone(HumanBodyBones.Spine); }
                if (apHips == null || apNeck == null) return 0f;
                Vector3 v = apNeck.position - apHips.position;
                return Mathf.Atan2(Vector3.Dot(v, transform.forward), Vector3.Dot(v, transform.up)) * Mathf.Rad2Deg;
            }
        }

        bool PackAttackPlaying(out float weight)
        {
            weight = 0f;
            if (fullCh != null && fullCh.Active && fullCh.packAtk) weight = fullCh.weight;
            if (upperCh != null && upperCh.Active && upperCh.packAtk) weight = Mathf.Max(weight, upperCh.weight);
            return weight > 0.001f;
        }

        // After the foot IK's ground work and before the guard places the board on the trunk.
        void ApplyAttackPose(bool near)
        {
            if (TrunkLimitOn) { ApplyTrunkLimit(near); return; }          // (the one limit for every blow: HumanoidBody.TrunkLimit)
            if (!AttackPoseOn || !near || animator == null || mounted || !PackAttackPlaying(out float w)) return;
            TrunkApply();
            if (apSpine == null) { float t = TrunkPitch; if (apSpine == null) return; }
            // (the trunk in world space, either way it leans: the take's fold on our rig measured -58 degrees against the body's forward; two passes, the second takes what the first left)
            for (int pass = 0; pass < 2; pass++)
            {
                float pitch = TrunkPitch, excess = Mathf.Abs(pitch) - AttackPitchMax;
                if (excess <= 0.5f) return;
                apSpine.rotation = Quaternion.AngleAxis(-Mathf.Sign(pitch) * excess * w, transform.right) * apSpine.rotation;
            }
        }
    }
}
