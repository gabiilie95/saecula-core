using UnityEngine;

namespace Ancient.Rts
{
    // Knees that point where the body goes. The walk and run loops run with Unity's foot IK (without it the retargeted feet skate a metre for
    // every metre walked), and when a leg is nearly straight, just before the heel comes down, that IK can swing the knee round sideways and
    // back within two or three frames (the thigh turning 28 degrees and the calf 52 in one frame, AnimationLab's jitter section). The bend of
    // the knee is smooth; only its direction flips. So after the animator, each thigh is turned about the line from hip to ankle until the
    // knee points no more than a natural few degrees off the way the body faces; the ankle stays where it was and the foot as it was turned.
    public partial class HumanoidBody
    {
        public static bool SteadyKneesOn = true;
        public static bool SteadyKneesHinge = true;      // a knee behind the hip-to-ankle line is bent back before it in its own plane, not turned round the line (off: the thigh rolls over, as before 2026-11-10)
        public static float KneeFreedom = 15f;           // degrees either way the knee may point off the body's forward before it is turned back

        Transform hipL, hipR, kneeL, kneeR, ankleL, ankleR;

        // How much of the legs the walking loops own now (actions over the whole body take it away).
        float LoopLegWeight()
        {
            if (mounted || loops == null) return 0f;
            float w = 0f;
            foreach (var l in loops) if (l.moving) w += l.weight;
            if (fullCh != null && fullCh.Active) w *= 1f - fullCh.weight;
            return Mathf.Clamp01(w);
        }

        void SteadyKnees()
        {
            if (!SteadyKneesOn || animator == null) return;
            float w = LoopLegWeight();
            if (w <= 0.01f) return;
            if (hipL == null)
            {
                hipL = Bone(HumanBodyBones.LeftUpperLeg); kneeL = Bone(HumanBodyBones.LeftLowerLeg); ankleL = Bone(HumanBodyBones.LeftFoot);
                hipR = Bone(HumanBodyBones.RightUpperLeg); kneeR = Bone(HumanBodyBones.RightLowerLeg); ankleR = Bone(HumanBodyBones.RightFoot);
            }
            Steady(hipL, kneeL, ankleL, w);
            Steady(hipR, kneeR, ankleR, w);
        }

        // The knee's direction off the hip-to-ankle line, against the body's forward, in degrees (positive: turned to the body's right).
        public static float KneeTurn(Vector3 hip, Vector3 knee, Vector3 ankle, Vector3 forward)
        {
            Vector3 axis = ankle - hip;
            if (axis.sqrMagnitude < 1e-8f) return 0f;
            axis.Normalize();
            Vector3 kneeDir = Vector3.ProjectOnPlane(knee - hip, axis), want = Vector3.ProjectOnPlane(forward, axis);
            if (kneeDir.sqrMagnitude < 1e-10f || want.sqrMagnitude < 1e-10f) return 0f;
            return Vector3.SignedAngle(want, kneeDir, axis);
        }

        void Steady(Transform hip, Transform knee, Transform ankle, float w)
        {
            if (hip == null || knee == null || ankle == null) return;
            if (KneeSeamOn) { SteadySeam(hip, knee, ankle, w); return; }          // see HumanoidBody.KneeSeam
            Vector3 h = hip.position, a = ankle.position;
            float turn = KneeTurn(h, knee.position, a, LegsForward);
            // The foot IK can leave the knee BEHIND the hip-to-ankle line: a hair behind on a leg all but straight (the heel coming down, the push-off), ten centimetres behind for a frame or
            // two as a running foot lands. Its direction then reads about 180 degrees, and the turn below rolled the whole thigh and calf over, 150 to 165 degrees about their own length, for
            // a third of every stride of the walk (measured: Dev/SmokeTestRunner.Clothes2.Fit.cs; the skin wrung at the hip and the ankle, and every garment that hangs from the thighs was
            // dragged through them: docs/plans/clothes-layer-fit-findings.md). A knee behind the line is a hinge bent the wrong way, not a leg to be turned round: it is put before the line
            // by bending it the other way in its own plane (the thigh and the calf mirrored in the line, the ankle where it was), which rolls nothing; what is left of the turn is small.
            if (SteadyKneesHinge && Mathf.Abs(turn) > 90f)
            {
                Vector3 ax = (a - h).normalized, k = knee.position, kd = k - h;
                Vector3 mirrored = 2f * Vector3.Dot(kd, ax) * ax - kd;
                var bend = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(kd, mirrored), w);
                var kneeRot = knee.rotation; var footWas = ankle.rotation;
                hip.rotation = bend * hip.rotation;
                knee.rotation = Quaternion.FromToRotation(a - k, a - (h + bend * kd)) * kneeRot;
                ankle.rotation = footWas;
                turn -= 180f * Mathf.Sign(turn);
            }
            float excess = Mathf.Sign(turn) * Mathf.Max(0f, Mathf.Abs(turn) - KneeFreedom);
            if (Mathf.Abs(excess) < 0.01f) return;
            var footRot = ankle.rotation;
            hip.rotation = Quaternion.AngleAxis(-excess * w, (a - h).normalized) * hip.rotation;
            ankle.rotation = footRot;
        }
    }
}
