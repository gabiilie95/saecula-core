using System.Collections.Generic;
using UnityEngine;

namespace Ancient.Rts
{
    // Feet that stay over the ground. The Mixamo walk and run clips, retargeted onto these bodies, push the foot 3 to 6 cm under a flat floor at the push-off
    // (AnimationLab's attach section, "feet"), so the sole goes through the grass and the road in every stride, and on a slope the uphill foot goes in further
    // still. Once the animator has run, a foot whose sole is lower than the ground under it is lifted straight up to rest on it: a two-bone solve on the leg, the foot's
    // own turn kept. A foot above the ground is left alone (the stride is the animation's). Only while the walking loops own the legs: a lying body (a death) and
    // the work stances (HumanoidBody.Work grounds their own feet) are not touched.
    //
    // Where the sole is comes from the body's own mesh: the lowest skin of the foot bone (the heel) and of the toe bone (the ball and the toes), taken once for a mesh
    // at the bind pose and followed through any pose by the bones.
    public partial class HumanoidBody
    {
        public static bool GroundFeetOn = true, GroundTrace, GroundBodyOn = true;      // (GroundTrace: unused, kept for the lab's switch)
        public static bool FixAlways;                // the dev tools measure bodies whether or not a camera sees them (otherwise the cosmetic fixes of Ground, Stop and Carry are for bodies that are on screen)
        // The ground under a point; null is the land's (Rts/Land), with its bridges. The dev tools set a flat floor for the stage they work on.
        public static System.Func<Vector3, float> GroundHeight;
        // How much the foot's covering adds under the skin (a sandal's sole, a boot's: metres at body scale 1), and the most a foot is lifted.
        public static float SoleThickness = 0.008f, MaxLift = 0.12f;
        public static float GroundBodyMaxSpeed = 0.8f;       // the body is only brought up out of the floor while it stands (the loops under a walker never have both soles in it)

        public static bool GroundKnown => GroundHeight != null || OnFootHost.LandActive();
        public static float GroundAt(Vector3 p) => GroundHeight != null ? GroundHeight(p) : OnFootHost.LandHeight(p.x, p.z);          // (the land: Rts/OnFootHost.cs)
        // A floor this body stands on that is not the land: the founder on a wall-walk, a gate's deck or a tower's platform (CommanderController.LateUpdate sets it from where he is grounded; NaN: the land). The feet find
        // it as they find the ground, so on the walk they rest on the planks and do not sink into them at the push-off.
        public float standingOn = float.NaN;
        float FloorAt(Vector3 p) { float g = GroundAt(p); return float.IsNaN(standingOn) ? g : Mathf.Max(g, standingOn); }

        sealed class SoleSet { public Vector3 footL, toesL, footR, toesR; }
        static readonly Dictionary<Mesh, SoleSet> soleSets = new Dictionary<Mesh, SoleSet>();
        SoleSet soleSet;

        float bodyLiftHeld;                        // the body's lift of the last frame, eased (ApplyGroundBody)
        float liftHeldL, liftHeldR;                // each foot's lift of the last frame, eased out (LiftFoot)
        public static float LiftRelease = 0.6f, LiftAttack = 1.8f;    // metres a second (at full size) the lift is let go of at, and taken at
        float groundLifted;                        // the larger lift of the last frame, for the tests
        public float LastGroundLift => groundLifted;

        // The lowest points of the skin of the feet, in the frames of the foot and toe bones.
        SoleSet Soles()
        {
            if (soleSet != null) return soleSet;
            var smr = bodyRenderer;
            if (smr == null || smr.sharedMesh == null) return null;
            if (soleSets.TryGetValue(smr.sharedMesh, out soleSet)) return soleSet;
            var mesh = smr.sharedMesh;
            if (!mesh.isReadable) { soleSet = ForeignSoles(); if (soleSet != null) soleSets[mesh] = soleSet; return soleSet; }          // (a skin that cannot be read: mesh.vertices would throw every frame)
            var verts = mesh.vertices; var weights = mesh.boneWeights; var bind = mesh.bindposes; var bones = smr.bones;
            int fl = -1, tl = -1, fr = -1, trr = -1;
            Transform bfl = Bone(HumanBodyBones.LeftFoot), btl = Bone(HumanBodyBones.LeftToes), bfr = Bone(HumanBodyBones.RightFoot), btr = Bone(HumanBodyBones.RightToes);
            for (int i = 0; i < bones.Length; i++)
            {
                if (bones[i] == bfl) fl = i; else if (bones[i] == btl) tl = i; else if (bones[i] == bfr) fr = i; else if (bones[i] == btr) trr = i;
            }
            var low = new List<(float y, Vector3 local)>[4];
            for (int k = 0; k < 4; k++) low[k] = new List<(float, Vector3)>();
            for (int v = 0; v < verts.Length; v++)
            {
                int best = weights[v].boneIndex0; float bw = weights[v].weight0;
                if (weights[v].weight1 > bw) { best = weights[v].boneIndex1; bw = weights[v].weight1; }
                if (weights[v].weight2 > bw) { best = weights[v].boneIndex2; bw = weights[v].weight2; }
                if (weights[v].weight3 > bw) best = weights[v].boneIndex3;
                int k = best == fl ? 0 : best == tl ? 1 : best == fr ? 2 : best == trr ? 3 : -1;
                if (k >= 0) low[k].Add((verts[v].y, bind[best].MultiplyPoint3x4(verts[v])));
            }
            Vector3 Lowest(int k)
            {
                var l = low[k];
                if (l.Count == 0) return Vector3.zero;
                l.Sort((a, b) => a.y.CompareTo(b.y));
                int n = Mathf.Min(6, l.Count);
                Vector3 sum = Vector3.zero;
                for (int i = 0; i < n; i++) sum += l[i].local;
                return sum / n;
            }
            soleSet = new SoleSet { footL = Lowest(0), toesL = Lowest(1), footR = Lowest(2), toesR = Lowest(3) };
            soleSets[smr.sharedMesh] = soleSet;
            return soleSet;
        }

