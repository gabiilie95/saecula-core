using UnityEngine;

namespace Ancient.Rts
{
    // Legs that point where the body goes while the upper body points where it looks (the founder behind his guard, stepping across and back with his shield to the front). There is no
    // side-step clip, so the forward walk is played; to keep the feet from skating sideways the hips and legs are turned toward the step and the spine turned back by the same angle
    // (three bones share it), so the chest, the shield and the sword arm still face the front. The angle is set by whoever moves the body (CommanderController) and eased here.
    public partial class HumanoidBody
    {
        public float legsYaw;                                  // degrees about the vertical, positive to the right: how far the legs are turned from the chest
        float legsShown;
        public static float LegsEase = 12f;                    // how fast the turn comes and goes (per second)
        public bool legsFollow;                                // set by the leader's controller (LeaderInertia on): the knees, the feet and the foot solves point where the legs point, not where the chest does
        public float legsEase;                                 // the leader's own rate for the turn (0: LegsEase); his legs have to keep up with a cut

        // Where the legs face: the body's forward turned by the legs' turn (the leader's knees and feet follow them; everybody else's legs face the body's forward).
        // (With the pack's directional run laid over his legs, ANCIENT_PACK_LOCO, the hips it already turns are part of that turn: HumanoidBody.PackLoco.)
        Vector3 LegsForward { get { float turn = legsShown + PackHipYaw; return legsFollow && Mathf.Abs(turn) >= 0.3f ? Quaternion.AngleAxis(turn, transform.up) * transform.forward : transform.forward; } }

        void ApplyLegsTurn()
        {
            legsShown = Mathf.Lerp(legsShown, legsYaw * CombatLegsKeep - PackHipYaw, 1f - Mathf.Exp(-(legsEase > 0f ? legsEase : LegsEase) * Time.deltaTime));
            float chestFix = packBuilt ? PackChestFix(Time.deltaTime) : 0f;                       // the pack's loops turn the chest too: the spine puts the shoulders back where his stance had them
            if (Mathf.Abs(legsShown) < 0.3f && Mathf.Abs(chestFix) < 0.3f) return;
            var hips = Bone(HumanBodyBones.Hips);
            if (hips == null) return;
            Vector3 up = transform.up;
            if (Mathf.Abs(legsShown) >= 0.3f) Rotate(HumanBodyBones.Hips, up, legsShown);
            float spine = -legsShown + chestFix;
            bool upperChest = Bone(HumanBodyBones.UpperChest) != null;
            Rotate(HumanBodyBones.Spine, up, spine * (upperChest ? 0.4f : 0.5f));
            Rotate(HumanBodyBones.Chest, up, spine * (upperChest ? 0.35f : 0.5f));
            if (upperChest) Rotate(HumanBodyBones.UpperChest, up, spine * 0.25f);
        }
    }
}
