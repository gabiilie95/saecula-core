using Ancient.Core;
using UnityEngine;

namespace Ancient.Rts
{
    // Locomotion pass 2 (the owner, 2026-11-11: "another locomotion animation pass to make everything look more natural which includes idle"; docs/plans/loco-pass-2-findings.md, section `loco2`). What the audit found
    // worst was not the steady walk (its feet hold within 5 cm a metre since the gait rewrite) but everything around it: the stance came in and went out in two frames, a start threw both feet into a stride at
    // whatever moment of the step the body happened to be at, a body turned on the spot as a statue on a turntable, and nothing in the trunk said that a man had started, stopped, turned or carried a load.
    // The parts (their switches, ANCIENT_LOCO2_*, were retired on 2026-11-24, all on):
    //   START   moving off from rest, the stance fades out over L2StartBlend while the stride comes in; for a body near the camera the step begins where one foot is under the body (the
    //          other is lifted to its first step), that foot is held where it stood until it would leave the ground (HumanoidBody.Loco2Feet), and so that people who set off together do not march in step each
    //          takes the left or the right foot, a moment of his own and a pace of his own for the first seconds (all from the unit's number). Far bodies keep the step they had: nobody sees their feet, and
    //          a column seen from above stays out of step.
    //   STOP     the stride settles into the stance over L2Settle (it was two frames at the end of a fifth of a second); the stop step (HumanoidBody.Stop) holds the planted foot as long,
    //          steps two planted feet one after the other, and the foot that was in the air comes down in an arc.
    //   TURN     a standing body is drawn turning at a man's rate (L2TurnRate) behind the unit's own facing (720 degrees a second, which the game keeps), the head going first; near the
    //          camera the feet stay where they are and step round one at a time (HumanoidBody.Loco2Feet). A body that moves, strikes, shoots or works faces as the unit does, at once.
    //   LEAN     near the camera: the trunk leans into a start, is carried forward by a dead stop, banks into a curve, and stoops under a load on the back.
    //   TRUNK   near the camera: the leader's trunk hold at a run (HumanoidBody.RunFix: the jog clip's shoulders turn 70 degrees a stride) for everybody who runs with that clip.
    //   ATEASE a sheathed weapon keeps the stance of the hands free through a change of gear (it fell back into the wide fighting stance), and near the camera whoever carries
    //          arms and stands with his hands free keeps his feet no wider than his hips. The one part the leader's body takes.
    //   LIFE     near the camera: the living layer's breath and head (HumanoidBody.IdleLife) also on people who walk; people who stand look at the leader for a few seconds when he
    //          comes near.
    // The leader's body takes none of it but TRUNK, which was his (his motor, inertia and feet are docs/plans/onfoot-weight-plan.md's). Cosmetic and local: nothing here touches where a unit is, which way it
    // faces, the hit resolution, the wire or the saves; every number comes from the unit's number and the body's own clock, never from the random stream.
    public partial class HumanoidBody
    {

        // ---- the numbers (seconds, degrees, shares of a step; the section loco2 measures against them)
        public static float L2StartBlend = 0.20f, L2StartBlendRun = 0.26f, L2Settle = 0.30f;      // the stance fades out of a start to a walk and to a run, and into a stop
        // Where in the step (0: the left heel comes down) the left foot is under the body (its toes where they are when he stands), in the walk and in the run, and for how much of a step from there
        // the foot is held (the section measures the first two from the loops and checks them: `LOCO2 loop`).
        public static float L2UnderWalk = MocapSet.On ? 0.26f : 0.22f, L2UnderRun = MocapSet.On ? 0.21f : 0.09f, L2HoldSpan = 0.20f;          // (the MoCap set's walk and jog: measured by the loco2 section, 0.26 and 0.21)
        public static float L2BlendMoving = 10f;                // m/s a second the loops' blend follows a change of pace of a body already moving (a walk to a run in a fifth of a second; it was a tenth: a foot jumped 6 to 8 cm)
        public static float L2SnapJitter = 0.20f, L2PaceSpread = 0.15f, L2PaceTime = 3f;      // a step's share either way; the share of his pace either way, fading over this long
        public static float L2TurnRate = 270f, L2TurnSmooth = 0.09f, L2TurnFast = 1440f, L2TurnSnapBelow = 25f, L2TurnStandBelow = 0.4f, L2TurnHead = 0.5f, L2TurnHeadMax = 35f;
        public static float L2LeanStart = 1.5f, L2LeanStop = 0.8f, L2LeanMax = 7f, L2LeanMemory = 0.35f;      // degrees for each m/s gained or lost at once; the most; how long the change is remembered
        public static float L2LeanCurve = 0.35f, L2LeanCurveMax = 6f;                                           // degrees for each m/s/s of a curve (the pace times the turn), and the most
        public static float L2BurdenStand = 4f, L2BurdenWalk = 8f;                                              // degrees a full load on the back bows a man standing and walking
        public static float L2TrunkShare = 0.75f;                                                               // of the leader's trunk hold, for everybody else
        public static float L2LifeWalkMax = 3.3f;                                                               // m/s of cadence up to which a walker breathes and looks about

