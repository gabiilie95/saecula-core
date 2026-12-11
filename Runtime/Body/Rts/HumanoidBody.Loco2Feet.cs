using UnityEngine;

namespace Ancient.Rts
{
    // The feet of locomotion pass 2 (HumanoidBody.Loco2), for a body near the camera, after the animator and the knee and foot fixes and before the ground lift, the stop step and the foot IK (which
    // put a foot on the ground: here it is only held in its place on the ground and turned about the upright):
    //   * a start: the foot the step begins on (L2StartSnap) is held where it stood, by a two-bone solve on its leg, until the stride would lift it; the hold eases out over the second half of that;
    //   * a turn on the spot: while the body is drawn turning (L2TurnTick) each foot stays where it is on the ground, pointing where it pointed, and when it is turned or left too far behind it steps
    //     to its place under the body, one foot at a time, the inner foot first, a little ahead of the turn so that the two feet share the twist.
    // No casts, no allocation; a standing body that does not turn pays two reads of its ankles.
    public partial class HumanoidBody
    {
        public static float L2HoldMax = 0.6f, L2StartLift = 0.06f, L2StartLiftTime = 0.2f, L2HoldFade = 0.45f;        // seconds a start's foot is held at most; how high the other foot is lifted into its first step (metres at full size), and for how long; the share of the hold after which the held foot is let go
        // How much a foot is in the air of a step made here or by the stop step this frame (0 to 1): the foot IK, which would put a foot the clip has on the ground back on it, lets go by as much.
        float l2AirL, l2AirR;
        public static float L2TurnFeetFrom = 3f, L2TurnStepDeg = 20f, L2TurnStepDist = 0.10f, L2TurnStepTime = 0.13f, L2TurnStepLift = 0.045f, L2TurnLead = 0.5f, L2TurnLeadMax = 20f, L2TurnHome = 0.3f;

        // ---- a start's planted foot
        int l2Hold;                                             // 0 none, 1 the left, 2 the right
        bool l2HoldUsed;
        float l2HoldT;
        Vector3 l2HoldPos, l2StandL, l2StandR;
        int l2StandFrame = -10;

        // ---- the feet in a turn on the spot
        struct L2Foot { public Vector3 pos, from; public float yaw, fromYaw, t; public bool stepping, homed; }
        L2Foot l2FL, l2FR;
        bool l2TurnFeet;
        float l2TurnW;
        int l2TurnSteps;

        void ApplyL2Feet(bool near)
        {
            bool start = (l2Hold != 0 || l2HoldAsk != 0), turn = tcState == 0 && (l2TurnFeet || Mathf.Abs(l2Off) > L2TurnFeetFrom);          // (not while a turn clip waits or plays: its feet are the clip's)
            bool standing = speedNow <= StandSpeed && l2E >= 1f;
            if (!(start || turn || standing)) return;
            if (!near || mounted || L2Leader || animBand != AnimLod.Full || InWork || climbWeight > 0.01f || !FindLegs()) { l2Hold = 0; l2HoldAsk = 0; l2TurnFeet = false; l2TurnW = 0f; l2StandFrame = -10; return; }
#if UNITY_EDITOR
            long t0 = L2Timed ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
#endif
            float s = ScaleY, dt = Time.deltaTime * LocalTime;
            if (start) L2StartHold(s, dt);
            if (turn) L2TurnFeet(s, dt);
            // Where the feet stand, for the start that may come (the frame before it: the pose a start has already begun to move is no place to hold a foot).
            if (standing && !l2TurnFeet && l2Hold == 0) { l2StandL = toesL.position; l2StandR = toesR.position; l2StandFrame = Time.frameCount; }
#if UNITY_EDITOR
            if (L2Timed) { L2Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; L2TimedCalls++; }
#endif
        }

