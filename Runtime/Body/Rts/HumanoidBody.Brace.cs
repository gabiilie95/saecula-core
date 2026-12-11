using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The world is solid for the leader's body (the owner, 2026-12-10: "animations ... which react to you, so if you bump into something"; stage P5 of docs/plans/anim-behaviour-audit.md, finding L2;
    // docs/plans/leader-brace.md; ANCIENT_BRACE). The LEADER only; the decisions are Combat/BraceRules.cs. Two things:
    //   * the impact: CommanderController.Brace finds that he ran into a wall and calls WallKick, which gives the reaction springs (HumanoidBody.ReactionSprings) a kick along his way: the trunk and the head go on,
    //     come back and settle. Needs ANCIENT_REACTION_SPRINGS on (it is, in play). ANCIENT_BRACE_PARTS bit 1: none.
    //   * the hand to the wall: while the controller allows it (WallBraceAllow, every frame: he stands or walks at ease with that hand empty) and nothing else has the arms (an action, work, a pose, the guard, a
    //     ladder, something held or carried, his own eyes), one sphere cast a side a frame from his middle line, a little under the shoulder, out to the side and a little forward, against the physics world the
    //     foot IK reads (IkMask; not triggers, bodies, trees or bridge rails) finds the wall's face. In the comfortable band (BraceRules.Comfortable) the near hand's weight comes in over 0.3 s: a two-bone solve
    //     of that arm puts the wrist a palm's thickness off the face, never further from the shoulder than 92% of the arm, the elbow down and back, and the hand is turned palm to the wall, fingers up and
    //     forward along it. ONE hand at a time (between two walls the nearer, the one that is out stays). The wall's place is kept in the body's own frame, so the hand slides along the wall as he walks and
    //     comes back with him when it lets go (0.25 s). In the arms pass before the fingers (ApplyHands), after the guard, the fist guard and the parry, all of which are at rest when this runs.
    //     ANCIENT_BRACE_PARTS bit 2: no hand; bit 4: the arm reaches, the hand is not turned.
    // Cosmetic and local: bones only; nothing here touches the simulation, the hit resolution, the wire or the saves. Cost: nothing for any body the controller does not allow (one comparison); the leader
    // at ease pays two sphere casts a frame, and a two-bone solve while a hand is out. Nothing allocated (the fingers' list is made once). ANCIENT_BRACE=0: none of it.
    public partial class HumanoidBody
    {
        public static bool BraceOn = Switches.Bool("ANCIENT_BRACE", true, false);
        public static int BraceParts = Switches.Int("ANCIENT_BRACE_PARTS", 0);       // (a test switch: 1 no impact reaction, 2 no hand to the wall, 4 no turn of the hand)
        public static long WallKicks, WallBraceCasts, WallBraceSolves;           // what was done (the tests count)

        struct WbSide
        {
            public float w, gap;                   // the reach's weight (0 to 1, before the ease), the wall's distance beside the shoulder at the last good cast
            public Vector3 at, n;                  // the wall point and its normal in the body's own frame
            public bool set;
            public Collider col; public bool colOk;      // the collider last judged, and the verdict (asked once a collider, not once a frame)
        }

        WbSide wbL, wbR;
        int wbAllow, wbAllowFrame = -9;
        static readonly RaycastHit[] wbHits = new RaycastHit[8];

        /// <summary>For tests: -1 the controller decides; otherwise the hands allowed whatever it says (1 the left, 2 the right).</summary>
        public int wallBraceForce = -1;
        /// <summary>Why no hand may go out now: 0 it may, 1 not allowed (the controller), 2 no rig, mounted or far, 3 an action, work or a pose, 4 the guard, 5 a ladder, something held or carried, 6 his own eyes.</summary>
        public int WallBraceBlock { get; private set; }
        public float WallBraceWeight(bool left) => left ? wbL.w : wbR.w;
        public float WallBraceGap(bool left) => left ? wbL.gap : wbR.gap;

        /// <summary>The impact: the trunk and the head go on along `dir` (the way he was going). `peak`: BraceRules.Peak. False when nothing was started.</summary>
        public bool WallKick(Vector3 dir, float peak)
        {
            if (!BraceOn || (BraceParts & 1) != 0 || peak <= 0.01f) return false;
            if (!SpringKick(dir, Mathf.Clamp01(peak), false)) return false;
            WallKicks++;
            return true;
        }

        /// <summary>From the leader's controller every frame he is played: which hands are free to go to a wall.</summary>
        public void WallBraceAllow(bool left, bool right) { wbAllow = (left ? 1 : 0) | (right ? 2 : 0); wbAllowFrame = Time.frameCount; }

        public void WallBraceReset() { wbL = default; wbR = default; wbAllow = 0; wbAllowFrame = -9; WallBraceBlock = 0; }

        // What a hand rests on and the leader runs into: the foot IK's world (FootIkRay) without its floor rules. `hand`: not a tree's bole or a bridge's rail either (the feet's own exceptions).
        static bool WallBraceSolid(Collider c, bool hand)
        {
            if (c == null || c.isTrigger || c is CharacterController || c.attachedRigidbody != null) return false;
            if (hand && OnFootHost.FeetIgnore(c)) return false;
            return !OnFootHost.IsCreature(c);          // (a man, a horse or a mule with a collider of its own is the bump's, not a wall)
        }

        /// <summary>For the leader's controller, when its move lost him his pace: the wall ahead of `feet` along `dir` (flat, unit), between his knees and his head, within `reach` of his middle. Its outward normal.</summary>
        public static bool WallAhead(Transform self, Vector3 feet, Vector3 dir, float reach, out Vector3 normal)
        {
            normal = Vector3.zero;
            const float r = 0.25f;
            int n = Physics.CapsuleCastNonAlloc(feet + Vector3.up * 0.75f, feet + Vector3.up * 1.4f, r, dir, wbHits, Mathf.Max(0.1f, reach - r), IkMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue; bool found = false;
            for (int i = 0; i < n; i++)
            {
                var h = wbHits[i];
                if (h.distance <= 0f || h.distance >= best || h.collider == null || h.collider.transform.IsChildOf(self)) continue;
                if (!BraceRules.Wall(h.normal) || Vector3.Dot(h.normal, dir) > -0.2f || !WallBraceSolid(h.collider, false)) continue;
                best = h.distance; normal = h.normal; found = true;
            }
            return found;
        }

        // The arms pass, before the fingers: see the head of this file.
        void ApplyWallBrace()
        {
            if (wbL.w <= 0f && wbR.w <= 0f && wallBraceForce < 0 && Time.frameCount - wbAllowFrame > 1) return;          // (every body but the played leader's: nothing)
            float dt = Time.deltaTime;
            int allow = !BraceOn || (BraceParts & 2) != 0 ? 0 : wallBraceForce >= 0 ? wallBraceForce : Time.frameCount - wbAllowFrame <= 1 ? wbAllow : 0;
            int block = 0;
            if (allow == 0) block = 1;
            else if (animator == null || mounted || animBand != AnimLod.Full) block = 2;
            else if (Acting || InWork || InPose) block = 3;
            else if (guardW > 0.02f || fistW > 0.02f) block = 4;
            else if (climbWeight > 0.01f || holding || holdEnv > 0.001f || workLen > 0f || raisedTool != null || aimTool != null || armCarry || carryW > 0.01f) block = 5;
            else if (EyesNow(out _, out _)) block = 6;
            WallBraceBlock = block;
            int side = 0;
            if (block == 0)
            {
                float s = ScaleY;
                int held = wbL.w > 0f && wbL.w >= wbR.w ? -1 : wbR.w > 0f ? 1 : 0;
                bool okL = (allow & 1) != 0 && WallBraceProbe(true, ref wbL, s, dt, held < 0), okR = (allow & 2) != 0 && WallBraceProbe(false, ref wbR, s, dt, held > 0);
                side = BraceRules.Side(okL, wbL.gap, okR, wbR.gap, held);
            }
            if (block == 2 || block == 6) { wbL.w = wbR.w = 0f; wbL.set = wbR.set = false; return; }          // (in the saddle, far away, in his own eyes: nothing to ease out of)
            wbL.w = BraceRules.Weight(wbL.w, side < 0, dt); wbR.w = BraceRules.Weight(wbR.w, side > 0, dt);
            if (wbL.w > 0.001f) WallBraceSolve(true, ref wbL); else wbL.set = false;
            if (wbR.w > 0.001f) WallBraceSolve(false, ref wbR); else wbR.set = false;
        }

        // One cast for one side: true when the wall's face is where a hand rests; its place is then kept (eased, in the body's frame).
        bool WallBraceProbe(bool left, ref WbSide f, float s, float dt, bool held)
        {
            Transform t = transform;
            Vector3 up = t.up, fwd = t.forward, right = t.right * (left ? -1f : 1f);
            Vector3 mid = t.position + up * ((BraceRules.ShoulderHeight - BraceRules.CastDrop) * s);
            Vector3 shoulder = t.position + up * (BraceRules.ShoulderHeight * s) + right * (BraceRules.ShoulderHalf * s);
            Vector3 dir = (right + fwd * BraceRules.CastForward).normalized;
            int n = Physics.SphereCastNonAlloc(mid, BraceRules.CastRadius * s, dir, wbHits, BraceRules.CastLength * s, IkMask, QueryTriggerInteraction.Ignore);
            WallBraceCasts++;
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var h = wbHits[i];
                if (h.distance <= 0f || h.distance >= bestD || h.collider == null || h.collider.transform.IsChildOf(t)) continue;          // (his own controller and gear: the cast starts inside them)
                best = i; bestD = h.distance;
            }
            if (best < 0) return false;
            var hit = wbHits[best];                                       // the nearest thing on that side, whatever it is: a man between him and the wall means no hand through the man
            if (hit.collider != f.col) { f.col = hit.collider; f.colOk = WallBraceSolid(hit.collider, true); }
            if (!f.colOk || !BraceRules.Wall(hit.normal) || Vector3.Dot(hit.normal, right) > -0.5f) return false;          // (a face that looks back at him from the side)
            Vector3 d = hit.point - shoulder, wrist = d + hit.normal * (BraceRules.PalmOff * s);
            if (wbArm <= 0f) WallBraceArm(s);
            float side = Vector3.Dot(d, right) / s;
            if (!BraceRules.Comfortable(side, Vector3.Dot(d, fwd) / s, Vector3.Dot(d, up) / s, wrist.magnitude / s, wbArm, held)) return false;
            Vector3 at = t.InverseTransformPoint(hit.point), nn = t.InverseTransformDirection(hit.normal);
            if (!f.set) { f.at = at; f.n = nn; f.set = true; }
            else { float k = 1f - Mathf.Exp(-BraceRules.Follow * dt); f.at = Vector3.Lerp(f.at, at, k); f.n = Vector3.Lerp(f.n, nn, k); }
            f.gap = side;
            return true;
        }

        float wbArm;                                                      // the arm's length at full size (the upper arm and the forearm), read off the rig once

        void WallBraceArm(float s)
        {
            Transform a = Bone(HumanBodyBones.LeftUpperArm), b = Bone(HumanBodyBones.LeftLowerArm), c = Bone(HumanBodyBones.LeftHand);
            float len = a != null && b != null && c != null && s > 1e-4f ? ((b.position - a.position).magnitude + (c.position - b.position).magnitude) / s : 0f;
            wbArm = len > 0.3f && len < 0.9f ? len : BraceRules.DefaultArm;
        }

        // The arm to the wall point by the weight, then the hand palm to the wall.
        void WallBraceSolve(bool left, ref WbSide f)
        {
            if (!f.set) return;
            Transform upper = Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm), fore = Bone(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm), wrist = Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            if (upper == null || fore == null || wrist == null) return;
            Transform t = transform;
            float s = ScaleY, w = BraceRules.Ease(f.w);
            Vector3 n = t.TransformDirection(f.n);
            if (n.sqrMagnitude < 1e-6f) return;
            n.Normalize();
            Vector3 sh = upper.position, to = t.TransformPoint(f.at) + n * (BraceRules.PalmOff * s) - sh;
            float arm = (fore.position - sh).magnitude + (wrist.position - fore.position).magnitude, dist = to.magnitude;
            if (dist < 1e-4f || arm < 1e-4f) return;
            Vector3 target = sh + to * (BraceRules.Reach(dist, arm) / dist);
            Vector3 pole = sh - t.up * (0.5f * s) - t.forward * (0.25f * s) + t.right * ((left ? -0.12f : 0.12f) * s);          // the elbow down and back, a little out
            SolveTwoBone(upper, fore, wrist, target, pole, w);
            WallBraceSolves++;
            if ((BraceParts & 4) != 0) return;
            // The palm: across the knuckles and along the fingers gives its face on any rig (the right hand's is fingers x (first finger - little finger); the left's the other way).
            var dg = DigitsOf(left ? Hand.Left : Hand.Right);
            Transform mid = dg[6], first = dg[3], little = dg[12];
            if (mid == null || first == null || little == null) return;
            Vector3 fingers = mid.position - wrist.position, palm = Vector3.Cross(fingers, first.position - little.position) * (left ? -1f : 1f);
            Vector3 along = Vector3.ProjectOnPlane(t.up * 0.75f + t.forward * 0.65f, n);
            if (fingers.sqrMagnitude < 1e-8f || palm.sqrMagnitude < 1e-12f || along.sqrMagnitude < 1e-4f) return;
            Quaternion turn = Quaternion.LookRotation(along, -n) * Quaternion.Inverse(Quaternion.LookRotation(fingers, palm));
            wrist.rotation = Quaternion.Slerp(Quaternion.identity, turn, w) * wrist.rotation;
        }
    }
}