        public float burden;                                    // 0 to 1: how full the load on the back is (RtsUnit.Load)

        float l2E = 1f, l2V, l2PaceK, l2PaceT;
        bool l2GaitInit, l2Stopped;
        int l2Starts, l2HoldAsk;
        float l2HoldFrom, l2HoldSpan;

        // The leader's body: his own controller does his starts, stops and turns. And a body the dev tools hold to the clips' own poses (the sections that measure how clothes and gear fit, Dev/HumanAttach:
        // their recorded clearances are of the clips, by the centimetre).
        bool L2Leader => legsFollow || idleRole == IdleRole.Leader || l2Exempt;
        public bool l2Exempt;

        // Near the camera, seen, at the Full animation level: where the pose is touched (the rule of the living layer, HumanoidBody.IdleLife).
        bool L2Near()
        {
            if (animBand != AnimLod.Full) return false;
            if (!FixAlways) return fixDetail && LodSeen && animator != null;          // (the cheap answers first: a crowd far off asks this every frame)
            return animator != null && (animator.cullingMode == AnimatorCullingMode.AlwaysAnimate || LodSeen);
        }

        // For the tests.
        public float L2IdleShare => l2E;
        public float L2TurnOffset => l2Off;
        public float L2LeanForwardNow => l2LeanF;
        public float L2LeanSideNow => l2LeanS;
        public bool L2HoldingStart => l2Hold != 0;
        public bool L2TurnFeetOn => l2TurnFeet;
        public int L2TurnSteps => l2TurnSteps;
#if UNITY_EDITOR
        public static long L2Ticks, L2TimedCalls; public static bool L2Timed;
#endif

        // The share of the stance and the speed the walking loops are picked for (HumanoidBody.Gait.Loco calls it before it weighs the loops). Off, or for the leader or a rider: both are left as they came.
        void L2Gait(float mps, float dt, float scale, ref float v, ref float moveShare)
        {
#if UNITY_EDITOR
            if (L2Timed) { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); L2GaitNow(mps, dt, scale, ref v, ref moveShare); L2Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; L2TimedCalls++; return; }
#endif
            L2GaitNow(mps, dt, scale, ref v, ref moveShare);
        }

