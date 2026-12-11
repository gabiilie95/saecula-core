using UnityEngine;

namespace Ancient.Rts
{
    // The weight shift in the leader's body, added after the animator with the lean (HumanoidBody.Lean): the trunk rolls with each step and into a cut, the arms swing a little more with the cadence, the head keeps level
    // while the back leans, and a hard cut sinks the hips for a moment (the legs bend to take it: the foot solve of HumanoidBody.Ground keeps the soles on the floor). Everything is on the spine, the arms, the head and the
    // hips' height, never a turn of the hips, so the feet stay where the clips and the solves put them. The sway is placed by the clips' own (AnimationLab's MOVEFEEL lines: the hips and shoulders roll as sin(step - 86 degrees),
    // the right arm swings forward as sin(step + 100 degrees) and the left against it), so that it adds to what the clips do instead of fighting it. The controller (CommanderController.Movement) sets swayScale (the _SWAY row;
    // 0 for everybody else, and then nothing is done), the dip, and the lean values it also reads. Degrees.
    public partial class HumanoidBody
    {
        public float swayScale;                                // 0: none (every body but the leader's, and the leader with LeaderInertia off or Legacy)
        public float dip;                                      // metres (a full-size body) the hips sink now: a hard cut's plant, from the controller; 0 for everybody else
        public static float SwayTrunkRoll = 4.5f, SwayArms = 9f, SwayHead = 0.6f, SwayCut = 0.35f;     // degrees at a sprint (SwayPace): the trunk's roll with the steps, each arm's swing, the share of the lean taken out of the head, the trunk's roll into a cut per degree of side lean
        public static float SwayRollPhase = -86f, SwayArmPhase = 100f;        // where in the step the clips' own roll and (right) arm swing sit
        public const float SwayPace = 8f;

        void ApplyWeight()
        {
            if (mounted || animator == null) return;
            if (dip > 0.002f)
            {
                var hips = Bone(HumanBodyBones.Hips);
                if (hips != null) hips.position -= transform.up * (dip * ScaleY);
            }
            if (swayScale <= 0f) return;
            float k = swayScale;
            Vector3 right = transform.right, fwd = transform.forward;
            bool upper = Bone(HumanBodyBones.UpperChest) != null;
            float p = Mathf.Clamp01(cadenceSpeed / SwayPace);
            float a = phase * Mathf.PI * 2f;
            // the trunk rolls with the steps (a right hip up is a positive turn about the forward axis) and into a cut
            float roll = (SwayTrunkRoll * p * Mathf.Sin(a + SwayRollPhase * Mathf.Deg2Rad) + leanSide * SwayCut) * k;
            if (Mathf.Abs(roll) > 0.02f)
            {
                Rotate(HumanBodyBones.Spine, fwd, roll * 0.5f);
                Rotate(HumanBodyBones.Chest, fwd, roll * (upper ? 0.3f : 0.5f));
                if (upper) Rotate(HumanBodyBones.UpperChest, fwd, roll * 0.2f);
            }
            // the arms swing with the legs (the right arm forward with the left leg), less when the work or the fight has them (a turn about the right axis by minus the swing is forward)
            float free = 1f - ActionWeight;
            if (free > 0.02f && p > 0.02f)
            {
                float swing = SwayArms * p * k * free * Mathf.Sin(a + SwayArmPhase * Mathf.Deg2Rad);
                Rotate(HumanBodyBones.RightUpperArm, right, -swing);
                Rotate(HumanBodyBones.LeftUpperArm, right, swing);
            }
            // the head stays level: part of the back's lean is taken out of it
            if ((Mathf.Abs(leanForward) > 0.05f || Mathf.Abs(leanSide) > 0.05f) && SwayHead > 0f)
            {
                float h = SwayHead * Mathf.Min(1f, k);
                Rotate(HumanBodyBones.Head, right, -leanForward * h);
                Rotate(HumanBodyBones.Head, fwd, leanSide * h);
            }
        }
    }
}
