using Ancient.Combat;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // The leader's body as it is when seen from its own eyes in a fight (Combat/FirstPersonHead.cs, docs/plans/combat-feel-formations-plan.md 5.7; the numbers are Combat/FpHeadRules.cs). Three hooks of LateUpdate, each
    // only while this body is the leader's and the eyes are the view:
    //   * ApplyEyesReaction (right after the animator): a reaction or stagger clip bends the spine, chest and neck 40% as far as it would, towards the pose the last calm frame had; the legs are not touched;
    //   * ApplyEyesHand (after the feet): the weapon hand follows the table's arc for the blow in the eye's frame (the tell, the contact and the recovery; the clip's own timing is not touched), and the arm lags a turn
    //     of the view by a degree or two;
    //   * ApplyEyesClear (last): the upper spine, the neck's base and both shoulders are held out of a sphere round the eye and a short cone in front of it by leaning the spine away by the depth they are in.
    // Cost: a few bone reads, a cross product and a rotation or two a frame for the leader's body in first person; one string test when a clip changes. Nothing for any other body.
    public partial class HumanoidBody
    {
        static readonly HumanBodyBones[] eyesChain = { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck };
        static readonly HumanBodyBones[] eyesPoints = { HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder };
        public static float[] EyesPads = { 0.02f, 0.03f, 0.03f, 0.05f, 0.05f };          // metres: how far the skin stands out from each point's bone (the keep-out is this much wider round it)

        readonly Quaternion[] eyesCalm = new Quaternion[4]; bool eyesCalmOk;
        string eyesClipSeen; bool eyesClipReaction;
        public float EyesReactionKeep = 1f;          // the share of a reaction's bend kept now (1: none playing; for the tests)
        public float EyesLeanDeg;                    // degrees the spine was leaned away this frame
        public float EyesNearest = 9f;               // metres from the eye to the nearest tracked point of the body after the clear (0.09 and under is inside the lens' near plane's reach)
        public float EyesArcShare, EyesArcS; public string EyesArcClip; public Vector3 EyesArcTarget, EyesArcHandSet; public float EyesArcReach, EyesArcArmLen;         // how far the weapon hand is taken to the table's place now, and how far through the tell or the recovery the blow is (for the tests)
        public bool EyesArcRecovering;

        bool EyesNow(out Vector3 eye, out Vector3 fwd)
        {
            eye = Vector3.zero; fwd = Vector3.forward;
            var e = OnFootHost.Eyes;
            return e != null && e.Active && !mounted && animator != null && e.Eyes(this, out eye, out fwd);
        }

        // The reaction clip playing (null: none) and how heavily; the answer for a clip's name is remembered, so the strings are looked at once for each clip.
        float EyesReactionWeight()
        {
            float best = 0f;
            for (int k = 0; k < 2; k++)
            {
                string c = ActionClip(k == 0, out float w);
                if (c == null) continue;
                if (!ReferenceEquals(c, eyesClipSeen)) { eyesClipSeen = c; eyesClipReaction = FpHeadRules.IsReaction(c); }
                if (eyesClipReaction && w > best) best = w;
            }
            return best;
        }

        void ApplyEyesReaction()
        {
            if (OnFootHost.Eyes == null || !OnFootHost.Eyes.Active || !OnFootHost.Eyes.ClearOn) { eyesCalmOk = false; EyesReactionKeep = 1f; return; }
            if (!EyesNow(out _, out _)) { eyesCalmOk = false; EyesReactionKeep = 1f; return; }
            float w = EyesReactionWeight();
            if (w <= 0.001f)
            {
                for (int i = 0; i < eyesChain.Length; i++) { var t = Bone(eyesChain[i]); if (t != null) eyesCalm[i] = t.localRotation; }
                eyesCalmOk = true; EyesReactionKeep = 1f;
                return;
            }
            EyesReactionKeep = FpHeadRules.ReactionKeep(w);
            if (!eyesCalmOk) return;
            for (int i = 0; i < eyesChain.Length; i++)
            {
                var t = Bone(eyesChain[i]);
                if (t != null) t.localRotation = Quaternion.Slerp(eyesCalm[i], t.localRotation, EyesReactionKeep);
            }
        }

        // The blow's clip, the channel it plays in, and how far through its window it is (tell 0..1 up to the contact, then the recovery 0..1).
        string EyesClipName;
        bool EyesBlow(out FpHeadRules.Arc arc, out bool recovering, out float s, out float weight)
        {
            arc = FpHeadRules.Arc.None; recovering = false; s = 0f; weight = 0f;
            for (int k = 0; k < 2; k++)
            {
                var ch = k == 0 ? upperCh : fullCh;
                string name = ActionClip(k != 0, out weight);
                if (name == null || ch == null) continue;
                arc = FpHeadRules.ArcOf(name); EyesClipName = name;
                if (arc == FpHeadRules.Arc.None) continue;
                float f;
                if (ch.phased) f = PhasedTime(ch) / Mathf.Max(0.01f, ch.pLen);
                else
                {
                    if (ch.current < 0 || ch.current >= ch.slots.Length) { arc = FpHeadRules.Arc.None; continue; }
                    var p = ch.slots[ch.current];
                    if (p.IsNull() || !p.IsValid()) { arc = FpHeadRules.Arc.None; continue; }
                    var clip = p.GetAnimationClip();
                    f = clip == null ? 0f : (float)p.GetTime() / Mathf.Max(0.01f, clip.length);
                }
                Vector3 w = OnFootHost.BlowWindow(name);
                recovering = f >= w.y;
                s = recovering ? (f - w.y) / Mathf.Max(0.01f, w.z - w.y) : (f - w.x) / Mathf.Max(0.01f, w.y - w.x);
                s = Mathf.Clamp01(s);
                return true;
            }
            arc = FpHeadRules.Arc.None;
            return false;
        }

        void ApplyEyesHand()
        {
            EyesArcShare = 0f;
            var eyes = OnFootHost.Eyes;
            if (eyes == null || !eyes.Active || !eyes.ArcsOn || !EyesNow(out Vector3 eye, out _)) return;
            var arm = Bone(HumanBodyBones.RightUpperArm); var hand = Bone(HumanBodyBones.RightHand);
            if (arm == null || hand == null) return;
            var frame = Quaternion.Euler(0f, eyes.Yaw, 0f);
            if (EyesBlow(out var kind, out bool recovering, out float s, out float weight))
            {
                float share = FpHeadRules.ArcShare(recovering, s) * Mathf.Clamp01(weight * 1.25f);          // (the action layer is 0.8 at the contact: the blow's own weight must not leave a fifth of the clip's hand in the view)
                if (share > 0.001f)
                {
                    var twist = Bone(HumanBodyBones.UpperChest) ?? Bone(HumanBodyBones.Chest);
                    if (twist != null) twist.rotation = Quaternion.AngleAxis(-FpHeadRules.BlowTwistDeg * share, Vector3.up) * twist.rotation;          // (the weapon shoulder comes round into the blow: the wrist is 0.5 m from a shoulder that stands 0.25 m behind the eyes, so the hand could not be more than 0.25 m ahead of them without it)
                    Vector3 target = eye + frame * (FpHeadRules.ArcAt(FpHeadRules.RowFor(kind), recovering, s) * ScaleY);
                    Vector3 sh = arm.position;
                    Vector3 from = hand.position - sh, to = target - sh;
                    var fore = Bone(HumanBodyBones.RightLowerArm);
                    if (fore != null && to.sqrMagnitude > 1e-4f)
                    {
                        // the clip's arm may be bent at the contact (the sword held near the body): the elbow is opened or closed so that the hand's reach from the shoulder goes the share of the way to the table's place
                        Vector3 e = fore.position, h = hand.position;
                        float la = (e - sh).magnitude, lb = (h - e).magnitude, c = (h - sh).magnitude;
                        float want = Mathf.Lerp(c, Mathf.Clamp(to.magnitude, Mathf.Abs(la - lb) + 0.02f, (la + lb) * 0.98f), share);
                        if (la > 0.05f && lb > 0.05f && Mathf.Abs(want - c) > 0.005f)
                        {
                            float cosNew = Mathf.Clamp((la * la + lb * lb - want * want) / (2f * la * lb), -1f, 1f), cosOld = Mathf.Clamp((la * la + lb * lb - c * c) / (2f * la * lb), -1f, 1f);
                            float delta = (Mathf.Acos(cosNew) - Mathf.Acos(cosOld)) * Mathf.Rad2Deg;
                            Vector3 axis = Vector3.Cross(e - sh, h - e);
                            if (axis.sqrMagnitude > 1e-6f)
                            {
                                axis.Normalize();
                                var rot = Quaternion.AngleAxis(delta, axis);
                                var was = fore.rotation;
                                fore.rotation = rot * was;
                                if (Mathf.Abs((hand.position - sh).magnitude - want) > Mathf.Abs(c - want)) fore.rotation = Quaternion.Inverse(rot) * was;          // (the other way round)
                                from = hand.position - sh;
                            }
                        }
                    }
                    if (from.sqrMagnitude > 1e-4f && to.sqrMagnitude > 1e-4f)
                        arm.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), share) * arm.rotation;
                    EyesArcTarget = target; EyesArcHandSet = hand.position; EyesArcReach = (hand.position - sh).magnitude; EyesArcArmLen = fore != null ? (fore.position - sh).magnitude + (hand.position - fore.position).magnitude : 0f;
                    EyesArcShare = share; EyesArcS = s; EyesArcRecovering = recovering; EyesArcClip = EyesClipName;
                }
            }
            float sy = eyes.SwayYaw, sp = eyes.SwayPitch;
            if (Mathf.Abs(sy) + Mathf.Abs(sp) > 0.01f)
                arm.rotation = Quaternion.AngleAxis(sy, Vector3.up) * Quaternion.AngleAxis(sp, frame * Vector3.right) * arm.rotation;
        }

        // The parts of the body as capsules for the lens (bone to bone, a radius at scale 1): the torso, the collar, the shoulders, the arms and the hands.
        static readonly HumanBodyBones[] lensA = { HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftShoulder };
        static readonly HumanBodyBones[] lensB = { HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.RightShoulder };
        public static float[] LensRadii = { 0.19f, 0.19f, 0.13f, 0.17f, 0.17f, 0.22f, 0.26f, 0.17f, 0.19f, 0.15f };          // (the garments stand out from the skin: cloak, shoulder pieces and sleeves)
        public float EyesLensPush;                   // metres the lens was moved off the body this frame (for the tests)

        // How far the lens at `eye` looking along `look` has to move off this body's own parts so that none of them in view is nearer than the near plane (Combat/FpHeadRules.LensPush).
        public Vector3 LensPushFor(Vector3 eye, Vector3 look)
        {
            Vector3 e = eye, start = eye; float s = ScaleY, near = OnFootHost.Eyes != null ? OnFootHost.Eyes.Near : 0.05f;
            for (int pass = 0; pass < 2; pass++)
            {
                float moved = 0f;
                for (int i = 0; i < lensA.Length; i++)
                {
                    var a = Bone(lensA[i]); var b = Bone(lensB[i]);
                    if (a == null || b == null) continue;
                    moved += FpHeadRules.LensPush(ref e, look, a.position, b.position, LensRadii[i] * s, near);
                }
                var hand = Bone(HumanBodyBones.RightHand); var fore = Bone(HumanBodyBones.RightLowerArm);          // (the weapon hand's own reach beyond the wrist)
                if (hand != null && fore != null) moved += FpHeadRules.LensPush(ref e, look, hand.position, hand.position + (hand.position - fore.position) * 0.7f, 0.09f * s, near);
                if (moved < 0.001f) break;
            }
            Vector3 push = (e - start) * FpHeadRules.LensFade(OnFootHost.Eyes != null ? OnFootHost.Eyes.Pitch : 0f);
            float m = push.magnitude;
            if (m > FpHeadRules.LensPushMax) push *= FpHeadRules.LensPushMax / m;
            EyesLensPush = Mathf.Min(m, FpHeadRules.LensPushMax);
            return push;
        }

        void ApplyEyesClear()
        {
            EyesLeanDeg = 0f; EyesNearest = 9f; EyesLensPush = 0f;
            var eyes = OnFootHost.Eyes;
            if (eyes == null || !eyes.Active || !eyes.ClearOn || !EyesNow(out Vector3 lens, out Vector3 fwd)) return;
            if (!eyes.IsEyesOf(this)) return;
            var neck = Bone(HumanBodyBones.Neck); var upper = Bone(HumanBodyBones.UpperChest) ?? Bone(HumanBodyBones.Chest);
            if (neck == null) return;
            float s = ScaleY, leaned = 0f;
            // The eye as the head puts it now (the lens follows it): chest and collar points are moved off by bending the upper chest, the neck's base and the shoulders by bending the neck, so that the head
            // (and the eye in it) goes away from them; the rest of the body is not turned.
            for (int iter = 0; iter < 3; iter++)
            {
                Vector3 eye = eyes.EyeRaw();
                float worst = 0.002f; Vector3 wu = Vector3.zero; int wi = -1;
                for (int i = 0; i < eyesPoints.Length; i++)
                {
                    var t = Bone(eyesPoints[i]);
                    if (t == null) continue;
                    float depth = FpHeadRules.Intrusion(t.position, eye, fwd, EyesPads[i] * s, out Vector3 push);
                    if (depth > worst) { worst = depth; wu = push; wi = i; }
                }
                if (wi < 0) break;
                var pivot = wi <= 1 && upper != null ? upper : neck;          // (the chest and the upper chest are moved off from the upper chest's joint; the neck's base and the shoulders only from the neck's)
                Vector3 lever = eye - pivot.position;
                float len = lever.magnitude;
                if (len < 0.04f) break;
                Vector3 axis = Vector3.Cross(lever, -wu);
                if (axis.sqrMagnitude < 0.01f * len * len) axis = transform.right * (Vector3.Dot(Vector3.Cross(transform.right, lever), -wu) >= 0f ? 1f : -1f);
                else axis.Normalize();
                float deg = Mathf.Min(FpHeadRules.LeanMaxDeg - leaned, worst / len * Mathf.Rad2Deg * 1.1f);
                if (deg <= 0.01f) break;
                pivot.rotation = Quaternion.AngleAxis(deg, axis) * pivot.rotation;
                leaned += deg;
            }
            EyesLeanDeg = leaned;
            Vector3 eye2 = eyes.EyeRaw();
            for (int i = 0; i < eyesPoints.Length; i++) { var t = Bone(eyesPoints[i]); if (t != null) EyesNearest = Mathf.Min(EyesNearest, Vector3.Distance(t.position, eye2)); }
            var main = Camera.main;
            if (main != null) eyes.PostLens(main.transform, this, Time.deltaTime);          // (if the camera was placed before this body was posed, the lens is cleared of the pose it will be drawn with)
        }
    }
}