        void L2GaitNow(float mps, float dt, float scale, ref float v, ref float moveShare)
        {
            if (mounted || L2Leader || loops == null) { l2GaitInit = false; l2Stopped = false; l2PaceT = 0f; l2HoldAsk = 0; return; }
            float floor = loops[stanceLoops[0, 1]].pace * scale * WalkFrom;          // (from here up the walking loops have none of the stance in them)
            if (!l2GaitInit) { l2GaitInit = true; l2V = smoothSpeed; l2E = 1f - Mathf.Clamp01(Mathf.InverseLerp(StandSpeed, floor, smoothSpeed)); }
            if (mps <= StandSpeed)
            {
                // A dead stop: the legs stop where they are, in the frame the body does (the cadence's own smoothing let them walk on for a tenth of a second under a body that stood: 10 to 20 cm of
                // the stop's skid). A unit whose measured speed drops out for a frame stands for that frame, legs and all.
                cadenceSpeed = 0f; l2Stopped = true;
                l2E = Mathf.MoveTowards(l2E, 1f, dt / L2Settle * 1.52f * (0.25f + 3f * l2E * (1f - l2E)));          // (eased in and out: L2Settle in all)
                if (l2E >= 1f) { l2V = 0f; v = 0f; return; }
            }
            else
            {
                if (l2E <= 0f && !l2Stopped && mps >= floor)
                {
                    // (a body on the move, which is nearly every frame of a crowd on the march: the loops' blend follows its pace, and that is all)
                    l2V = Mathf.MoveTowards(l2V, mps, L2BlendMoving * dt);
                    v = l2V > floor ? l2V : floor + 0.0001f;
                    return;
                }
                if (l2Stopped || l2E >= 1f) { l2Stopped = false; cadenceSpeed = mps; }          // from rest the steps come at the pace at once (the smoothing dragged the planted foot along for a tenth of a second)
                if (l2E >= 1f && !backward) L2StartSnap(mps, scale);
                float want = 1f - Mathf.Clamp01(Mathf.InverseLerp(StandSpeed, floor, mps));          // (a creep under the walk's own pace keeps a share of the stance, as it always did)
                // From rest the stride that comes in is the one of the pace he goes at (it came in through the walk on the way to a run: for a fifth of a second the walk's short stride could not keep
                // up and the feet were dragged); a body already moving follows a change of pace at L2BlendMoving.
                l2V = l2E >= 1f ? mps : Mathf.MoveTowards(l2V, mps, (l2E > 0f ? BlendRate : L2BlendMoving) * dt);
                float blend = Mathf.Lerp(L2StartBlend, L2StartBlendRun, Mathf.InverseLerp(2.4f, 4.2f, mps));
                l2E = Mathf.MoveTowards(l2E, want, want > l2E ? dt / L2Settle : dt / blend * 0.915f * (0.6f + 1.2f * l2E));          // (a start: quicker at first, so the foot that steps leaves the ground at once; `blend` seconds in all)
            }
            v = Mathf.Max(l2V, floor + 0.0001f);
            moveShare = 1f - l2E;
        }

        // A body near the camera moving off from rest: the step starts where one foot is under the body, the left or the right and a moment either way by the unit's number, at a pace of his own for the
        // first seconds; that foot is asked to be held where it stands (HumanoidBody.Loco2Feet).
        void L2StartSnap(float mps, float scale)
        {
            l2HoldAsk = 0;
            if (!L2Near()) return;
            Loop walk = loops[stanceLoops[(int)stance, 1]], run = loops[stanceLoops[(int)stance, 2]];
            float k = Mathf.Clamp01(Mathf.InverseLerp(walk.pace * scale, run.pace * scale, mps));
            float under = Mathf.Lerp(L2UnderWalk, L2UnderRun, k);
            uint seed = IdleSeed;
            l2Starts++;
            bool left = !OwnPhase || IdleRoles.Unit(seed, 500 + l2Starts) < 0.5f;
            float jitter = OwnPhase ? (IdleRoles.Unit(seed, 520) * 2f - 1f) * L2SnapJitter : 0f;
            phase = Mathf.Repeat(under + (left ? 0f : 0.5f) + jitter, 1f);
            l2PaceK = OwnPhase ? (IdleRoles.Unit(seed, 521) * 2f - 1f) * L2PaceSpread : 0f;
            l2PaceT = L2PaceTime;
            if (mps > 1f) { l2HoldAsk = left ? 1 : 2; l2HoldFrom = phase; l2HoldSpan = Mathf.Max(0.08f, L2HoldSpan - jitter); }
        }

        // His own pace for the first seconds after a start (the steps come that much faster or slower, fading out): people who set off together drift out of step.
        float L2Pace(float freq, float dt)
        {
            if (l2PaceT <= 0f) return freq;
            freq *= 1f + l2PaceK * (l2PaceT / L2PaceTime);
            l2PaceT -= dt;
            return freq;
        }