        // The height (world y) of the lowest sole point of a foot now: the heel's and the toes'.
        public float SoleHeight(bool left)
        {
            var s = Soles();
            if (s == null) return float.MaxValue;
            if (footL == null) FindFeet();
            var foot = left ? footL : footR; var toes = left ? toesL : toesR;
            if (foot == null || toes == null) return float.MaxValue;
            float thick = Sole * ScaleY;
            return Mathf.Min(foot.TransformPoint(left ? s.footL : s.footR).y, toes.TransformPoint(left ? s.toesL : s.toesR).y) - thick;
        }

        // (The legs belong to the loops, or to a stroke of work, unless another action of the whole body has them: always, since a foot is only lifted when its sole is under the ground, and
        // a body lying down has none there. It was gated by the action clips' weights, which put the lift out at once at the end of a stroke and at a fall: an 8 and a 10 cm jump of the shin.)
        bool legsFound;                            // the leg and foot bones are all known (looked for once)
        bool FindLegs()
        {
            if (legsFound) return true;
            if (animator == null) return false;
            if (hipL == null)
            {
                hipL = Bone(HumanBodyBones.LeftUpperLeg); kneeL = Bone(HumanBodyBones.LeftLowerLeg); ankleL = Bone(HumanBodyBones.LeftFoot);
                hipR = Bone(HumanBodyBones.RightUpperLeg); kneeR = Bone(HumanBodyBones.RightLowerLeg); ankleR = Bone(HumanBodyBones.RightFoot);
            }
            if (footL == null || toesL == null) FindFeet();
            legsFound = hipL != null && kneeL != null && ankleL != null && hipR != null && kneeR != null && ankleR != null && footL != null && footR != null && toesL != null && toesR != null;
            return legsFound;
        }

        // ---- who is worked on, and when
        // A body's feet are only looked at when they can be seen to matter: near the camera (BodyVisuals.FixDistance), on screen, and moving, just stopped, at work, or in the sword
        // stance (whose feet stand in the floor); not a crowd standing about, and not a walker beyond the distance. The lift is not made for the last few millimetres (a sole that is
        // 6 mm into the grass is not seen), which is most of the frames of a stride.
        public static float FeetMoveSpeed = 0.3f, FeetAfterStop = 1.5f, FootSlack = 0.006f;
        float sinceMove = 99f;                     // seconds since the body last moved
        float clearL = 1f, clearR = 1f;            // each sole's height over the ground under it at its last measure (metres); read by the stop step
        int bodyTick;
        float bodyNeed;

        bool FeetBusy()
        {
            if (speedNow > FeetMoveSpeed || InWork || Acting) return true;
            return sinceMove < FeetAfterStop;
        }

        // First, before the arms and the shield are posed on the body (they must be posed on the body where it will stand): both soles under the ground (a stance standing in
        // the floor: the sword idle's feet are 5 cm into it), the whole body comes up by the smaller of the two. Measured every fourth frame (the stance is still), held between.
        void ApplyGroundBody()
        {
            groundLifted = 0f;
            if (!GroundBodyOn || !GroundFeetOn || mounted || !GroundKnown || !FindLegs()) { bodyLiftHeld = 0f; return; }
            if ((++bodyTick & 3) == 1)
            {
                float lowL = SoleOver(true), lowR = SoleOver(false);
                bodyNeed = InWork ? 0f : Mathf.Max(0f, -Mathf.Max(lowL, lowR));          // (the smaller sink of the two: both are under, or none is)
                if (lowL == float.MaxValue || lowR == float.MaxValue) bodyNeed = 0f;
            }
            // Taken as fast as a foot's lift, let go of as slowly (a body raised at the stop and let down all at once was a 22 cm jump of the shin).
            float sc = ScaleY, dt = Time.deltaTime;
            float all = bodyNeed > bodyLiftHeld ? Mathf.Min(bodyNeed, bodyLiftHeld + LiftAttack * sc * dt) : Mathf.Max(bodyNeed, bodyLiftHeld - LiftRelease * sc * dt);
            bodyLiftHeld = Mathf.Max(0f, all);
            if (all > 0.002f && (hipsT != null || (hipsT = Bone(HumanBodyBones.Hips)) != null))
            {
                all = Mathf.Min(all, MaxLift * sc);
                hipsT.position += Vector3.up * all;
                groundLifted = all;
            }
        }

