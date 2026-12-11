using UnityEngine;

namespace Ancient.Rts
{
    // A hand that reaches for a point: an analytic two-bone solve on the arm (shoulder, elbow, wrist), the elbow bending toward a pole.
    // The axe and the pick are swung with both hands: the right holds the shaft (the weapon rides on it), and during the swing the left is
    // brought onto the shaft a hand's breadth above it, its fist closed, so both hands drive the tool instead of the left one flailing free.
    public partial class HumanoidBody
    {
        // Where on the held tool the second hand goes (world point), or null for a one-handed tool. Set by BodyVisuals for the axe and pick.
        public System.Func<Vector3?> secondHand;
        float leftWorkGrip;

        // Places `c` (the wrist) at `target` by turning `a` (the upper arm) and `b` (the forearm), the elbow toward `pole`; `weight` blends it.
        public static void SolveTwoBone(Transform a, Transform b, Transform c, Vector3 target, Vector3 pole, float weight)
        {
            if (weight <= 0f || a == null || b == null || c == null) return;
            Vector3 pa = a.position, pb = b.position, pc = c.position;
            Vector3 ab = pb - pa;
            float la = ab.magnitude, lb = (pc - pb).magnitude;
            if (la < 1e-4f || lb < 1e-4f) return;
            Vector3 toT = target - pa;
            float dist = Mathf.Clamp(toT.magnitude, Mathf.Abs(la - lb) + 1e-3f, la + lb - 1e-3f);
            Vector3 dirT = toT.sqrMagnitude > 1e-8f ? toT.normalized : (pc - pa).normalized;
            Vector3 toPole = pole - pa;
            Vector3 bendDir = Vector3.ProjectOnPlane(toPole, dirT);
            if (bendDir.sqrMagnitude < 1e-6f) bendDir = Vector3.ProjectOnPlane(ab, dirT);
            bendDir = bendDir.sqrMagnitude > 1e-8f ? bendDir.normalized : Vector3.Cross(dirT, Vector3.up).normalized;
            float cosA = Mathf.Clamp((la * la + dist * dist - lb * lb) / (2f * la * dist), -1f, 1f);
            Vector3 elbow = pa + dirT * (la * cosA) + bendDir * (la * Mathf.Sqrt(1f - cosA * cosA));
            // The upper bone turns, and the lower bone and the wrist go with it: where they are after that is worked out here rather than read back from bones a write has just made stale.
            Quaternion lowerRot = b.rotation;
            Quaternion qa = Quaternion.FromToRotation(ab, elbow - pa);
            if (weight < 1f) qa = Quaternion.Slerp(Quaternion.identity, qa, weight);
            Vector3 pb2 = pa + qa * ab, pc2 = pa + qa * (pc - pa);
            Quaternion qb = Quaternion.FromToRotation(pc2 - pb2, target - pb2);
            if (weight < 1f) qb = Quaternion.Slerp(Quaternion.identity, qb, weight);
            a.rotation = qa * a.rotation;
            b.rotation = qb * (qa * lowerRot);
        }

        // The left hand onto the tool, as much as the swing envelope `weight` says (called after the swing has turned the arms).
        void ReachSecondHand(float weight)
        {
            leftWorkGrip = 0f;
            if (secondHand == null || weight <= 0.01f) return;
            var target = secondHand();
            if (!target.HasValue) return;
            Transform upper = Bone(HumanBodyBones.LeftUpperArm), fore = Bone(HumanBodyBones.LeftLowerArm), wrist = Bone(HumanBodyBones.LeftHand);
            // The wrist sits a little short of the fist's middle, back along the forearm.
            Vector3 aim = target.Value - (wrist.position - fore.position).normalized * 0.07f * transform.lossyScale.y;
            Vector3 pole = upper.position - transform.up * 0.5f - transform.right * 0.35f + transform.forward * 0.1f;
            SolveTwoBone(upper, fore, wrist, aim, pole, weight);
            leftWorkGrip = weight;
        }
    }
}