        // ---- at ease (the owner, 2026-11-11: "we need another idle stance for when weapon is sheathed, the wide legged stance is a bit too much"). Two things. The wide stance
        // he saw was the fighting stance come back under a sheathed sword (BodyVisuals.ApplyLook named it again at every change of gear: fixed there). And whoever carries arms and stands with his hands
        // free (the leader sheathed, a soldier at ease, an officer) stands with his feet no wider than his hips: near the camera, where the stance's ankles are further apart than L2EaseFeet they are
        // brought in by half the excess each (a two-bone solve, the feet's own turn kept), eased in as he comes to rest; the relaxed idles of the idle pass, the weight on one leg and the loose arms of
        // the living layer do the rest. The drawn weapon's stance is untouched.
        public static float L2EaseFeet = 0.18f;                 // metres between the ankles at full size
        float l2EaseW;
        public float L2EaseNow => l2EaseW;

        void ApplyL2Ease()
        {
            bool armed = idleRole == IdleRole.Leader || idleRole == IdleRole.SoldierEase || idleRole == IdleRole.SoldierReady || idleRole == IdleRole.Officer;
            bool want = armed && !l2Exempt && !mounted && lifeLegW > 0.01f && stance == Stance.Civil && stanceWeight[(int)Stance.Civil] > 0.99f && !Acting && !InWork;
            l2EaseW = Mathf.MoveTowards(l2EaseW, want ? 1f : 0f, Time.deltaTime * LocalTime * (speedNow > StandSpeed ? 12f : 2.5f));          // (gone at once when he moves off: a solve on a stride's legs would turn the knees)
            if (l2EaseW <= 0.001f || !FindLegs()) return;
            Vector3 right = transform.right, fwd = transform.forward, pl = ankleL.position, pr = ankleR.position;
            float over = Vector3.Dot(pr - pl, right) - L2EaseFeet * ScaleY;
            if (over <= 0.002f) return;
            float keep = FallLegsKeep(1f);                          // (a knock-down has the legs: HumanoidBody.FallLegs)
            if (keep <= 0.001f) return;                             // (and no solve at all then: even with nothing to bring in, the solve puts the knee before the hip, which on a leg that lies is a flip: run 3's veteran)
            float d = over * 0.5f * l2EaseW * keep;
            Quaternion fl = ankleL.rotation, fr = ankleR.rotation;
            SolveTwoBone(hipL, kneeL, ankleL, pl + right * d, hipL.position + fwd, keep);
            SolveTwoBone(hipR, kneeR, ankleR, pr - right * d, hipR.position + fwd, keep);
            ankleL.rotation = fl; ankleR.rotation = fr;
        }

        // ---- people who stand look at the leader when he comes near (a part of LIFE; the living layer, HumanoidBody.IdleLife, turns the neck and the head by what this gives)
        public static float L2LookRange = 7f, L2LookMax = 45f, L2LookCone = 110f;
        public static Transform L2LookTarget;                   // (the tests': who is looked at instead of the leader)
        static Transform l2Hero; static int l2HeroFrame = -1000;
        float l2Look, l2LookV, l2LookUntil, l2LookNext;
        int l2LookIdx;
        public float L2LookNow => l2Look;

        // Degrees of yaw toward the leader: he is noticed at once when he comes within L2LookRange in front or to the side, watched for 2 to 4.5 s, left alone for 4 to 10 (from the unit's number), and so on.
        float L2Look(bool standing, float dt)
        {
            if (L2Leader) return 0f;
            float want = 0f;
            if (standing)
            {
                var who = L2LookTarget;
                if ((object)who == null)
                {
                    if (Time.frameCount - l2HeroFrame > 120) { l2HeroFrame = Time.frameCount; l2Hero = OnFootHost.PlayerHero(); }
                    who = l2Hero;
                }
                if (who != null)
                {
                    Vector3 d = who.position - transform.position;
                    float d2 = d.x * d.x + d.z * d.z;
                    if (d2 < L2LookRange * L2LookRange && d2 > 0.5f && Mathf.Abs(d.y) < 3f)
                    {
                        float a = Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                        if (Mathf.Abs(a) < L2LookCone)
                        {
                            if (lifeT >= l2LookNext) { l2LookIdx++; l2LookUntil = lifeT + 2f + 2.5f * LifeUnit(230 + l2LookIdx); l2LookNext = l2LookUntil + 4f + 6f * LifeUnit(260 + l2LookIdx); }
                            if (lifeT < l2LookUntil) want = Mathf.Clamp(a, -L2LookMax, L2LookMax);
                        }
                    }
                }
            }
            if (want == 0f && l2Look == 0f) return 0f;
            l2Look = Mathf.SmoothDamp(l2Look, want, ref l2LookV, 0.3f, 180f, Mathf.Max(dt, 1e-4f));
            if (want == 0f && Mathf.Abs(l2Look) < 0.05f) { l2Look = 0f; l2LookV = 0f; }
            return l2Look;
        }

