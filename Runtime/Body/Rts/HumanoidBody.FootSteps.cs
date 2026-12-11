using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Stairs and slopes for the leader's feet (Combat/FootSteps.cs; ANCIENT_FOOT_STEPS; stage G3 of docs/plans/combat-feel-formations-plan.md). Only the leader's body (legsFollow) and the Full level of the foot IK:
    //   * the stride: a slope over 8 degrees (the controller's footSlope) or a stair at a walk (one tread a step: the edges the ball of each foot crosses give the tread) shortens the stride the gait plays (stepK);
    //     the legs follow it: the ankle's reach from the hip along the way he goes is scaled by stepK after the clip, so the planted foot does not slide for the shorter step (stride warping);
    //   * the lean into a hill: a small additive lean of the back (HumanoidBody.Lean);
    //   * the third cast (mid-sole, HumanoidBody.FootIk) and the swing foot's arc are in the foot IK's probe and leg, switched by StepsOn.
    // Cosmetic and local; nothing here touches the hit resolution, the wire or the saves. ANCIENT_FOOT_STEPS_PARTS: a test switch (1 no stride warp, 2 the old smoothed swing lift, 4 no mid-sole and chord, 8 no lean, 16 no cadence lock).
    public partial class HumanoidBody
    {
        public static int StepsParts = Switches.Int("ANCIENT_FOOT_STEPS_PARTS", 0);
        public float footSlope;                                  // degrees, positive uphill: set by the leader's controller (CommanderController.Slope)
        public static long StepsCasts, StepsEdges;               // what was done (the tests count)

        bool StepsOn => FootSteps.On && legsFollow;
        public bool FootStepsActive => ikOn && StepsOn;
        public float StepStrideK => stepK;
        public bool OnStairs => stairRingN >= 2 && Time.time - stairEdgeT < 0.9f;
        public float StairTread => OnStairs ? stairTread : 0f;

        float stepK = 1f, slopeLean, slopeLeanVel;
        readonly float[] stairRing = new float[6];
        int stairRingN, stairRingI;
        float stairEdgeT = -9f, stairTread;
        Vector2 stairEdgeAt;

        // The stride the gait plays (metres a cycle) for the clip's own `stride` at `speed`: shorter on a slope, and at a walk on stairs two treads. The share is eased (stepK).
        float StepsStride(float stride, float speed, float dt)
        {
            if (!StepsOn) { stepK = 1f; return stride; }
            float target = FootSteps.StrideScale(footSlope);
            if ((StepsParts & 16) == 0 && OnStairs && speed <= PaceWalkOut + 0.4f) target = Mathf.Min(target, FootSteps.TreadK(stairTread, stride));
            stepK = dt > 0f ? Mathf.MoveTowards(stepK, target, 1.5f * dt) : target;
            return stride * stepK;
        }

        // The lean the hill gives (degrees, positive forward), eased; added to the controller's in ApplyLean.
        float StepsLean()
        {
            float target = StepsOn && (StepsParts & 8) == 0 ? FootSteps.Lean(footSlope) : 0f, dt = Time.deltaTime;
            if (dt <= 0f) return slopeLean;
            slopeLean = Mathf.SmoothDamp(slopeLean, target, ref slopeLeanVel, 0.3f, Mathf.Infinity, dt);
            if (target == 0f && Mathf.Abs(slopeLean) < 0.01f) { slopeLean = 0f; slopeLeanVel = 0f; }
            return slopeLean;
        }
        public float StepsLeanNow => slopeLean;

        // An edge of a tread crossed by the ball of a foot (the ground under it jumped): two edges a tread apart, within a second of each other, make stairs; the tread is the median spacing of the last six.
        void StepsEdge(Vector3 ball)
        {
            float now = Time.time;
            var p = new Vector2(ball.x, ball.z);
            StepsEdges++;
            if (now - stairEdgeT > 1.5f) { stairRingN = 0; stairRingI = 0; }
            else if (stairEdgeT > 0f)
            {
                float d = (p - stairEdgeAt).magnitude;
                if (FootSteps.IsTread(d))
                {
                    stairRing[stairRingI] = d; stairRingI = (stairRingI + 1) % stairRing.Length; if (stairRingN < stairRing.Length) stairRingN++;
                    stairTread = Median(stairRing, stairRingN);
                }
            }
            stairEdgeAt = p; stairEdgeT = now;
        }

        static readonly float[] medBuf = new float[6];
        static float Median(float[] a, int n)
        {
            for (int i = 0; i < n; i++) medBuf[i] = a[i];
            System.Array.Sort(medBuf, 0, n);
            return (medBuf[(n - 1) / 2] + medBuf[n / 2]) * 0.5f;
        }

        // How far the stride's warp takes a foot's cast points (flat, along the way he goes): the ankle's reach from the hip, scaled by stepK. Zero when the stride is the clip's.
        Vector3 StepsWarpVec(bool left)
        {
            if ((StepsParts & 1) != 0) return default;
            Vector2 land = left ? ikL.landV : ikR.landV;
            Vector3 v = new Vector3(land.x, 0f, land.y);
            if (stepK > 0.999f) return v;
            Transform hip = left ? hipL : hipR, ankle = left ? ankleL : ankleR;
            Vector3 fwd = LegsForward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) return v;
            fwd.Normalize();
            return v + fwd * (Vector3.Dot(ankle.position - hip.position, fwd) * (stepK - 1f));
        }

        // After the clip and the other leg fixes, before the foot IK: each ankle's reach along the way he goes is scaled by stepK (the shorter stride the gait plays), so a planted foot stays where it is for
        // the shorter step; the foot's own angles are kept.
        void StepsWarpEnd()
        {
            if (!ikOn || !StepsOn || (StepsParts & 1) != 0) return;
            float s = ScaleY;
            StepsWarpLeg(true, hipL, kneeL, ankleL, s);
            StepsWarpLeg(false, hipR, kneeR, ankleR, s);
        }

        void StepsWarpLeg(bool left, Transform hip, Transform knee, Transform ankle, float s)
        {
            Vector3 v = StepsWarpVec(left);
            if (v.sqrMagnitude < 1e-8f) return;
            var keep = ankle.rotation;
            SolveTwoBone(hip, knee, ankle, ankle.position + v, knee.position + LegsForward * (0.3f * s), 1f);
            ankle.rotation = keep;
        }

        // The sole's chord and edge (the foot IK's probe and recast): the ground under the heel, the mid-sole and the ball, whether the sole spans an edge, and then the normal it is turned to.
        void StepsSole(ref IkLeg f, Vector3 heel, Vector3 ball, float s)
        {
            f.edge = FootSteps.IsEdge(f.gHeel, f.gMid, f.gBall, s);
            if (!f.edge || (StepsParts & 4) != 0) return;
            Vector3 d = ball - heel; d.y = 0f;
            float len = d.magnitude;
            if (len < 1e-3f) return;
            d /= len;
            float pitch = FootSteps.ChordPitch(0f, (f.gBall - f.gHeel) / s, len / s) * Mathf.Deg2Rad;          // (the rise from heel to ball, at full size)
            f.normal = (Vector3.up * Mathf.Cos(pitch) - d * Mathf.Sin(pitch)).normalized;
        }

        // The third cast and the ground ahead (from the foot IK's probe, when the ground under a foot was cast): the mid-sole, the edge a ball crosses (stairs), and for a swing foot the ground a tenth of a second on.
        void FootStepsProbe(bool left, ref IkLeg f, Vector3 hC, Vector3 bC, float top, float rootY, float s)
        {
            Vector3 nM = f.normal, nA = f.normal;
            FootIkRay((hC + bC) * 0.5f, top, rootY, s, out f.gMid, ref nM);
            StepsCasts++;
            float now = Time.time;
            if (f.prevBallSet && now - f.prevBallT < 0.1f && Mathf.Abs(f.gBall - f.prevBallG) >= FootSteps.EdgeJump * s) StepsEdge(bC);
            f.prevBallG = f.gBall; f.prevBallT = now; f.prevBallSet = true;
            f.hasAhead = false;
            float fv = Mathf.Sqrt(f.vx * f.vx + f.vz * f.vz);
            if (f.w < 0.5f && fv > 0.3f * s && (StepsParts & 2) == 0)
            {
                float lead = Mathf.Min(0.09f * fv, 0.4f * s);
                Vector3 a = bC + new Vector3(f.vx, 0f, f.vz) * (lead / fv);
                FootIkRay(a, top, rootY, s, out f.gAhead, ref nA);
                f.hasAhead = true;
                StepsCasts++;
            }
            StepsSole(ref f, hC, bC, s);
            StepsLand(ref f, hC, bC, s);
        }

        // The foot's landing: while it swings, a sole that spans an edge is moved along itself (forward over a lower tread, back over one) so that it lands wholly on the higher tread; held while it is down, eased back when there is no edge.
        void StepsLand(ref IkLeg f, Vector3 hC, Vector3 bC, float s)
        {
            if ((StepsParts & 32) != 0) { f.landV = default; return; }
            float dt = Time.deltaTime;
            if (f.w >= 0.5f || dt <= 0f) return;
            float fv = Mathf.Sqrt(f.vx * f.vx + f.vz * f.vz);
            if (fv < 0.5f * s && Mathf.Min(Mathf.Min(hC.y - f.gHeel, bC.y - f.gBall), (hC.y + bC.y) * 0.5f - f.gMid) - Sole * s < 0.02f * s) return;          // (down and still: it stays where it came down)
            Vector3 d = bC - hC; d.y = 0f;
            float len = d.magnitude;
            if (len < 1e-3f) return;
            d /= len;
            float need = f.edge ? FootSteps.LandNeed(f.gHeel, f.gMid, f.gBall, len, s) : 0f;
            if (need != 0f) f.landV = Vector2.MoveTowards(f.landV, f.landV + new Vector2(d.x, d.z) * need, 1.2f * s * dt);
            else f.landV = Vector2.MoveTowards(f.landV, Vector2.zero, 0.25f * s * dt);
            float max = FootSteps.LandMax * s;
            if (f.landV.sqrMagnitude > max * max) f.landV = f.landV.normalized * max;
        }

        void FootStepsRecast(ref IkLeg f, Vector3 heel, Vector3 ball, float top, float rootY, float s)
        {
            Vector3 nM = f.normal;
            FootIkRay((heel + ball) * 0.5f, top, rootY, s, out f.gMid, ref nM);
            StepsCasts++;
            StepsSole(ref f, heel, ball, s);
        }
    }
}