        // A sole's height over the ground under it (negative: in it), or float.MaxValue if it cannot be told. One transform read for each of the heel and the ball.
        float SoleOver(bool left)
        {
            var s = soleSet ?? Soles();
            if (s == null) return float.MaxValue;
            Vector3 heel = (left ? footL : footR).TransformPoint(left ? s.footL : s.footR), ball = (left ? toesL : toesR).TransformPoint(left ? s.toesL : s.toesR);
            return Mathf.Min(heel.y, ball.y) - Sole * ScaleY - (ikOn ? (left ? ikL.ground : ikR.ground) : FloorAt(ball));          // (the physics floor under the foot while the foot IK works: HumanoidBody.FootIk)
        }

        // Last, with the legs as the other fixes leave them: each foot that is still under the ground is lifted to it.
        void ApplyGround()
        {
            if (!GroundFeetOn || mounted || !GroundKnown) { liftHeldL = liftHeldR = 0f; return; }
            if (!FindLegs()) return;
            float dt = Time.deltaTime;
            LiftFoot(true, hipL, kneeL, ankleL, dt);
            LiftFoot(false, hipR, kneeR, ankleR, dt);
        }

        void LiftFoot(bool left, Transform hip, Transform knee, Transform ankle, float dt)
        {
            float s = ScaleY;
            float over = SoleOver(left);
            if (over == float.MaxValue) return;
            if (left) clearL = over; else clearR = over;
            // Taken at once as the sole goes under, let go of over a few frames as it comes out (a lift that chattered on and off from frame to frame shook the knee).
            float held = left ? liftHeldL : liftHeldR, want = Mathf.Max(0f, -over);
            float eased = want > held ? Mathf.Min(want, held + LiftAttack * (runW > 0.5f ? RunLiftAttack : 1f) * s * dt) : Mathf.Max(want, held - LiftRelease * s * dt);
            if (left) liftHeldL = eased; else liftHeldR = eased;
            float lift = Mathf.Min(eased, MaxLift * s) - FootSlack * (runW > 0.5f ? 0.3f : 1f) * s;          // (at a run less slack: the sole that dips at the toe-off is to come to the ground)
            if (lift <= 0f) return;
            groundLifted = Mathf.Max(groundLifted, lift);
            RaiseLeg(hip, knee, ankle, lift, 0.3f * s * FallLegsPole());          // (in a fall the knee bends where it is: HumanoidBody.FallLegs)
        }

        // The ankle straight up by `lift`, the knee bending the way it does (its pole is where it is, a little forward), the foot's own turn kept: SolveTwoBone for a weight of 1 without
        // its second look at the bones (the thigh's turn is carried to the knee and the ankle on paper, not read back from the bones, which a write has made stale), and with the lengths
        // of the two bones from the positions it reads once.
        void RaiseLeg(Transform hip, Transform knee, Transform ankle, float lift, float poleForward)
        {
            Vector3 pa = hip.position, pb = knee.position, pc = ankle.position;
            Vector3 ab = pb - pa, bc = pc - pb;
            float la = ab.magnitude, lb = bc.magnitude;
            if (la < 1e-4f || lb < 1e-4f) return;
            Quaternion keepAnkle = ankle.rotation, kneeRot = knee.rotation;
            Vector3 target = pc; target.y += lift;
            Vector3 toT = target - pa;
            float dist = Mathf.Clamp(toT.magnitude, Mathf.Abs(la - lb) + 1e-3f, la + lb - 1e-3f);
            Vector3 dirT = toT.sqrMagnitude > 1e-8f ? toT.normalized : (pc - pa).normalized;
            Vector3 bendDir = Vector3.ProjectOnPlane(pb + LegsForward * poleForward - pa, dirT);
            if (bendDir.sqrMagnitude < 1e-6f) bendDir = Vector3.ProjectOnPlane(ab, dirT);
            bendDir = bendDir.sqrMagnitude > 1e-8f ? bendDir.normalized : Vector3.Cross(dirT, Vector3.up).normalized;
            float cosA = Mathf.Clamp((la * la + dist * dist - lb * lb) / (2f * la * dist), -1f, 1f);
            Vector3 elbow = pa + dirT * (la * cosA) + bendDir * (la * Mathf.Sqrt(1f - cosA * cosA));
            Quaternion qa = Quaternion.FromToRotation(ab, elbow - pa);
            Vector3 pc2 = pa + qa * (pc - pa);                                  // the ankle where the thigh's turn takes it; the knee is at `elbow`
            Quaternion qb = Quaternion.FromToRotation(pc2 - elbow, target - elbow);
            hip.rotation = qa * hip.rotation;
            knee.rotation = qb * (qa * kneeRot);
            ankle.rotation = keepAnkle;
        }
    }
}