        // ---- the turn: the body drawn behind the unit's facing while it stands

        float l2Yaw, l2YawVel, l2Off, rigYaw;
        bool l2YawInit;

        // The body's turn against its unit, for whoever rigs it (the archer side-on to his mark: BowRig). It and the turn on the spot are one local rotation, written here and in L2TurnNow.
        public void SetRigYaw(float yaw)
        {
            rigYaw = yaw;
            transform.localRotation = Quaternion.Euler(0f, yaw + l2Off, 0f);
        }
        Transform l2Par;
        Quaternion l2ParRot;

        // Called before the legs each frame the pose is worked out. The unit's own facing is its parent's; the body's turn against it is this body's local rotation, which nothing else writes.
        void L2TurnTick(float mps, float dt)
        {
#if UNITY_EDITOR
            if (L2Timed) { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); L2TurnNow(mps, dt); L2Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; L2TimedCalls++; return; }
#endif
            L2TurnNow(mps, dt);
        }

        void L2TurnNow(float mps, float dt)
        {
            bool on = !mounted && animBand <= AnimLod.Mid && !L2Leader && climbWeight <= 0.01f;
            if (on && (object)l2Par == null) { l2Par = transform.parent; on = l2Par != null; }
            if (!on)
            {
                if (l2Off != 0f) { l2Off = 0f; transform.localRotation = Quaternion.Euler(0f, rigYaw, 0f); }
                l2YawInit = false; tcState = 0;
                return;
            }
            if (mps > L2TurnStandBelow && l2Off == 0f) { l2YawInit = false; return; }          // (a body that moves faces as its unit does: a crowd on the march pays nothing here)
            Quaternion q = l2Par.rotation;
            if (l2YawInit && l2Off == 0f && tcState == 0 && q.x == l2ParRot.x && q.y == l2ParRot.y && q.z == l2ParRot.z && q.w == l2ParRot.w) return;          // (the unit faces as it did and the body with it: nothing to do, which is nearly every frame of nearly everybody)
            l2ParRot = q;
            float rootYaw = q.eulerAngles.y;
            if (!l2YawInit) { l2YawInit = true; l2Yaw = rootYaw; l2YawVel = 0f; }
            float off = Mathf.DeltaAngle(rootYaw, l2Yaw);
            if ((tcState != 0 || EverydayClips.Turns || YummyPack.On) && TurnClipTick(mps, dt, rootYaw, ref off)) { l2Yaw = rootYaw + off; l2YawVel = 0f; }          // (a real turn clip has the turn: HumanoidBody.TurnClips)
            else if (Mathf.Abs(off) < 0.05f && Mathf.Abs(l2YawVel) < 1f) { l2Yaw = rootYaw; l2YawVel = 0f; off = 0f; }
            else
            {
                bool fast = mps > L2TurnStandBelow || Acting || InWork || backward || guardW > 0.02f || dt <= 0f;          // (he moves, strikes, shoots, works: he faces as the unit does)
                if (fast && Mathf.Abs(off) < L2TurnSnapBelow) { l2Yaw = rootYaw; l2YawVel = 0f; off = 0f; }       // (at once, as it always was: a corner at a walk is the unit's own turn; only what a turn on the spot left over is eased out)
                else
                {
                    l2Yaw = Mathf.SmoothDampAngle(l2Yaw, rootYaw, ref l2YawVel, fast ? 0.03f : L2TurnSmooth, fast ? L2TurnFast : L2TurnRate, Mathf.Max(dt, 1e-4f));
                    off = Mathf.DeltaAngle(rootYaw, l2Yaw);
                }
            }
            if (off != l2Off) { l2Off = off; transform.localRotation = Quaternion.Euler(0f, rigYaw + off, 0f); }
        }

        // ---- the trunk: a lean into a start, out of a stop, into a curve, under a load; the head first into a turn

        float l2LeanF, l2LeanS, l2LeanFV, l2LeanSV, l2Track, l2PrevYaw;
        bool l2LeanInit;

        void ApplyL2Lean()
        {
            bool turnHead = Mathf.Abs(l2Off) > 0.5f && tcState != 2;          // (a turn clip turns its own head)
            if (mounted || L2Leader || !L2Near() || climbWeight > 0.01f) { l2LeanInit = false; l2LeanF = l2LeanS = 0f; return; }
#if UNITY_EDITOR
            long t0 = L2Timed ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
#endif
            float dt = Time.deltaTime * LocalTime;
            Vector3 up = transform.up, fwd = transform.forward, right = transform.right;
            float yawNow = transform.eulerAngles.y;
            if (!l2LeanInit) { l2LeanInit = true; l2Track = speedNow; l2PrevYaw = yawNow; l2LeanFV = l2LeanSV = 0f; }
            float wantF = 0f, wantS = 0f;
            if (dt > 0f && !InWork)
            {
                l2Track = Mathf.Lerp(l2Track, speedNow, 1f - Mathf.Exp(-dt / L2LeanMemory));
                float gain = speedNow - l2Track;                                 // m/s gained (or lost) a moment ago
                wantF = Mathf.Min(L2LeanMax, gain > 0f ? gain * L2LeanStart : -gain * L2LeanStop);
                float curve = Mathf.DeltaAngle(l2PrevYaw, yawNow) * Mathf.Deg2Rad / dt * speedNow;          // m/s/s toward the inside of the curve (positive: to his right)
                wantS = Mathf.Clamp(curve * L2LeanCurve, -L2LeanCurveMax, L2LeanCurveMax);
                if (NpcLeanRules.On) { wantF = 0f; wantS = 0f; }          // (ANCIENT_NPC_LEAN has the start, the stop and the curve: HumanoidBody.NpcLean)
                if (burden > 0.01f) wantF += burden * Mathf.Lerp(L2BurdenStand, L2BurdenWalk, Mathf.Clamp01(cadenceSpeed / 2.4f));
            }
            l2PrevYaw = yawNow;
            l2LeanF = Mathf.SmoothDamp(l2LeanF, wantF, ref l2LeanFV, 0.10f, Mathf.Infinity, Mathf.Max(dt, 1e-4f));
            l2LeanS = Mathf.SmoothDamp(l2LeanS, wantS, ref l2LeanSV, 0.14f, Mathf.Infinity, Mathf.Max(dt, 1e-4f));
            if (Mathf.Abs(l2LeanF) > 0.05f || Mathf.Abs(l2LeanS) > 0.05f)
            {
                bool upper = Bone(HumanBodyBones.UpperChest) != null;
                float s = upper ? LeanSpine : LeanSpine + LeanUpper * 0.5f, c = upper ? LeanChest : LeanChest + LeanUpper * 0.5f, u = upper ? LeanUpper : 0f;
                Rotate(HumanBodyBones.Spine, right, l2LeanF * s); Rotate(HumanBodyBones.Spine, fwd, -l2LeanS * s);
                Rotate(HumanBodyBones.Chest, right, l2LeanF * c); Rotate(HumanBodyBones.Chest, fwd, -l2LeanS * c);
                if (upper) { Rotate(HumanBodyBones.UpperChest, right, l2LeanF * u); Rotate(HumanBodyBones.UpperChest, fwd, -l2LeanS * u); }
                Rotate(HumanBodyBones.Head, right, -l2LeanF * 0.5f);                 // the head stays nearer level than the back
                Rotate(HumanBodyBones.Head, fwd, l2LeanS * 0.5f);
            }
            if (turnHead && !Acting)
            {
                // The head goes first into a turn: toward where the unit already faces, while the body comes round.
                float yaw = Mathf.Clamp(-l2Off * L2TurnHead, -L2TurnHeadMax, L2TurnHeadMax);
                Rotate(HumanBodyBones.Neck, up, yaw * 0.4f); Rotate(HumanBodyBones.Head, up, yaw * 0.6f);
            }
#if UNITY_EDITOR
            if (L2Timed) { L2Ticks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; L2TimedCalls++; }
#endif
        }
    }
}
