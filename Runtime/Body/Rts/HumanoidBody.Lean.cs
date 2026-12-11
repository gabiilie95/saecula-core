using UnityEngine;

namespace Ancient.Rts
{
    // A small additive lean of the spine, set by whoever moves the body (the leader's CommanderController.Inertia: into a push, a stop, a turn, a landing) and shown here after the animator, with the legs'
    // turn (HumanoidBody.Strafe). Degrees about the body's own axes, shared over the spine, the chest and the upper chest so that the legs and the feet stay where the clips put them. Zero for everybody
    // who is not the leader (nothing is done then), and zero with LeaderInertia off. Since 2026-12-10 soldiers and townsfolk near the camera write a small lean of their own here (HumanoidBody.NpcLean).
    public partial class HumanoidBody
    {
        public float leanForward;                              // degrees, positive bowing forward (into a push), negative leaning back (braking)
        public float leanSide;                                 // degrees, positive to the body's right
        public static float LeanSpine = 0.4f, LeanChest = 0.35f, LeanUpper = 0.25f;       // how the lean is shared up the back (they add to 1)

        void ApplyLean()
        {
            float leanF = leanForward + StepsLean();          // (and the hill's: HumanoidBody.FootSteps)
            if (mounted || (Mathf.Abs(leanF) < 0.05f && Mathf.Abs(leanSide) < 0.05f)) return;
            bool upper = Bone(HumanBodyBones.UpperChest) != null;
            float s = upper ? LeanSpine : LeanSpine + LeanUpper * 0.5f, c = upper ? LeanChest : LeanChest + LeanUpper * 0.5f, u = upper ? LeanUpper : 0f;
            Vector3 right = transform.right, fwd = transform.forward;          // (a turn about the forward axis tips the head to the left when positive, so the side lean is turned the other way)
            Rotate(HumanBodyBones.Spine, right, leanF * s); Rotate(HumanBodyBones.Spine, fwd, -leanSide * s);
            Rotate(HumanBodyBones.Chest, right, leanF * c); Rotate(HumanBodyBones.Chest, fwd, -leanSide * c);
            if (upper) { Rotate(HumanBodyBones.UpperChest, right, leanF * u); Rotate(HumanBodyBones.UpperChest, fwd, -leanSide * u); }
        }
    }
}
