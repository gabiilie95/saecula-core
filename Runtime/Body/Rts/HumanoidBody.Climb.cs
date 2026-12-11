using UnityEngine;

namespace Ancient.Rts
{
    // A person on a ladder: after the animator has run, both hands are put on the rungs above and both feet on the rungs below, one limb at a time in turn, a hand and
    // the foot across from it moving together, each holding its rung for a metre of the climb before it takes the next but one. The body leans a little in.
    // There is no climbing animation in the library; the stance is the idle one with the arms and legs put where the rungs are.
    public partial class HumanoidBody
    {
        int climbFrame = -10;
        float climbWeight, climbBodyY;
        Vector3 climbFoot, climbOut;

        // Called every frame the person is on the ladder: the foot of its rails on the face of the wall, the level direction out from the wall, the height of his feet.
        public void Climb(Vector3 ladderFoot, Vector3 outward, float feetY)
        {
            climbFrame = Time.frameCount;
            climbFoot = ladderFoot; climbOut = outward; climbBodyY = feetY;
        }

        public bool OnLadder => climbWeight > 0.5f;

        const float RungFirst = 0.4f, RungStep = 1.0f;

        // How high a limb's hold is: it keeps a rung while the body climbs most of a step, then takes the next but one.
        static float Hold(float rel, float phase)
        {
            float p = rel / RungStep + phase;
            int n = Mathf.FloorToInt(p);
            float f = p - n, m = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, f));
            return (n + m) * RungStep;
        }

        void ApplyClimb()
        {
            bool on = climbFrame >= Time.frameCount - 1;
            climbWeight = Mathf.MoveTowards(climbWeight, on ? 1f : 0f, Time.deltaTime * 6f);
            if (climbWeight <= 0.001f || animator == null) return;
            float w = climbWeight;
            Vector3 along = Vector3.Cross(Vector3.up, climbOut);
            Vector3 right = transform.right;
            float baseY = climbFoot.y + RungFirst, rel = climbBodyY - baseY;
            Rotate(HumanBodyBones.Spine, right, 7f * w);
            Rotate(HumanBodyBones.Chest, right, 4f * w);
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                Vector3 across = along * (left ? 1f : -1f);                              // he faces the wall, so his left is along the wall one way, his right the other
                // Hands: shoulder height and above; feet: on the rungs below, the diagonal pair together (left hand with right foot).
                float handY = baseY + 1.5f + Hold(rel, left ? 0f : 0.5f);
                float footY = baseY + 0.5f + Hold(rel, left ? 0.5f : 0f);
                Vector3 hand = climbFoot + climbOut * 0.1f + across * 0.3f; hand.y = handY;
                Vector3 foot = climbFoot + climbOut * 0.2f + across * 0.17f; foot.y = footY + 0.09f;
                var shoulder = Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                var elbow = Bone(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                var wrist = Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                if (shoulder != null && elbow != null && wrist != null)
                    SolveTwoBone(shoulder, elbow, wrist, hand, shoulder.position - Vector3.up * 0.6f + across * 0.5f, w);
                var hip = Bone(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                var knee = Bone(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                var ankle = Bone(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                if (hip != null && knee != null && ankle != null)
                    SolveTwoBone(hip, knee, ankle, foot, hip.position + climbOut * -0.6f + across * 0.15f - Vector3.up * 0.2f, w);
            }
        }
    }
}
