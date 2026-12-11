using System;
using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Feet that stand on what is under them (docs/ANIMATION_AUDIT.md, "Slopes"; the owner, 2026-11-08: more physical legs). The clips put the soles at the height of the body's root, and the Ground fixes
    // (HumanoidBody.Ground) only lift a sole that is under the land. So on a slope one foot floats and the other sinks, on a stair neither is on a tread, and the leader, whose controller rests 8 to 10 cm
    // over the ground, stands on air. For the bodies near the camera (the Full animation level, within BodyVisuals.FixDistance, not mounted, not at work, not on a ladder, not in a whole-body action):
    //   * begin (before the arms are posed on the body): a ray down at each foot, against the physics world (the land's chunks, the modelled floors, ramps and stair boxes; not triggers, water, trees, bodies
    //     or rails), gives the ground and its slope under it. How planted a foot is comes from the clip: the height of its sole over the body's root (the clip's own ground) is low in the stance and the
    //     push-off and high in the swing. The pelvis drops by the most a planted foot has to go down (never up, at most IkMaxDrop), eased, so the legs do not over-stretch on a slope or a stair.
    //   * end (after the other leg fixes): each planted foot is turned to the slope (at most IkTiltMax degrees), and the ankle is moved straight up or down, eased, until the sole rests on the ground
    //     (a sole under it is lifted at once); a two-bone solve with the knee kept forward, as the lift of HumanoidBody.Ground does it.
    // While it works it stands in for the ground lift and the leader's run reach (the same job, on the physics floor); the stop step and everything after it are untouched. Cosmetic and local:
    // nothing here touches the hit resolution, the wire or the saves. ANCIENT_FOOT_IK=0: as before. Hooks for what comes later (planted-foot locking, a lean into the velocity): ikL/ikR.w is the
    // planted weight, ikL/ikR.hit and .normal the ground, FootIkDrop the pelvis.
    public partial class HumanoidBody
    {
        public static bool FootIkOn = Switches.Bool("ANCIENT_FOOT_IK", true, true);
        public static float IkPlantLow = 0.06f, IkPlantHigh = 0.16f;        // a sole this high over the root (metres at full size) is planted, and this high swinging
        public static float IkStillLow = 0.25f, IkStillHigh = 0.7f;         // a foot that moves over the ground less than this share of the body's pace is planted, more than this swinging (a pace under 0.7 m/s counts as 0.7)
        public static float IkSmooth = 0.045f, IkDropSmooth = 0.07f;        // seconds to settle a foot and the pelvis
        public static float IkMaxUp = 0.45f, IkMaxDown = 0.30f, IkMaxDrop = 0.22f;      // the most a foot goes up and down and the pelvis drops (metres at full size)
        public static float IkRecast = 0.02f;                               // metres (at full size) a planted foot may be from where the ground under it was cast before the ground is cast again where it is
        public static float IkTiltMax = 20f;                                // degrees a foot is turned to the slope
        public static float IkRayUp = 0.5f, IkRayDown = 1.0f, IkRayRadius = 0.025f, IkAbove = 0.5f, IkBelow = 0.7f;     // the cast starts this far over the sole, is this wide (so a riser's edge a finger away counts) and reaches this far down; a ground further above or below the root is not believed
        public static bool IkSwingPoseOn = Switches.Raw("ANCIENT_FOOTIK_SWINGPOSE") != "0";                              // the swing foot's pitch and toe-out held to a runner's (the owner, 2026-11-08: a pointed, turned-out foot at the run)
        public static float IkPlantarMax = 30f, IkPlantarSoft = 0.12f, IkToeOutMax = 15f, IkRollMax = 20f;     // degrees the ankle may point the toes down before it is turned back (and the share of the excess that stays), the toe-out the foot may keep, and its roll (the sole turning in or out)
        public static int IkParts = Switches.Int("ANCIENT_FOOTIK_PARTS", 0);      // (a test switch: 1 no pelvis drop, 2 no planting pull, 4 no swing rise, 8 no tilt)
        public static int IkStillEvery = 6;                                  // frames between two casts of a body that stands still
        public static long FootIkRays, FootIkSolves;                         // what was done (the tests count)
#if UNITY_EDITOR
        public static long FootIkTicks, FootIkTicksCast, FootIkTicksLegs;    // Stopwatch ticks spent in begin and end, in the casts, and in the legs' solves (the cost measure in the smoke section footik)
        public static bool FootIkTimed, FootIkTrace = Switches.Raw("ANCIENT_FOOTIK_TRACE") == "2";
        readonly float[] ikTr = new float[16]; int ikTrN;
#endif

        struct IkLeg
        {
            public bool hit, cast;                 // a cast found a floor (otherwise the land's height is the ground); the ground is known

            public float ground, gHeel, gBall;     // the ground's height under the heel, under the ball, and their mean
            public float c0;                       // the sole's height over the body's root in the clip
            public float prevX, prevZ, prevT;      // where the foot was at the last frame it was looked at, and when
            public float e;                        // the ground against the body's root (the clip's own ground): up or down the foot has to go in all
            public Vector3 normal, tilt;           // the ground's slope there, and the slope the foot is turned to now (eased)
            public float w, wLow;                  // how planted the clip has the foot, 0 to 1 (w), and by its height alone (wLow: the foot lock's, which holds a foot the body's turn is dragging along the ground)
            public float fade;                     // how far the leg is in the IK (0 to 1)
            public float shift, vel;               // the move of the ankle last made (eased)
            public float clear;                    // the sole's height over the ground in the clip's pose, then after the move
            public Vector2 castHeel, castBall;     // where the heel and the ball were when the ground under them was cast
            public float gMid, gAhead;             // the ground under the mid-sole and (a swing foot) a tenth of a second ahead of the ball: the third cast (HumanoidBody.FootSteps; the leader only)
            public bool edge, hasAhead;            // the sole spans the edge of a tread; the ground ahead was cast
            public float vx, vz, prevBallG, prevBallT;        // the foot's pace over the ground (the ball and the heel's mean), and the ground under the ball at the last cast
            public bool prevBallSet;
            public Vector2 landV;                  // where the foot is moved to land wholly on one tread (HumanoidBody.FootSteps)
        }

        IkLeg ikL, ikR;
        bool ikOn, ikSeenOn;
        float ikDrop, ikDropVel, ikK;
        int ikSolves;
        static readonly RaycastHit[] ikHits = new RaycastHit[8];
        static readonly int IkMask = ~((1 << 2) | (1 << 4) | (1 << 5));      // not Ignore Raycast, Water, UI

        public bool FootIkActive => ikOn;
        public float FootIkDrop => ikDrop;
        public int FootIkSolveCount => ikSolves;
        public float FootIkPlanted(bool left) => left ? ikL.w : ikR.w;
        public float FootIkClear(bool left) => left ? ikL.clear : ikR.clear;
        public float FootIkShift(bool left) => left ? ikL.shift : ikR.shift;
        public float FootIkGround(bool left) => left ? ikL.ground : ikR.ground;
        public bool FootIkHit(bool left) => left ? ikL.hit : ikR.hit;

        // Before the arms are posed: the ground under each foot, how planted each is, the pelvis down by the most a planted foot has to go.
        void FootIkBegin(bool near)
        {
#if UNITY_EDITOR
            long t0 = FootIkTimed ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
#endif
            l2AirL = l2AirR = 0f;
            ikK = fullCh != null && fullCh.Active && !fullCh.standReact && !fullCh.keepIk ? 1f - fullCh.weight : 1f;          // (a wound on the whole body keeps the feet on the floor: HumanoidBody.StandReact)
            bool want = FootIkOn && near && animBand == AnimLod.Full && ikK > 0.05f && !mounted && animator != null && !InWork && !OnLadder && GroundKnown && FindLegs() && Soles() != null;
            if (!want) { FootIkRelease(); return; }
            float s = ScaleY, dt = Time.deltaTime, rootY = transform.position.y;
            FootIkProbe(true, ref ikL, rootY, s, dt);
            FootIkProbe(false, ref ikR, rootY, s, dt);
#if UNITY_EDITOR
            if (FootIkTimed) FootIkTicksCast += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
#endif
            ikOn = true; ikSeenOn = true;
            // The pelvis follows the ground under the two feet against the root (the clip's ground): down by what their mean is under it, never up; less by how far a planted sole dips under the root level
            // in the clip (the toe-off's dip), which the pelvis would otherwise have to bend that straight leg to lift out of the ground (one leg dipped 3 cm more than the other and bent its knee 20 degrees more).
            float dip = Mathf.Min(0f, Mathf.Min(ikL.c0 * ikL.w * ikL.fade, ikR.c0 * ikR.w * ikR.fade));
            float need = (IkParts & 1) != 0 || BlowStepHoldsFeet ? 0f : Mathf.Min(Mathf.Max(0f, Mathf.Max(0f, -(ikL.e * ikL.fade + ikR.e * ikR.fade) * 0.5f) + dip) * ikK, IkMaxDrop * s);
            if (dt > 0f) ikDrop = Mathf.Max(0f, Mathf.SmoothDamp(ikDrop, need, ref ikDropVel, IkDropSmooth, Mathf.Infinity, dt));
            if (ikDrop > 0.0005f && (hipsT != null || (hipsT = Bone(HumanBodyBones.Hips)) != null)) hipsT.position += Vector3.down * ikDrop;
#if UNITY_EDITOR
            if (FootIkTimed) FootIkTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
#endif
        }

        void FootIkRelease()
        {
            ikOn = false;
            if (!ikSeenOn) return;
            ikSeenOn = false;
            ikDrop = ikDropVel = 0f;
            ikL = default; ikR = default;
        }

        // The floor under a foot (a ray from above the heel and another from above the ball) and how planted the clip has the foot.
        void FootIkProbe(bool left, ref IkLeg f, float rootY, float s, float dt)
        {
            SolePoints(left, out Vector3 heel, out Vector3 ball);
            float y0 = Mathf.Min(heel.y, ball.y) - Sole * s;
            float top = Mathf.Max(left ? ankleL.position.y : ankleR.position.y, y0) + IkRayUp * s;
            Vector3 nH = Vector3.up, nB = Vector3.up;
            bool steps = StepsOn;
            Vector3 hC = heel, bC = ball;                           // where the ground is cast: with the stride's warp (HumanoidBody.FootSteps) the feet are a little way on from where the clip has them
            if (steps) { Vector3 wv = StepsWarpVec(left); hC += wv; bC += wv; }
            // A body that stands still keeps the ground it found (cast again every few frames); one that moves casts every frame.
            bool still = speedNow <= FeetMoveSpeed && sinceMove > 0.5f && f.cast;
            if (!still || ((Time.frameCount + ownSeed) % IkStillEvery) == 0)
            {
                bool hH = FootIkRay(hC, top, rootY, s, out f.gHeel, ref nH), hB = FootIkRay(bC, top, rootY, s, out f.gBall, ref nB);
                f.hit = hH || hB;
                f.ground = (f.gHeel + f.gBall) * 0.5f;
                f.normal = (nH + nB).normalized;
                f.cast = true;
                f.castHeel = new Vector2(hC.x, hC.z); f.castBall = new Vector2(bC.x, bC.z);
                if (steps) FootStepsProbe(left, ref f, hC, bC, top, rootY, s);
            }
            else if (steps) f.hasAhead = false;
            f.e = Mathf.Clamp(f.ground - rootY, -IkMaxDown * s, IkMaxUp * s);
            // Planted: the sole low against the root (the clip's ground) and the foot still over the ground. A foot that moves along it is swinging (a swing foot pulled down to the ground skated).
            f.c0 = y0 - rootY;
            float wLow = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(IkPlantLow * s, IkPlantHigh * s, y0 - rootY));
            float mx = (heel.x + ball.x) * 0.5f, mz = (heel.z + ball.z) * 0.5f, now = Time.time, wStill = 1f;
            if (f.prevT > 0f && now > f.prevT + 1e-4f && now - f.prevT < 0.2f)
            {
                float v = Mathf.Sqrt((mx - f.prevX) * (mx - f.prevX) + (mz - f.prevZ) * (mz - f.prevZ)) / (now - f.prevT);
                wStill = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(IkStillLow, IkStillHigh, v / Mathf.Max(speedNow, 0.7f)));
            }
            if (steps && f.prevT > 0f && now > f.prevT + 1e-4f && now - f.prevT < 0.2f) { f.vx = (mx - f.prevX) / (now - f.prevT); f.vz = (mz - f.prevZ) / (now - f.prevT); }
            f.prevX = mx; f.prevZ = mz; f.prevT = now;
            f.w = wLow * wStill; f.wLow = wLow;
            f.fade = Mathf.MoveTowards(f.fade, 1f, dt * 8f);
            if (f.tilt.sqrMagnitude < 0.5f) f.tilt = Vector3.up;
            f.clear = Mathf.Min(heel.y - f.gHeel, ball.y - f.gBall) - Sole * s;
        }

        void FootIkRecast(ref IkLeg f, Transform ankle, Vector3 heel, Vector3 ball, float s)
        {
            float top = Mathf.Max(ankle.position.y, Mathf.Min(heel.y, ball.y) - Sole * s) + IkRayUp * s, rootY = transform.position.y;
            Vector3 nH = f.normal, nB = f.normal;
            bool hH = FootIkRay(heel, top, rootY, s, out f.gHeel, ref nH), hB = FootIkRay(ball, top, rootY, s, out f.gBall, ref nB);
            f.hit = hH || hB; f.ground = (f.gHeel + f.gBall) * 0.5f; f.normal = (nH + nB).normalized;
            f.castHeel = new Vector2(heel.x, heel.z); f.castBall = new Vector2(ball.x, ball.z);
            if (StepsOn) FootStepsRecast(ref f, heel, ball, top, rootY, s);
        }

        // The highest walkable floor under a point (the physics world, or the land's height if the ray finds none); true when a collider was met.
        bool FootIkRay(Vector3 p, float top, float rootY, float s, out float ground, ref Vector3 normal)
        {
            int n = Physics.SphereCastNonAlloc(new Vector3(p.x, top, p.z), IkRayRadius * s, Vector3.down, ikHits, (IkRayUp + IkRayDown) * s, IkMask, QueryTriggerInteraction.Ignore);
            FootIkRays++;
            float best = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                var h = ikHits[i];
                if (h.normal.y < 0.55f || h.point.y > rootY + IkAbove * s || h.point.y < rootY - IkBelow * s) continue;
                var c = h.collider;
                if (c == null || c is CharacterController || c.attachedRigidbody != null || OnFootHost.FeetIgnore(c)) continue;
                if (h.point.y > best)
                {
                    best = h.point.y; normal = h.normal;
#if UNITY_EDITOR
                    if (FootIkTrace && speedNow > 3f && h.point.y - rootY > 0.12f) Debug.Log($"FOOTIK high ground {h.point.y - rootY:0.00} m over the root at {h.point} on {c.name} ({c.GetType().Name}) of {(c.transform.parent != null ? c.transform.parent.name : "-")}, normal {h.normal}");
#endif
                }
            }
            bool hit = best > float.NegativeInfinity;
            ground = hit ? best : FloorAt(p);
            return hit;
        }

        // The swing foot at a runner's angles. The Mixamo run clips kick the trailing foot up behind the knee with the toes pointed hard down and turned out (the owner's picture, 2026-11-08). The foot's
        // turn against the lower leg (its local rotation against the one it has standing still, in the lower leg's frame) is taken apart into the ankle's flexion (about the hinge across the leg),
        // the twist (about the shin: the toe-out) and the roll; flexion beyond IkPlantarMax toes-down and toe-out beyond IkToeOutMax are turned back, in the share the foot is swinging, about the ankle,
        // the leg untouched. A foot on the ground (its planted weight) is left to the ground's own alignment.
        struct IkNeutral { public bool set; public Quaternion local; public Vector3 fwd, shin, hinge, up; public float outSign; }
        IkNeutral ikNL, ikNR;

        // The foot's rest against the lower leg, taken while the body stands still (the test calls it on a body it holds still).
        public void FootIkCalibrate()
        {
            if (!FindLegs() || Soles() == null) return;
            if (FixedFootRest(true, out var fl) && FixedFootRest(false, out var fr)) { ikNL = fl; ikNR = fr; return; }          // (the rest of Loco_Idle's stance, whatever idle the body stands in: HumanoidBody.FootRest)
            ikNL = Neutral(true); ikNR = Neutral(false);
        }

        IkNeutral Neutral(bool left)
        {
            var foot = left ? footL : footR;
            var n = new IkNeutral { set = false };
            if (!SolePoints(left, out Vector3 heel, out Vector3 ball) || foot.parent == null || foot.localPosition.sqrMagnitude < 1e-8f) return n;
            Quaternion inv = Quaternion.Inverse(foot.parent.rotation);          // (the frame the foot's local rotation is in: its parent, the lower leg bone or a helper under it)
            n.local = foot.localRotation;
            n.fwd = (inv * (ball - heel)).normalized;                             // along the sole, toward the toes
            Vector3 shin = foot.localPosition.normalized;                         // down the leg, to the ankle
            n.shin = (shin - Vector3.Dot(shin, n.fwd) * n.fwd).normalized;
            n.hinge = Vector3.Cross(n.fwd, n.shin).normalized;                    // across the leg: the toes turn toward the shin about it (plantar flexion)
            n.up = Vector3.Cross(n.fwd, n.hinge).normalized;
            Vector3 outward = inv * (left ? -transform.right : transform.right);
            n.outSign = Vector3.Dot(n.hinge, outward) >= 0f ? 1f : -1f;
            n.set = n.shin.sqrMagnitude > 0.5f && n.hinge.sqrMagnitude > 0.5f;
            return n;
        }

        // The foot's flexion (positive: the toes down), toe-out (positive: away from the other foot) and roll (what is left over) against its rest, in degrees; false until the rest is known.
        public bool FootIkAngles(bool left, out float plantar, out float toeOut, out float roll) => FootIkAngles(left, out plantar, out toeOut, out roll, out _, out _);

        // (rollAxis: the foot's long axis in the lower leg's frame, which the signed roll is about)
        bool FootIkAngles(bool left, out float plantar, out float toeOut, out float roll, out Vector3 rollAxis, out float rollSigned)
        {
            rollAxis = Vector3.forward; rollSigned = 0f;
            plantar = toeOut = roll = 0f;
            var n = left ? ikNL : ikNR;
            if (!n.set) return false;
            Quaternion d = (left ? footL : footR).localRotation * Quaternion.Inverse(n.local);
            Vector3 f = d * n.fwd;
            plantar = Mathf.Atan2(Vector3.Dot(f, n.shin), Vector3.Dot(f, n.fwd)) * Mathf.Rad2Deg;
            Quaternion unflex = Quaternion.AngleAxis(-plantar, n.hinge);
            Vector3 g = unflex * f;
            float tau = Mathf.Atan2(Vector3.Dot(g, n.hinge), Vector3.Dot(g, n.fwd)) * Mathf.Rad2Deg;
            toeOut = n.outSign * tau;
            Quaternion predicted = Quaternion.AngleAxis(plantar, n.hinge) * Quaternion.AngleAxis(-tau, n.shin);
            rollAxis = f;
            rollSigned = Vector3.SignedAngle(predicted * n.up, d * n.up, f);
            roll = Mathf.Abs(rollSigned);
            return true;
        }

        public string FootIkNeutralInfo(bool left) { var n = left ? ikNL : ikNR; return $"set {n.set} fwd {n.fwd} shin {n.shin} hinge {n.hinge} outSign {n.outSign}"; }

        void FootIkSwingPose(bool left, Transform ankle, float sw)
        {
            if (sw < 0.02f) return;
            var n = left ? ikNL : ikNR;
            if (!n.set || !FootIkAngles(left, out float plantar, out float toeOut, out float roll, out Vector3 rollAxis, out float rollSigned)) return;
            if (roll > 100f || Mathf.Abs(plantar) > 100f) return;          // (a frame of the knee fix, HumanoidBody.Legs: the shank swung round and the foot held where it was: not an angle of the ankle)
            if (plantar > IkPlantarMax)
                ankle.localRotation = Quaternion.AngleAxis(-(plantar - IkPlantarMax) * (1f - IkPlantarSoft) * sw, n.hinge) * ankle.localRotation;
            if (toeOut > IkToeOutMax)
                ankle.localRotation = Quaternion.AngleAxis(n.outSign * (toeOut - IkToeOutMax) * sw, n.shin) * ankle.localRotation;
            if (roll > IkRollMax)
                ankle.localRotation = Quaternion.AngleAxis(-Mathf.Sign(rollSigned) * (roll - IkRollMax) * sw, rollAxis) * ankle.localRotation;
        }

        // The heel and the ball of the sole in the world (for the tests and the lab).
        public bool SolePoints(bool left, out Vector3 heel, out Vector3 ball)
        {
            heel = ball = default;
            var so = Soles();
            if (so == null) return false;
            if (footL == null) FindFeet();
            var foot = left ? footL : footR; var toes = left ? toesL : toesR;
            if (foot == null || toes == null) return false;
            heel = foot.TransformPoint(left ? so.footL : so.footR); ball = toes.TransformPoint(left ? so.toesL : so.toesR);
            return true;
        }

        // After the other leg fixes: each foot turned to the slope and put on the ground.
        void FootIkEnd()
        {
            if (!ikOn) return;
#if UNITY_EDITOR
            long t0 = FootIkTimed ? System.Diagnostics.Stopwatch.GetTimestamp() : 0L;
#endif
            float s = ScaleY, dt = Time.deltaTime;
            liftHeldL = liftHeldR = 0f; groundLifted = 0f;
            StepsWarpEnd();                     // (the shorter stride: HumanoidBody.FootSteps)
            FootIkLeg(true, hipL, kneeL, ankleL, ref ikL, s, dt);
            FootIkLeg(false, hipR, kneeR, ankleR, ref ikR, s, dt);
#if UNITY_EDITOR
            if (FootIkTimed) FootIkTicksLegs += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
#endif
            ikSolves++; FootIkSolves++;
#if UNITY_EDITOR
            if (FootIkTrace && speedNow > 3f)
            {
                ikTr[0] += ikL.shift; ikTr[1] += ikR.shift; ikTr[2] = Mathf.Min(ikTr[2], ikL.shift); ikTr[3] = Mathf.Min(ikTr[3], ikR.shift); ikTr[4] = Mathf.Max(ikTr[4], ikL.shift); ikTr[5] = Mathf.Max(ikTr[5], ikR.shift);
                ikTr[6] += ikL.w; ikTr[7] += ikR.w; ikTr[8] += ikDrop; ikTr[9] += ikL.e; ikTr[10] += ikR.e; ikTr[11] += ikL.c0; ikTr[12] += ikR.c0;
                if (++ikTrN == 120)
                {
                    float k = 100f / ikTrN;
                    Debug.Log($"FOOTIK trace shift cm mean L {ikTr[0] * k:0.0} R {ikTr[1] * k:0.0}, min L {ikTr[2] * 100f:0.0} R {ikTr[3] * 100f:0.0}, max L {ikTr[4] * 100f:0.0} R {ikTr[5] * 100f:0.0}; planted mean L {ikTr[6] / ikTrN:0.00} R {ikTr[7] / ikTrN:0.00}; drop {ikTr[8] * k:0.0}; e L {ikTr[9] * k:0.0} R {ikTr[10] * k:0.0}; c0 L {ikTr[11] * k:0.0} R {ikTr[12] * k:0.0}");
                    Array.Clear(ikTr, 0, ikTr.Length); ikTrN = 0;
                }
            }
#endif
#if UNITY_EDITOR
            if (FootIkTimed) FootIkTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
#endif
        }

        void FootIkLeg(bool left, Transform hip, Transform knee, Transform ankle, ref IkLeg f, float s, float dt)
        {
            float w = f.w * f.fade * ikK;
            float air = left ? l2AirL : l2AirR;
            if (air > 0f) w *= 1f - Mathf.Clamp01(air);          // (a foot in a step of the stop, a start or a turn on the spot is in the air: HumanoidBody.Loco2Feet; nothing with the pass off)
            if (!(left ? ikNL : ikNR).set)
            {
                if (FixedFootRest(left, out var fixedRest)) { if (left) ikNL = fixedRest; else ikNR = fixedRest; }
                else if (speedNow <= 0.05f && sinceMove > 0.4f && f.w > 0.9f && !Acting) { if (left) ikNL = Neutral(true); else ikNR = Neutral(false); }
            }
            if (IkSwingPoseOn && !otherRig) FootIkSwingPose(left, ankle, Mathf.Max(1f - f.w * f.fade, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f * s, 0.05f * s, f.c0)) * f.fade) * ikK);          // (a foot more than a few centimetres over the clip's ground is swinging, whatever its speed)
            if (w > 0.01f && (IkParts & 8) == 0)
            {
                // The foot turned to the slope: the slope eased, the turn limited, the share that is planted.
                f.tilt = Vector3.Slerp(f.tilt, f.normal, 1f - Mathf.Exp(-dt * 12f));
                Quaternion q = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, f.tilt), IkTiltMax);
                q = Quaternion.Slerp(Quaternion.identity, q, w);
                if (Quaternion.Angle(Quaternion.identity, q) > 0.2f) ankle.rotation = q * ankle.rotation;
            }
            SolePoints(left, out Vector3 heel, out Vector3 ball);
            // The ground was cast where the feet were before the knee and foot fixes; a planted foot they moved (a sprint's toe-off, 5 to 6 cm) is cast again where it is, so that it does not land 2 cm in the ground or out of it.
            if (w > 0.5f && ((new Vector2(heel.x, heel.z) - f.castHeel).sqrMagnitude > IkRecast * IkRecast * s * s || (new Vector2(ball.x, ball.z) - f.castBall).sqrMagnitude > IkRecast * IkRecast * s * s))
                FootIkRecast(ref f, ankle, heel, ball, s);
            float clear = Mathf.Min(heel.y - f.gHeel, ball.y - f.gBall) - Sole * s;
            bool steps = StepsOn && (StepsParts & 4) == 0;
            float arc = 0f;
            if (steps)
            {
                // The third cast: the arch of the sole counts too; and the swing foot clears the ground under it and the ground ahead of it by a margin, lifted by what it lacks (an arc over the edge), not by the whole rise.
                clear = Mathf.Min(clear, (heel.y + ball.y) * 0.5f - f.gMid - Sole * s);
                if ((StepsParts & 2) == 0)
                {
                    float room = clear;
                    if (f.hasAhead) room = Mathf.Min(room, ball.y - f.gAhead - Sole * s);
                    room = Mathf.Min(room, Mathf.Min(heel.y - f.gHeel, ball.y - f.gBall) - Sole * s);
                    arc = FootSteps.ArcLift(room, s) * (1f - f.w) * f.fade * ikK;
                }
            }
            // A planted foot is put on the ground; one in the swing is lifted by the rise of the ground it comes to (against where the pelvis is now), so it clears a step or a slope.
            float swingLift = steps && (StepsParts & 2) == 0 ? arc : (IkParts & 4) != 0 ? 0f : Mathf.Max(0f, f.e + ikDrop) * (1f - f.w) * f.fade * ikK;
            float want = ((IkParts & 2) != 0 ? 0f : -clear * w) + swingLift;
            float smooth = steps && want > f.shift ? IkSmooth * 0.6f : IkSmooth;          // (up over an edge a little quicker than down)
            float shift = dt > 0f ? Mathf.SmoothDamp(f.shift, want, ref f.vel, smooth, Mathf.Infinity, dt) : want;
            if (shift < -clear) { shift = -clear; f.vel = 0f; }            // never below the ground: a sole under it is lifted at once, and one over it is lowered no further than it
            shift = Mathf.Clamp(shift, -IkMaxDown * s, IkMaxUp * s);
            f.shift = shift;
            if (Mathf.Abs(shift) > 0.0015f) RaiseLeg(hip, knee, ankle, shift, 0.3f * s * FallLegsPole());
            f.clear = clear + shift;
            if (left) clearL = f.clear; else clearR = f.clear;
        }
    }
}