        void L2StartHold(float s, float dt)
        {
            if (l2HoldAsk != 0)
            {
                // (asked this frame by the legs; the feet's places are last frame's, or the frame's before when a level skipped one)
                if (Time.frameCount - l2StandFrame <= 3) { l2Hold = l2HoldAsk; l2HoldT = 0f; l2HoldUsed = false; l2HoldPos = l2Hold == 1 ? l2StandL : l2StandR; }
                l2HoldAsk = 0;
            }
            if (l2Hold == 0) return;
            l2HoldT += dt;
            float u = Mathf.Repeat(phase - l2HoldFrom, 1f) / l2HoldSpan;
            if (l2HoldUsed || u >= 1f) { l2HoldUsed = true; u = 1f; }          // (the step has gone round past it: the hold is over for this start)
            bool lifting = l2HoldT < L2StartLiftTime;
            if ((u >= 1f && !lifting) || l2HoldT > L2HoldMax || speedNow < 0.3f || backward || Acting) { l2Hold = 0; return; }
            bool left = l2Hold == 1;
            if (u < 1f)
            {
                // Held for the first part; then let go to where the stride has it, a hand's breadth or two ahead (while the stance faded out, the stride's own planted foot was carried forward with the
                // body): eased, and lifted on the way as a foot leaving the ground is, so that it neither slides there nor jumps.
                Transform hip = left ? hipL : hipR, knee = left ? kneeL : kneeR, ankle = left ? ankleL : ankleR;
                float g = Mathf.InverseLerp(L2HoldFade, 1f, u), w = 1f - Mathf.SmoothStep(0f, 1f, g);
                Vector3 anim = ankle.position, off = anim - (left ? toesL : toesR).position;          // (the ball of the foot is what stays: the heel comes up as he goes over it)
                var keep = ankle.rotation;
                SolveTwoBone(hip, knee, ankle, new Vector3(l2HoldPos.x + off.x, anim.y, l2HoldPos.z + off.z), knee.position + LegsForward * 0.3f * s, w);
                ankle.rotation = keep;
                if (g > 0f)
                {
                    float air = Mathf.Sin(g * Mathf.PI);
                    if (left) l2AirL = Mathf.Max(l2AirL, air); else l2AirR = Mathf.Max(l2AirR, air);
                    RaiseLeg(hip, knee, ankle, air * L2StartLift * 0.7f * s, 0.3f * s);
                }
            }
            if (lifting)
            {
                // The other foot is lifted into its first step: the stride fades in from a stance that has it on the ground, and it was dragged along it for the first frames.
                float air = Mathf.Sin(l2HoldT / L2StartLiftTime * Mathf.PI);
                if (left) l2AirR = Mathf.Max(l2AirR, air); else l2AirL = Mathf.Max(l2AirL, air);
                RaiseLeg(left ? hipR : hipL, left ? kneeR : kneeL, left ? ankleR : ankleL, air * L2StartLift * s, 0.3f * s);
            }
        }

