using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The motion capture corrected to the world (job ik1; the owner, 2026-11-21: "can we still keep IK in there?"). The MoCap Online set (HumanoidBody.MocapSet) plays the capture as it was shot, for a body that
    // moves at a pace the capture was not made for, so a foot on the ground slides a hand's breadth a metre and the thighs do not point where he goes in a cut. For the leader (legsFollow: soldiers and townsfolk are off for this release, the runfeel slide numbers were worse with it), near the camera at the Full level
    // (the foot IK's own gate: HumanoidBody.FootIk), after the animator and the old fixes, before the foot IK puts the soles on the ground, three layers, each a two-bone solve or a yaw of the hips:
    //   * foot lock    a foot is DOWN when its sole is within a few centimetres of the lowest either foot has been lately (hysteresis: down from 0.75 planted, up under 0.4). At the strike the ball of the foot and its yaw
    //                  are taken (as the clip has them, stride-warped) and pinned in the world, blended in over 0.06 s, until the clip lifts it, then blended out over 0.05 s; the leg is solved to the pin (the knee
    //                  forward, the reach held under 99.5 per cent of the leg). A pin more than 25 cm (at full size) from where the clip has the foot is let go (a knockback, a teleport, a turn on the spot).
    //   * stride warp  the pace the clip's planted foot really travels at, measured from the clip's own pose (online, so a blend of loops is its own blend), against the body's real speed: the swing foot's
    //                  distance along the way he goes from the pelvis is scaled by that ratio (held to 0.85 to 1.2), so the foot lands where the real pace needs it and the lock has little to correct.
    //   * hips         the thighs' line is turned to the way he moves (a leader whose legs follow: the controller's own turn is eased and the capture's hips twist about it), up to 60 degrees, the spine turned back
    //                  by the same so the chest keeps facing; on the eight-way rings the clip's own heading (measured, a strafe is 50 degrees off forward) is made up to the real one.
    // Why online and not a table baked from each clip: the pose the legs have is a blend of up to three loops (the start, the stop and the rings add more), so a window baked for one clip is wrong for the blend; the
    // sole's height against the lowest lately and its own pace come from the pose that is really there, with no table to keep and no memory per clip. Cosmetic and local; no cast, no allocation. Cost: two reads of
    // the sole, two solves, a handful of vector sums for a near figure (the smoke section mocapik measures it). ANCIENT_MOCAP_IK=0: nothing here runs and the set's numbers stand (the owner-accepted limits).
    public static class MocapIk
    {
        public static bool On = Switches.Bool("ANCIENT_MOCAP_IK", true, false);          // on in play, off in a batch run unless 1
        public static bool Lock = Switches.Raw("ANCIENT_MOCAP_IK_LOCK") != "0", Warp = Switches.Raw("ANCIENT_MOCAP_IK_WARP") != "0", Hips = Switches.Raw("ANCIENT_MOCAP_IK_HIPS") != "0";
        public static float MinSpeed = 0.5f, DownIn = 0.75f, DownOut = 0.4f, FadeIn = 0.06f, FadeOut = 0.05f, DropError = 0.25f, MaxReach = 0.995f, YawMax = 45f, AccelMax = 2.5f, TurnRelease = 150f;
        public static float WarpMin = 0.85f, WarpMax = 1.2f, WarpTau = 0.15f, HipMax = 60f, HipShare = 1.0f, HipDead = 3f, HipMinSpeed = 1.2f;
        public static long Ticks, Calls, Solves;          // Stopwatch ticks and calls of the feet and hips (editor: the smoke section measures the cost)
        public static bool Timed;
    }

    public partial class HumanoidBody
    {
        struct MiFoot { public bool down, pinned; public float x, z, yaw, w, p, err; public Vector3 prevAnim; public bool havePrev; }
        MiFoot miL, miR;
        float miBaseL = float.NaN, miBaseR = float.NaN, miWarp = 1f, miHipFix, miHipPrevYaw = float.NaN;
        Vector3 miPrevPos, miVel, miVelRaw; bool miHavePos; float miYawPrev = float.NaN, miTurnRate, miSpeedPrev, miAccel;
        bool miPacing; float miBias, miLateErr; bool miLateOk;          // what the later fixes undo of the hips' turn (measured at the end of the frame, fed back the next)
        float cRingResid;                       // degrees the real way he goes is off the ring clips' own heading (set in CombatLocoTick; 0 with the switch off)
        public float MocapIkLock(bool left) => left ? miL.w : miR.w;
        public float MocapIkWarp => miWarp;
        public float MocapIkHipFix => miHipFix;

        // The way the body goes, from where it was last frame (the unit vector and the pace); false for a body that is not moving or has been put somewhere else.
        bool MiVelocity(float dt)
        {
            Vector3 p = transform.position;
            bool ok = miHavePos && dt > 1e-4f;
            Vector3 v = ok ? (p - miPrevPos) / dt : Vector3.zero; v.y = 0f;
            miPrevPos = p; miHavePos = true;
            if (!ok || v.magnitude > 14f) { miAccel = 0f; miSpeedPrev = 0f; miVel = miVelRaw = Vector3.zero; miYawPrev = float.NaN; return false; }
            miVelRaw = v;
            float sp = v.magnitude; miAccel = Mathf.Lerp(miAccel, (sp - miSpeedPrev) / dt, 1f - Mathf.Exp(-dt / 0.1f)); miSpeedPrev = sp;
            float yaw = transform.eulerAngles.y;
            miTurnRate = float.IsNaN(miYawPrev) ? 0f : Mathf.Abs(Mathf.DeltaAngle(miYawPrev, yaw)) / dt; miYawPrev = yaw;
            miVel = Vector3.Lerp(miVel, v, 1f - Mathf.Exp(-dt / 0.03f));
            return true;
        }

        // The ring clips' mean heading (the weights of the loops that play) against the way he goes: the turn the lower body still needs.
        void MiRingResidual(CombatClips.LocoSet set, float heading, int nw, int nr)
        {
            cRingResid = 0f;
            if (!MocapIk.On || !MocapIk.Hips || !set.directional) return;
            float sx = 0f, sz = 0f, sw = 0f;
            for (int i = 0; i < nw; i++) { float w = cW[1 + i]; if (w <= 0f) continue; float h = set.walk[i].heading * Mathf.Deg2Rad; sx += Mathf.Sin(h) * w; sz += Mathf.Cos(h) * w; sw += w; }
            for (int i = 0; i < nr; i++) { float w = cW[1 + nw + i]; if (w <= 0f) continue; float h = set.run[i].heading * Mathf.Deg2Rad; sx += Mathf.Sin(h) * w; sz += Mathf.Cos(h) * w; sw += w; }
            for (int i = 0; i < set.guard.Length; i++) { float w = cW[1 + nw + nr + i]; if (w <= 0f) continue; float h = set.guard[i].heading * Mathf.Deg2Rad; sx += Mathf.Sin(h) * w; sz += Mathf.Cos(h) * w; sw += w; }
            if (sw < 0.01f || sx * sx + sz * sz < 1e-6f) return;
            cRingResid = Mathf.Clamp(Mathf.DeltaAngle(Mathf.Atan2(sx, sz) * Mathf.Rad2Deg, heading), -MocapIk.HipMax, MocapIk.HipMax);
        }

        // The thighs' line turned to the way he moves, the spine back by the same (called after the legs' turn by hand, ApplyLegsTurn). A leader whose legs follow (the set's eight-way rings and the walks alike).
        void ApplyMocapIkHips()
        {
            float dt = Time.deltaTime;
            if (!MocapIk.On) { miHipFix = 0f; miHavePos = false; cRingResid = 0f; miBias = 0f; miLateOk = false; return; }
            if (miLateOk) miBias = Mathf.Clamp(miBias + miLateErr * 0.3f, -20f, 20f); else miBias *= 0.8f;          // (the error left after the fixes that came after: integrated)
            miLateOk = false;
            bool vel = MiVelocity(dt);                         // (every frame, or the pace of the next one is wrong)
            float goal = 0f;
            if (MocapIk.On && MocapIk.Hips && legsFollow && vel && !mounted && !InWork && animator != null)
            {
                float v = miVel.magnitude, gate = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(MocapIk.HipMinSpeed * 0.6f, MocapIk.HipMinSpeed * 1.6f, v)) * (1f - Mathf.Clamp01(ActionWeight));
                if (gate > 0f)
                {
                    Transform tl = Bone(HumanBodyBones.LeftUpperLeg), tr = Bone(HumanBodyBones.RightUpperLeg), hips = Bone(HumanBodyBones.Hips);
                    if (tl != null && tr != null && hips != null)
                    {
                        Vector3 line = tr.position - tl.position; line.y = 0f;
                        if (line.sqrMagnitude > 1e-4f)
                        {
                            float hipYaw = Mathf.Atan2(-line.z, line.x) * Mathf.Rad2Deg;          // (the forward of the thighs' line: the right-hand line turned a quarter to the front)
                            float travel = Mathf.Atan2(miVelRaw.x, miVelRaw.z) * Mathf.Rad2Deg + (backward ? 180f : 0f);
                            float plain = 1f - Mathf.Clamp01(cShare);                        // (a ring's own clips step the way he goes: its residual is what is left)
                            float err = Mathf.DeltaAngle(hipYaw, travel) * plain + cRingResid * cShare;
                            float tot = err + miBias * plain;
                            tot -= Mathf.Clamp(tot, -MocapIk.HipDead, MocapIk.HipDead);          // (the capture's own hip twist inside the dead zone is its look and is left)
                            goal = Mathf.Clamp(tot, -MocapIk.HipMax, MocapIk.HipMax) * MocapIk.HipShare * gate;
                        }
                    }
                }
            }
            miHipFix = MiHipSlew(miHipFix, Mathf.Lerp(miHipFix, goal, 1f - Mathf.Exp(-dt / 0.004f)), dt);          // (no whip of the hips in one frame: HumanoidBody.MocapHipSlew)
            if (Mathf.Abs(miHipFix) < 0.2f) return;
            Vector3 up = transform.up;
            Rotate(HumanBodyBones.Hips, up, miHipFix);
            bool upperChest = Bone(HumanBodyBones.UpperChest) != null;
            Rotate(HumanBodyBones.Spine, up, -miHipFix * (upperChest ? 0.4f : 0.5f));
            Rotate(HumanBodyBones.Chest, up, -miHipFix * (upperChest ? 0.35f : 0.5f));
            if (upperChest) Rotate(HumanBodyBones.UpperChest, up, -miHipFix * 0.25f);
        }

        // After the old fixes, before the foot IK: the stride warp and the foot lock on each leg.
        void MocapIkFeet()
        {
            MiLateMeasure();
            if (!MocapIk.On || !legsFollow || !ikOn || ikK < 0.5f || mounted || (!MocapIk.Lock && !MocapIk.Warp)) { MiRelease(); return; }
            float dt = Time.deltaTime, s = ScaleY;
            float speed = miVel.magnitude;
            bool moving = speed >= MocapIk.MinSpeed && speed <= 12f && miHavePos && dt > 1e-4f && ActionWeight < 0.5f;
            if (!moving && miL.w <= 0f && miR.w <= 0f) { miL.down = miR.down = miL.pinned = miR.pinned = false; miL.havePrev = miR.havePrev = false; miBaseL = miBaseR = float.NaN; return; }
#if UNITY_EDITOR
            long t0 = MocapIk.Timed ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
#endif
            miBaseL = float.IsNaN(miBaseL) ? ikL.c0 : Mathf.Min(miBaseL + 0.1f * dt, ikL.c0);          // (each foot against its own lowest: the two soles need not stand at one height in the capture)
            miBaseR = float.IsNaN(miBaseR) ? ikR.c0 : Mathf.Min(miBaseR + 0.1f * dt, ikR.c0);
            Vector3 dir = speed > 1e-3f ? miVel / speed : transform.forward;
            Transform hips = Bone(HumanBodyBones.Hips);
            Vector3 hipsPos = hips != null ? hips.position : transform.position;
            float uL = MiFootPace(true, ref miL, ref ikL, dir, dt), uR = MiFootPace(false, ref miR, ref ikR, dir, dt);
            float u = Mathf.Max(uL, uR);                                    // (the planted foot's pace in the clip, along the way he goes; 0 when neither is down)
            if (moving && u > 0.3f)
            {
                float k = Mathf.Clamp(speed / u, MocapIk.WarpMin, MocapIk.WarpMax);
                miWarp = Mathf.Lerp(miWarp, k, 1f - Mathf.Exp(-dt / MocapIk.WarpTau));
            }
            else if (!moving) miWarp = Mathf.Lerp(miWarp, 1f, 1f - Mathf.Exp(-dt / 0.2f));
            bool pace = miAccel < MocapIk.AccelMax && miAccel > -MocapIk.AccelMax * 1.6f && l2AirL < 0.01f && l2AirR < 0.01f && !stopL.held && !stopR.held;          // (a start, a stop and their steps are locomotion pass 2's: HumanoidBody.Loco2Feet and .Stop)
            miPacing = pace;
            float warp = MocapIk.Warp && moving && pace ? miWarp - 1f : 0f;
            MiLeg(true, hipL, kneeL, ankleL, ref miL, ref ikL, dir, hipsPos, warp, moving, s, dt);
            MiLeg(false, hipR, kneeR, ankleR, ref miR, ref ikR, dir, hipsPos, warp, moving, s, dt);
#if UNITY_EDITOR
            if (MocapIk.Timed) { MocapIk.Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; MocapIk.Calls++; }
#endif
        }

        // The thighs' line against the way he goes after every fix has done with the hips: what is left of the error (a ring's body is left to its residual).
        void MiLateMeasure()
        {
            miLateOk = false;
            if (!MocapIk.On || !MocapIk.Hips || !legsFollow || mounted || miVel.magnitude < MocapIk.HipMinSpeed || cShare > 0.5f || ActionWeight > 0.5f) return;
            Transform tl = Bone(HumanBodyBones.LeftUpperLeg), tr = Bone(HumanBodyBones.RightUpperLeg);
            if (tl == null || tr == null) return;
            Vector3 line = tr.position - tl.position; line.y = 0f;
            if (line.sqrMagnitude < 1e-4f) return;
            float hipYaw = Mathf.Atan2(-line.z, line.x) * Mathf.Rad2Deg, travel = Mathf.Atan2(miVelRaw.x, miVelRaw.z) * Mathf.Rad2Deg + (backward ? 180f : 0f);
            miLateErr = Mathf.DeltaAngle(hipYaw, travel); miLateOk = true;
        }

        void MiRelease() { miL.w = miR.w = 0f; miL.down = miR.down = miL.pinned = miR.pinned = false; miL.havePrev = miR.havePrev = false; miBaseL = miBaseR = float.NaN; miWarp = 1f; }

        // How planted the foot is, 0 to 1, from its sole against the lowest lately (the clips stand the planted foot at the body's own ground).
        float MiPlanted(ref IkLeg g, float b) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.015f * ScaleY, 0.045f * ScaleY, g.c0 - b));

        // The pace the clip's foot travels back against the body while it is down, along the way he goes (m/s): the foot's own travel over the ground less the body's. 0 when the foot is not down or not seen twice.
        float MiFootPace(bool left, ref MiFoot f, ref IkLeg g, Vector3 dir, float dt)
        {
            f.p = MiPlanted(ref g, left ? miBaseL : miBaseR);
            if (!SolePoints(left, out _, out Vector3 ball)) { f.havePrev = false; return 0f; }
            float u = 0f;
            if (f.havePrev && f.p > 0.9f && dt > 1e-4f) { Vector3 rel = (ball - f.prevAnim) / dt - miVel; rel.y = 0f; u = Mathf.Max(0f, -Vector3.Dot(rel, dir)); }
            f.prevAnim = ball; f.havePrev = true;
            return u;
        }

        void MiLeg(bool left, Transform hip, Transform knee, Transform ankle, ref MiFoot f, ref IkLeg g, Vector3 dir, Vector3 hipsPos, float warp, bool moving, float s, float dt)
        {
            if (hip == null || knee == null || ankle == null || !SolePoints(left, out Vector3 heel, out Vector3 ball)) { f.w = 0f; f.down = f.pinned = false; return; }
            float p = f.p;
            // The swing foot's stride scaled about the pelvis (less as it comes down: a foot that is down is the lock's).
            Vector3 anim = ankle.position;
            Vector3 shift = Vector3.zero;
            if (warp != 0f) { float o = Vector3.Dot(anim - hipsPos, dir); shift = dir * (warp * o * (1f - p)); shift.y = 0f; }
            float yawNow = Mathf.Atan2(ball.x - heel.x, ball.z - heel.z) * Mathf.Rad2Deg;
            bool was = f.down;
            if (!moving || !MocapIk.Lock || (!miPacing && !f.pinned) || miTurnRate > MocapIk.TurnRelease) f.down = false;          // (a turn on the spot or an about-face: the clip's feet step round, nothing is pinned)
            else if (f.down) { if (p < MocapIk.DownOut || !miPacing) f.down = false; }
            else if (p > MocapIk.DownIn) f.down = true;
            if (f.down && !was) { f.pinned = true; f.x = ball.x + shift.x; f.z = ball.z + shift.z; f.yaw = yawNow; f.w = 0f; }
            if (f.pinned)
            {
                float ex = ball.x - f.x, ez = ball.z - f.z; f.err = Mathf.Sqrt(ex * ex + ez * ez);
                if (f.err > MocapIk.DropError * s) { f.down = false; f.w = Mathf.Min(f.w, 0.5f); }          // (a knockback, a teleport: the pin is let go, the foot eases back to the clip's)
                f.w = Mathf.MoveTowards(f.w, f.down ? 1f : 0f, dt / (f.down ? MocapIk.FadeIn : MocapIk.FadeOut));
                if (f.w <= 0f && !f.down) f.pinned = false;
            }
            else f.err = 0f;
            bool lockOn = f.pinned && f.w > 0f;
            if (!lockOn && shift.sqrMagnitude < 1e-8f) return;
            Vector3 goal = lockOn ? new Vector3(Mathf.Lerp(ball.x + shift.x, f.x, f.w), 0f, Mathf.Lerp(ball.z + shift.z, f.z, f.w)) : new Vector3(ball.x + shift.x, 0f, ball.z + shift.z);
            float twist = lockOn ? Mathf.Clamp(Mathf.DeltaAngle(yawNow, f.yaw), -MocapIk.YawMax, MocapIk.YawMax) * f.w : 0f;
            Quaternion turn = Quaternion.AngleAxis(twist, Vector3.up);
            Vector3 off = turn * (ball - anim);                                  // (the ball is what stays: the ankle goes where it must for that)
            Vector3 target = new Vector3(goal.x - off.x, anim.y, goal.z - off.z);
            Vector3 hp = hip.position; float la = (knee.position - hp).magnitude, lb = (ankle.position - knee.position).magnitude, reach = (la + lb) * MocapIk.MaxReach;
            Vector3 d = target - hp;
            if (lockOn && d.magnitude > reach * 0.95f)
            {
                // The pin is nearly out of reach of the leg: the lock gives way to the clip's own foot rather than stretch the knee (the foot slides there, as the clip has it).
                float give = Mathf.InverseLerp(reach * 0.95f, reach * 1.02f, d.magnitude);
                f.w = Mathf.Min(f.w, 1f - give);
                goal = new Vector3(Mathf.Lerp(ball.x + shift.x, f.x, f.w), 0f, Mathf.Lerp(ball.z + shift.z, f.z, f.w));
                twist = Mathf.Clamp(Mathf.DeltaAngle(yawNow, f.yaw), -MocapIk.YawMax, MocapIk.YawMax) * f.w; turn = Quaternion.AngleAxis(twist, Vector3.up);
                off = turn * (ball - anim);
                target = new Vector3(goal.x - off.x, anim.y, goal.z - off.z); d = target - hp;
            }
            if (d.magnitude > reach) target = hp + d.normalized * reach;
            var keep = ankle.rotation;
            SolveTwoBone(hip, knee, ankle, target, knee.position + LegsForward * (0.3f * s), 1f);
            ankle.rotation = Mathf.Abs(twist) > 0.05f ? turn * keep : keep;
            MocapIk.Solves++;
        }
    }
}
