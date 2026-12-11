using UnityEngine;

namespace Ancient.Rts
{
    // A two-handed weapon laid along the line of the clip's own two hands (Rts/CombatExtras.cs: Kevin Iglesias' polearm pair, which no grip of ours was keyed to): the shaft runs from the right fist's middle through
    // the left's, and passes through the right at `slide` from the weapon's origin, so both hands are on it whatever the clip does. Shares the fade and the carried hold with HumanoidBody.Melee.
    public partial class HumanoidBody
    {
        bool handsGrip;
        public static float FistAlong = 0.07f;          // the middle of a closed fist, along the forearm from the wrist (metres at full height)

        // Like HoldMeleeTool, but the weapon lies along the two hands. `slide`: metres from the weapon's origin to the right fist.
        public void HoldOnHands(Transform tool, float slide)
        {
            if (tool == null || tool.parent == null) return;
            if (meleeTool != tool || meleeGoal <= 0f)
            {
                if (meleeTool != tool || meleeW <= 0f) { meleeCarryPos = tool.localPosition; meleeCarryRot = tool.localRotation; }
            }
            meleeTool = tool; meleeSlide = slide; meleeTwo = false; meleeGoal = 1f; meleeLeftSlack = 0f; handsGrip = true;
        }

        Vector3 FistMiddle(HumanBodyBones hand, HumanBodyBones fore)
        {
            Transform h = Bone(hand), f = Bone(fore);
            return h.position + (h.position - f.position).normalized * (FistAlong * ScaleY);
        }

        void ApplyHandsGrip(Transform parent)
        {
            if (Bone(HumanBodyBones.RightHand) == null || Bone(HumanBodyBones.LeftHand) == null) return;
            Vector3 r = FistMiddle(HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm), l = FistMiddle(HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm);
            Vector3 axis = l - r;
            if (axis.sqrMagnitude < 0.0004f) axis = transform.forward;
            Quaternion held = Quaternion.LookRotation(axis.normalized, transform.up);
            Quaternion local = Quaternion.Inverse(parent.rotation) * held;
            Vector3 at = parent.InverseTransformPoint(r) - local * new Vector3(0f, 0f, meleeSlide);
            float k = Mathf.SmoothStep(0f, 1f, meleeW);
            meleeTool.localRotation = Quaternion.Slerp(meleeCarryRot, local, k);
            meleeTool.localPosition = Vector3.Lerp(meleeCarryPos, at, k);
            leftWorkGrip = Mathf.Max(leftWorkGrip, k);
            MeleeLeftPoint = l;
        }
    }
}