        void L2TurnFeet(float s, float dt)
        {
            bool can = speedNow <= L2TurnStandBelow && !Acting && l2Hold == 0 && !backward && guardW <= 0.02f;
            float visYaw = l2Yaw;
            if (!l2TurnFeet)
            {
                if (!can) return;
                l2TurnFeet = true; l2TurnW = 1f;
                // (a foot the stop step is holding is taken over where it is held: the turn's feet do the same job, and step it home)
                l2FL = new L2Foot { pos = stopL.held ? (stopL.ball + ankleL.position - toesL.position) : ankleL.position, yaw = visYaw };
                l2FR = new L2Foot { pos = stopR.held ? (stopR.ball + ankleR.position - toesR.position) : ankleR.position, yaw = visYaw };
                stopL.held = stopR.held = false; stopL.arc = stopR.arc = false;
            }
            bool turning = Mathf.Abs(l2Off) > 0.5f || Mathf.Abs(l2YawVel) > 5f;
            if (!can) l2TurnW = Mathf.MoveTowards(l2TurnW, 0f, dt / 0.1f);          // off he goes, or a blow: the feet are let go
            if (l2TurnW <= 0f) { l2TurnFeet = false; return; }
            Vector3 up = transform.up, root = transform.position;
            Vector3 homeL = ankleL.position, homeR = ankleR.position;
            // A foot that is turned or left too far from its place steps to it; one at a time, the foot on the inside of the turn first. Once the turn is over, whatever is left is stepped out.
            float lead = turning ? Mathf.Clamp(l2YawVel * L2TurnStepTime * L2TurnLead, -L2TurnLeadMax, L2TurnLeadMax) : 0f;
            if (turning) l2FL.homed = l2FR.homed = false;
            if (can && !l2FL.stepping && !l2FR.stepping)
            {
                float sl = L2Score(ref l2FL, homeL, visYaw, s), sr = L2Score(ref l2FR, homeR, visYaw, s);
                if (turning)
                {
                    if (Mathf.Max(sl, sr) >= 1f) { if (sl + (l2YawVel < 0f ? 0.15f : 0f) >= sr + (l2YawVel > 0f ? 0.15f : 0f)) L2Step(ref l2FL); else L2Step(ref l2FR); }
                }
                else
                {
                    // The turn is over: each foot that is not where the stance has it takes one step home (one: a lively stance moves its feet, and they are not to be chased), then the hold fades out.
                    if (l2FL.homed || sl < L2TurnHome) sl = 0f;
                    if (l2FR.homed || sr < L2TurnHome) sr = 0f;
                    if (sl > 0f && sl >= sr) { L2Step(ref l2FL); l2FL.homed = true; }
                    else if (sr > 0f) { L2Step(ref l2FR); l2FR.homed = true; }
                    else { l2TurnW = Mathf.MoveTowards(l2TurnW, 0f, dt / 0.15f); if (l2TurnW <= 0f) { l2TurnFeet = false; return; } }
                }
            }
            l2AirL = Mathf.Max(l2AirL, L2Place(ref l2FL, hipL, kneeL, ankleL, homeL, root, up, visYaw, lead, s, dt));
            l2AirR = Mathf.Max(l2AirR, L2Place(ref l2FR, hipR, kneeR, ankleR, homeR, root, up, visYaw, lead, s, dt));
        }

        // How far a foot is from where the body has it now: 1 is a step's worth (L2TurnStepDeg of turn or L2TurnStepDist of ground).
        float L2Score(ref L2Foot f, Vector3 home, float visYaw, float s)
        {
            float dx = home.x - f.pos.x, dz = home.z - f.pos.z;
            return Mathf.Max(Mathf.Abs(Mathf.DeltaAngle(f.yaw, visYaw)) / L2TurnStepDeg, Mathf.Sqrt(dx * dx + dz * dz) / (L2TurnStepDist * s));
        }

        void L2Step(ref L2Foot f) { f.stepping = true; f.t = 0f; f.from = f.pos; f.fromYaw = f.yaw; l2TurnSteps++; }

        float L2Place(ref L2Foot f, Transform hip, Transform knee, Transform ankle, Vector3 home, Vector3 root, Vector3 up, float visYaw, float lead, float s, float dt)
        {
            float lift = 0f, air = 0f;
            if (f.stepping)
            {
                f.t += dt / L2TurnStepTime;
                float u = Mathf.Clamp01(f.t), e = u * u * (3f - 2f * u);
                // It lands a little ahead of the turn (where the body will have it when the other foot has stepped too).
                Vector3 land = lead == 0f ? home : root + Quaternion.AngleAxis(lead, up) * (home - root);
                f.pos = new Vector3(Mathf.Lerp(f.from.x, land.x, e), 0f, Mathf.Lerp(f.from.z, land.z, e));
                f.yaw = Mathf.LerpAngle(f.fromYaw, visYaw + lead, e);
                air = Mathf.Sin(u * Mathf.PI);
                lift = air * L2TurnStepLift * s;
                if (u >= 1f) f.stepping = false;
            }
            float twist = Mathf.DeltaAngle(visYaw, f.yaw) * l2TurnW;          // how far the foot points off where the body has it
            Vector3 anim = ankle.position;
            var keep = ankle.rotation;
            Vector3 pole = knee.position + Quaternion.AngleAxis(twist * 0.5f, up) * LegsForward * (0.3f * s);
            SolveTwoBone(hip, knee, ankle, new Vector3(f.pos.x, anim.y + lift, f.pos.z), pole, l2TurnW);
            ankle.rotation = Mathf.Abs(twist) > 0.05f ? Quaternion.AngleAxis(twist, up) * keep : keep;
            return air * l2TurnW;
        }
    }
}
