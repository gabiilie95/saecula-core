using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Step 4, P3 as ONE solve (docs/plans/anim-diagnosis-2026-11-23.md 4.2; job an3): the board and the arms. The arms pass was a row of steps that each moved the board or the left arm after the one before it:
    // the bash's clearance pushed the wrist before the guard ran, the guard drew the board in to the arm's reach and then pushed it out ahead of the neck, its grip passes pulled the board back onto a fist that fell
    // short (rf31: up to 15 cm, back through that clearance), the first person's fists parked the board again, and the shield's last step put the handle in the fist after the rigs (through it again).
    // Here, once a frame and in this order:
    //   1. the TARGET: the state gives the board's place and turn (readiness Relaxed/Alert/Combat, the carry, the guard, a blow's step aside, a bash's clip, the sling on the back, the eyes' own place, the roof),
    //      in a blow carried with the pelvis (a take's lunge took the body 0.3 to 0.5 m ahead of the root and away from a board left in the root's frame);
    //   2. the CLEARANCES on the target: the arm's reach (the board drawn in toward the shoulder), the old rules after it (the middle never brought nearer the neck than ShieldClearChest, or than the state put
    //      it if that was nearer; in a bash never nearer the chest than BashClearChest), then the BODY (BoardBody: the board's back out of the thighs and the pelvis);
    //   3. the ARM IK onto the handle (the two-bone solve, the fist along the bar, a few passes); where the fist still falls short the board goes onto the fist, but not into the body;
    //   4. the other arms as before (fist guard, parry, fingers, the rigs); then the board's FINAL place (the eyes' fists, on the back in the chest's frame, the handle in the fist after a fight), and the body
    //      bound once more on the board as it then stands, as the last word on it.
    // A bash is one of the states: the clip's fist carries the board by its handle (the dress hangs it 22 cm up the forearm, where the old step left it for the bash).
    // ANCIENT_SOLVER_BOARD=0: the passes' arm steps as they were (HumanoidBody.Passes PassArms). Cost: two or three dot products more a shield a frame than the old steps; nothing allocated.
    public partial class HumanoidBody
    {
        public static bool BoardSolverOn = Switches.Bool("ANCIENT_SOLVER_BOARD", true, true);
        public static bool BoardBashFist = true;                 // (the bash's board in the fist, not where the forearm hangs it)
        public static float BoardBashTurn = 0.25f;               // (how much of the clip's forearm turn the bash's board takes)
        public static float BoardFollowHips = Switches.Raw("ANCIENT_BOARD_FOLLOW") == "1" ? 1f : 0f;                // (how much of the pelvis' own way from the root, level, the board goes with in a blow)
        public static float BoardBehindFrom = 0.02f, BoardBehindFull = -0.08f;          // (metres at scale 1 of the board's middle ahead of the chest bone: the pelvis follow starts there and is whole here; a board in front is not moved)
        public static Vector2 BoardFollowDead = new Vector2(0.05f, 0f);          // (metres at scale 1 of the pelvis' way to the side and forward that the board does not follow)
        public static float BoardFistKeep = 0.04f;               // (metres at scale 1: after the arm, the body's bound takes the board no further than this off the fist; a board pushed out of a lunging thigh left the fist 13 cm off the handle)
        float bFollowW;
        // The arm's reach has the last word on the target (fix/board-reach, 2026-11-26): the body's bound pushed a tall board out of a runner's or a lunging man's raised thigh, beyond the reach the step before
        // it had just drawn it in to, and the arm went straight (equiprome and equippeoples: the shield elbow at 175 degrees in the run, the stop and the attack for every scutum and long board; the Rex's small
        // round board, which the bound was tuned on, is never pushed that far). After the bound the board is brought back into the reach by sliding it ACROSS the body's forward line (up and in toward the
        // shoulder's line), keeping how far ahead the push put it: drawn straight in toward the shoulder it came 3 to 4 cm nearer the chest (animeveryone, "the board stays in front of the chest": -0.03 m
        // without, -0.06/-0.07 with, the ROG 2026-11-26). Only a board pushed further ahead than the whole reach comes back along the forward line. ANCIENT_BOARD_REACH=0 for diagnosis: the bound's push as it was.
        public static bool BoardReachLast = Switches.Raw("ANCIENT_BOARD_REACH") != "0";
        public static int BoardReachBack;                      // (frames the reach drew a pushed board in again, for the tests)

        /// <summary>Frames the board solve ran (bodies with a shield seen), and how often its bound moved the board (target, fist, final), for the tests.</summary>
        public static int BoardSolves, BoardClearTarget, BoardClearFist, BoardClearFinal;
        /// <summary>The last frame's bound: the least the board's middle may be ahead of the neck (body units; 0 = none) and of the chest bone in a bash.</summary>
        public float BoardFloorNeck => bFloorNeck;
        float bFloorNeck, bFloorChest, bBashW, bFistsW;
        static readonly string boardTraceArg = Switches.Raw("ANCIENT_BOARD_TRACE") ?? "";
        public static bool BoardTrace = boardTraceArg.Length > 0 && boardTraceArg != "0";          // 1: the body a test marks (boardTraceMe); any other text: every body whose root's name holds it
        bool BoardTraceThis => boardTraceMe || (boardTraceArg != "1" && transform.root.name.IndexOf(boardTraceArg, System.StringComparison.OrdinalIgnoreCase) >= 0);          // (dev: a BOARDTRACE line a frame for the leader: the target at each step of the solve, in the body's frame)
        public bool boardTraceMe;
        string BtP(Vector3 w) { var l = transform.InverseTransformPoint(w) / Mathf.Max(0.1f, transform.lossyScale.y); return $"{l.x:+0.00;-0.00},{l.y:0.00},{l.z:+0.00;-0.00}"; }
        bool bFront, boardSolving;

        // P3 with the board solved once (see above): replaces PassArms when the switch is on.
        void PassArmsSolved(bool seen)
        {
            boardSolving = true;
            bFront = false; bFistsW = 0f;
            TrunkApply();                                       // (the trunk ledger, which holds the shoulders and the arms too, is put on before the arms are read: HumanoidBody.Solvers; P1 has normally done it)
            BoardSolve(seen);                                   // the target, the clearances, the arm on the handle
            ApplyFistGuard();                                   // the leader's guard with his weapon away (the board for the eyes' fists is placed below, in BoardFinal): see HumanoidBody.FistGuard
            ApplyParry();                                       // the leader's guard with a weapon and no shield: see HumanoidBody.NoShieldBlock
            ApplyWallBrace();                                   // the leader's empty hand to a wall he stands or walks beside (ANCIENT_BRACE): see HumanoidBody.Brace
            ApplyHands();
            ApplyEyesHand();                                    // see HumanoidBody.Eyes
            ApplyClimb();                                       // see HumanoidBody.Climb
            ApplyWorkRig();                                     // see HumanoidBody.Work
            ApplyMeleeGrip();                                   // see HumanoidBody.Melee
            ApplyImpactLockHand();                              // see HumanoidBody.ImpactLock
            if (raisedTool != null) ApplyRaisedOut();
            if (workLen > 0f) ApplyWork();
            else if (holding || holdEnv > 0.001f) ApplyHold();
            if (seen) ApplyCarry();                             // see HumanoidBody.Carry
            if (aimTool != null && seen) ApplyAim();            // see HumanoidBody.Aim
            BoardFinal();                                       // the board's last place, after every arm has done
            boardSolving = false;
        }

        // The body's bound on the board (its middle at `middle`, turned `pose`): the board kept out of the body (BoardBody), and on the target (`target`) the old rules as well: its middle ahead of the neck by
        // bFloorNeck (but for a bash's share) and ahead of the chest bone by bFloorChest in a bash, moving it forward only, by what the deeper of the two needs. Returns the metres it moved.
        float BoardClear(ref Vector3 middle, Quaternion pose, float scale, bool target, bool body = true)
        {
            if (!bFront) return 0f;
            float moved = 0f;
            if (target)
            {
                float need = 0f;
                if (gNeck != null && bFloorNeck > 0f)
                {
                    float z = Vector3.Dot(middle - gNeck.position, transform.forward) / scale;
                    need = Mathf.Max(need, (bFloorNeck - z) * (1f - bBashW));
                }
                if (bcChest != null && bBashW > 0f)
                {
                    float z = Vector3.Dot(middle - bcChest.position, transform.forward) / scale;
                    need = Mathf.Max(need, (bFloorChest - z) * bBashW);
                }
                if (need > 0.002f) { middle += transform.forward * (need * scale); moved += need * scale; }
            }
            if (body && BoardBodyOn) moved += BoardBody(ref middle, pose, scale);
            return moved;
        }

        // The body's bound once the arm has done: the board pushed out of the body by at most BoardFistKeep (it is on the fist by then; a board in a thigh by a few centimetres is less wrong than a fist a hand off the handle).
        float BoardClearKept(ref Vector3 middle, Quaternion pose, float scale)
        {
            Vector3 was = middle;
            float moved = BoardClear(ref middle, pose, scale, false), keep = BoardFistKeep * scale;
            if (moved > keep) { middle = was + (middle - was) * (keep / moved); moved = keep; }
            return moved;
        }

        // The body: the back of the board (a grid of points over it and round its lower rim, from the board's own mesh) kept out of the thighs and the pelvis (capsules round the bones), all but BoardBodySlack
        // of it (a board may brush the body; the old poses do, and a board pushed off every brush made the arm straight at a run). The chest and the belly are the old rules' (ahead of the neck): capsules round
        // them pushed every soldier's carried board 4 to 7 cm out, where the attachment checker sees nothing wrong. A lunge put a Latin clipeus' rim 6.8 cm into the left thigh
        // (equipfounding, the Rex's blow). The board is moved out level along the way its face looks, as far as the deepest point needs, twice at most. A capsule the board's circle cannot reach is not looked at.
        public static bool BoardBodyOn = true;
        public static float BoardThighR = 0.09f, BoardTrunkR = 0.13f, BoardBodySlack = 0.02f;          // metres at scale 1
        Transform bExtOf; float bExtR;
        static readonly HumanBodyBones[] bSegA = { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.Hips };
        static readonly HumanBodyBones[] bSegB = { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.Spine };
        readonly Transform[] bSegTa = new Transform[3], bSegTb = new Transform[3];
        readonly Vector3[] bPts = new Vector3[13];

        void BoardExtents()
        {
            if (bExtOf == guardShield) return;
            bExtOf = guardShield;
            bool any = false; var b = new Bounds();
            foreach (var mf in guardShield.GetComponentsInChildren<MeshFilter>(false))          // (once a board: a new board is a new transform)
            {
                var m = mf.sharedMesh; if (m == null) continue;
                Vector3 c = m.bounds.center, e = m.bounds.extents;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 q = guardShield.InverseTransformPoint(mf.transform.TransformPoint(c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z)));
                    if (!any) { b = new Bounds(q, Vector3.zero); any = true; } else b.Encapsulate(q);
                }
            }
            if (!any) { float h = Ancient.Combat.ShieldHold.HalfHeight(shieldKind) / Mathf.Max(0.01f, guardShield.lossyScale.x); b = new Bounds(Vector3.zero, new Vector3(0.08f, 2f * h, 1.2f * h)); }
            Vector3 ce = b.center, ex = b.extents; float xb = b.max.x;
            int k = 0;
            for (int yi = -1; yi <= 1; yi++) for (int zi = -1; zi <= 1; zi++) bPts[k++] = new Vector3(xb, ce.y + 0.6f * ex.y * yi, ce.z + 0.6f * ex.z * zi);
            bPts[k++] = new Vector3(xb, ce.y - ex.y, ce.z);
            bPts[k++] = new Vector3(xb, ce.y - 0.75f * ex.y, ce.z - 0.6f * ex.z); bPts[k++] = new Vector3(xb, ce.y - 0.75f * ex.y, ce.z + 0.6f * ex.z);
            bPts[k++] = new Vector3(xb, ce.y + ex.y, ce.z);
            bExtR = 0f; foreach (var q in bPts) bExtR = Mathf.Max(bExtR, q.magnitude);
        }

        float BoardBody(ref Vector3 middle, Quaternion pose, float scale)
        {
            if (guardShield == null) return 0f;
            if (bSegTa[0] == null) for (int i = 0; i < bSegA.Length; i++) { bSegTa[i] = Bone(bSegA[i]); bSegTb[i] = Bone(bSegB[i]); }
            BoardExtents();
            Vector3 dir = Vector3.ProjectOnPlane(pose * Vector3.left, transform.up);          // (the way the face looks, level)
            if (dir.sqrMagnitude < 1e-4f) return 0f;
            dir.Normalize();
            float s = guardShield.lossyScale.x, slack = BoardBodySlack * scale, moved = 0f;
            for (int it = 0; it < 2; it++)
            {
                float need = 0f;
                for (int g = 0; g < bSegA.Length; g++)
                {
                    Transform ta = bSegTa[g], tb = bSegTb[g];
                    if (ta == null || tb == null) continue;
                    Vector3 a = ta.position, b = tb.position;
                    float r = (g < 2 ? BoardThighR : BoardTrunkR) * scale - slack;
                    if (SegDist(middle, a, b) > bExtR * s + r) continue;          // (out of the board's reach)
                    for (int i = 0; i < bPts.Length; i++) need = Mathf.Max(need, OutOfLeg(middle + pose * (bPts[i] * s), a, b, r, dir));
                }
                if (need <= 0.003f * scale) break;
                middle += dir * need; moved += need;
            }
            return moved;
        }

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; float l2 = ab.sqrMagnitude;
            float t = l2 < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / l2);
            return (p - (a + ab * t)).magnitude;
        }

        // How far `p` must go along `dir` to be out of the capsule a-b of radius r (0 when it is out already).
        static float OutOfLeg(Vector3 p, Vector3 a, Vector3 b, float r, Vector3 dir)
        {
            Vector3 ab = b - a; float l2 = ab.sqrMagnitude;
            if (l2 < 1e-6f) return 0f;
            float t = Vector3.Dot(p - a, ab) / l2;
            Vector3 v, u;
            if (t > 0f && t < 1f) { Vector3 ax = ab / Mathf.Sqrt(l2); v = Vector3.ProjectOnPlane(p - a, ax); u = Vector3.ProjectOnPlane(dir, ax); }
            else { v = p - (t <= 0f ? a : b); u = dir; }
            float vv = v.sqrMagnitude;
            if (vv >= r * r) return 0f;
            float uu = u.sqrMagnitude;
            if (uu < 1e-4f) return 0f;
            float vu = Vector3.Dot(v, u);
            return (-vu + Mathf.Sqrt(Mathf.Max(0f, vu * vu - uu * (vv - r * r)))) / uu;
        }

        void BoardSolve(bool seen)
        {
            BoardSolves++;
            TickReadiness(Time.deltaTime);                                                                  // (relaxed, alert or in combat: HumanoidBody.Readiness)
            ApplyStance();                                                                                  // see HumanoidBody.Stance
            ApplySideOn();                                                                                  // see HumanoidBody.SwordSide
            shieldFinalOn = false;
            if (guardShield == null && guardW <= 0f && guardGoal <= 0f && shieldCarryW <= 0f && shieldBackW <= 0f) return;
            guardW = Mathf.MoveTowards(guardW, guardGoal, Time.deltaTime / Mathf.Max(0.01f, StatePosture(Ancient.Combat.PostureKind.Guard, guardW, guardGoal, GuardBlend)));          // (by the body's state: HumanoidBody.StatePostures)
            bool carry = ShieldCarryOn && shieldCarried && guardShield != null && (!mounted || RiderShieldOn) && climbFrame < Time.frameCount - 1;
            shieldCarryW = Mathf.MoveTowards(shieldCarryW, carry ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, Acting && carry ? 0.12f : CarryBlend2));
            bool back = ShieldBackOn && shieldCarried && guardShield != null && ShieldSlingWanted() && guardGoal <= 0f;          // (on foot HumanoidBody.Stow, on horseback the sheathed pose: HumanoidBody.ShieldUnderLoad)
            shieldBackW = Mathf.MoveTowards(shieldBackW, back ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, ShieldStowSeconds));
            LoadOverShield();                                         // (the pack over the slung board: HumanoidBody.ShieldUnderLoad)
            ShieldArmNote(seen, back);
            float held = Mathf.Max(guardW, Mathf.Max(shieldCarryW, shieldBackW));
            float bashFree = BashArmFree;                                                                   // (a bash's clip carries the board for a moment: HumanoidBody.BashArm; here it is one of the states of the target)
            if (guardShield == null) return;
            if (held <= 0f || !seen)
            {
                if (shieldHeld && !shieldDropped) { guardShield.localPosition = shieldRestPos; guardShield.localRotation = shieldRestRot; shieldHeld = false; }
                shCached = false;
                return;
            }
            bool steady = held >= 1f && guardW <= 0.001f && shieldBackW <= 0.001f && shieldActW <= 0.001f && bashFree <= 0f && !Acting && !mounted && !shieldDropped && !ReadyBlending;
            int step = ArmStep(), frame = Time.frameCount;
            if (steady && shCached && shieldHeld && step > 1 && !ArmDue(step, frame) && frame - shCachedFrame < step)
            {
                gUpper.localRotation = shUp; gFore.localRotation = shFore; guardShield.SetLocalPositionAndRotation(shLocPos, shLocRot);
                return;
            }
            shCached = false;
            if (shieldDropped) { }
            else if (!shieldHeld) { shieldRestPos = guardShield.localPosition; shieldRestRot = guardShield.localRotation; shieldHeld = true; }
            else { guardShield.localPosition = shieldRestPos; guardShield.localRotation = shieldRestRot; }     // back where the forearm carries it, for this frame's pose

            if (gUpper == null) { gUpper = Bone(HumanBodyBones.LeftUpperArm); gFore = Bone(HumanBodyBones.LeftLowerArm); gWrist = Bone(HumanBodyBones.LeftHand); gHips = Bone(HumanBodyBones.Hips); gNeck = Bone(HumanBodyBones.Neck) ?? Bone(HumanBodyBones.UpperChest); }
            if (bcChest == null) bcChest = Bone(HumanBodyBones.Chest) ?? gNeck;
            Transform upper = gUpper, fore = gFore, wrist = gWrist;
            if (upper == null || fore == null || wrist == null) return;
            float scale = Mathf.Max(0.1f, transform.lossyScale.y);

            // 1. The target: the state's place and turn (as ApplyGuard makes them).
            shieldActW = Mathf.MoveTowards(shieldActW, Acting && stance == Stance.Sword ? 1f : 0f, Time.deltaTime / 0.15f);
            Vector3 carryAt = mounted ? RiderShieldAt : ShieldCarryAt; float carryYaw = mounted ? RiderShieldYaw : ShieldCarryYaw, carryLean = mounted ? RiderShieldLean : ShieldCarryLean;
            if (!mounted) ReadyShield(ref carryAt, ref carryYaw, ref carryLean);
            Vector3 guardAt = GuardAt; float guardYaw = GuardYaw, guardLean = GuardLean;
            if (!mounted) Ancient.Combat.FirstPersonPose.Shield(this, ref carryAt, ref carryYaw, ref carryLean, ref guardAt, ref guardYaw, ref guardLean);
            SideOnShield(ref carryAt, ref carryYaw, ref guardAt, ref guardYaw, ref guardLean);
            RunFeelShield(ref carryAt, ref carryYaw, ref carryLean);
            Vector3 middle = transform.TransformPoint(Vector3.Lerp(carryAt, guardAt, guardW) + shieldAtBias + Vector3.left * ((ShieldActingOut + shieldActBias) * shieldActW * (1f - guardW))) + ShieldPushOffset();
            Quaternion pose = ShieldPose(Mathf.Lerp(carryYaw, guardYaw, guardW) + shieldYawBias, Mathf.Lerp(carryLean, guardLean, guardW));
            RoofShield(ref middle, ref pose);
            middle = BoardSlew(middle, upper, scale, bashFree);          // see HumanoidBody.BoardSlew
            // In a blow the board may go with the pelvis: the state's place is in the root's frame, and a whole-body take's lunge carries the hips 0.3 m and more ahead of the root, the chest with them, and left
            // the board behind the chest (animeveryone: a soldier's board 0.34 to 0.5 m behind at the start of the pack's third blows). The pelvis' own way (level, forward of the root, beyond a few centimetres to the
            // side) is followed below only when the board has come to the chest's plane or behind it (BoardBehindFrom to BoardBehindFull, smoothly): a blow that keeps it in front is as it was (a follow in every blow
            // locked the Rex's arm straight in his lunge, the equipfounding checker's high row). OFF (ANCIENT_BOARD_FOLLOW=1 to try it): it takes the soldiers' frames behind the chest from 184-311 to 0-5, but
            // leaves the Rex's arm at 174 degrees (a new medium row) and the board jumping 0.36 m as the spin starts; the spin takes themselves (RM_combo_04/06_attack_03, the chest 150-180 degrees off the root) are the cause.
            bFollowW = Mathf.MoveTowards(bFollowW, Acting && BoardFollowHips > 0f ? 1f : 0f, Time.deltaTime / 0.12f);
            Vector3 followVec = Vector3.zero, followBy = Vector3.zero;
            if (bFollowW > 0f && gHips != null)
            {
                Vector3 h = transform.InverseTransformPoint(gHips.position) / scale;
                float fx = Mathf.Sign(h.x) * Mathf.Max(0f, Mathf.Abs(h.x) - BoardFollowDead.x), fz = Mathf.Max(0f, h.z - BoardFollowDead.y);
                followVec = transform.TransformVector(new Vector3(fx, 0f, fz)) * (BoardFollowHips * bFollowW);
            }
            if (gHips != null && gNeck != null && ShieldTiltFollow > 0f)
            {
                Vector3 spine = gNeck.position - gHips.position;
                if (spine.sqrMagnitude > 1e-6f)
                {
                    var tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(transform.up, spine.normalized), ShieldTiltFollow * SideTiltKeep);
                    middle = gHips.position + tilt * (middle - gHips.position);
                    pose = tilt * pose;
                }
            }
            if (shieldBackW > 0f)
            {
                if (!backCal) CalibrateBack();
                BackSlot(out Vector3 hereB, out Quaternion poseB);
                hereB += transform.TransformVector(ShieldBackOffset());
                Vector3 f = transform.InverseTransformPoint(middle), b = transform.InverseTransformPoint(hereB);
                float bw = shieldBackW;
                float zw = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(bw / 0.5f)), xw = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((bw - 0.4f) / 0.6f));
                middle = transform.TransformPoint(new Vector3(Mathf.Lerp(f.x, b.x, xw) - ShieldBackSwing * transform.lossyScale.y * Mathf.Sin(Mathf.PI * bw), Mathf.Lerp(f.y, b.y, bw), Mathf.Lerp(f.z, b.z, zw)));
                pose = Quaternion.Slerp(pose, poseB, bw);
            }
            if (followVec.sqrMagnitude > 1e-8f && bcChest != null && shieldBackW < 0.001f)
            {
                float zc = Vector3.Dot(middle - bcChest.position, transform.forward) / scale, fz = Vector3.Dot(followVec, transform.forward) / scale;
                if (fz > 1e-3f) { followBy = followVec * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(BoardBehindFrom, BoardBehindFull, zc)); middle += followBy; }
            }
            // The bound is taken from the state's own place: never nearer the neck than ShieldClearChest, or than the state put it if that is nearer (an idle that holds it close, a board on its way to the back,
            // is not pushed out; the steps after this one are what it holds back).
            bFront = !shieldDropped && shieldBackW < 0.999f;
            float zState = gNeck != null ? Vector3.Dot(middle - followBy - gNeck.position, transform.forward) / scale : ShieldClearChest;          // (the pelvis follow is not counted: the floor is the old one, and the reach may take the follow back where the arm cannot hold it)
            bFloorNeck = Mathf.Min(ShieldClearChest, zState);
            bBashW = bashFree; bFloorChest = BashClearChest;
            // A bash: the clip's arm carries the board (where the forearm holds it now), by the bash's share.
            // On the forearm as the dress hangs it the handle is a hand's length up the arm from the fist (22 cm on the baked scutum) and the board turns with the forearm (a scutum lay on its side across the
            // chest at the punch): in the solve the clip's fist carries the board by its handle, the board upright as the state holds it but for BoardBashTurn of the forearm's turn.
            if (bashFree > 0f)
            {
                Vector3 clipAt = guardShield.position; Quaternion clipRot = guardShield.rotation;
                if (BoardBashFist) { clipRot = Quaternion.Slerp(pose, clipRot, BoardBashTurn); clipAt = FistMiddle(true) - clipRot * Vector3.right * (ShieldHandleX * scale); }
                middle = Vector3.Lerp(middle, clipAt, bashFree); pose = Quaternion.Slerp(pose, clipRot, bashFree);
            }

            string bt = BoardTrace && BoardTraceThis ? $"BOARDTRACE {transform.root.name} f{Time.frameCount} held {held:0.00} guard {guardW:0.00} carry {shieldCarryW:0.00} back {shieldBackW:0.00} bash {bashFree:0.00} act {shieldActW:0.00} hips {(gHips != null ? BtP(gHips.position) : "-")} neck {(gNeck != null ? BtP(gNeck.position) : "-")} shoulder {BtP(upper.position)} state {BtP(middle)} floor {bFloorNeck:0.00} rest {BtP(guardShield.position)} restHandle {BtP(guardShield.position + guardShield.rotation * Vector3.right * (ShieldHandleX * scale))} fist0 {BtP(FistMiddle(true))}" : null;
            // 2. The clearances: the arm's reach (the board drawn in toward the shoulder beyond the reach of an elbow bent elbowMax degrees), then the body's bound, which has the last word.
            float armW = Mathf.Max(guardW, shieldCarryW) * (1f - shieldBackW);
            bool blow = Acting && stance == Stance.Sword && shieldBackW <= 0.001f && guardW <= 0.001f && BlowClipPlaying();
            float elbowMax = ReadyElbowMax(blow ? ShieldElbowBlow : ShieldElbowMax);
            float reachW = armW * (1f - bashFree);                                                          // (the clip's own board in a bash is where its arm is)
            bool reachOn = reachW > 0f && elbowMax > 0f;
            if (reachOn) BoardReach(ref middle, pose, scale, upper, fore, wrist, elbowMax, reachW);
            bool bounded = BoardClear(ref middle, pose, scale, true) > 0f;
            if (bounded && reachOn && BoardReachLast && BoardReachSlide(ref middle, pose, scale, upper, fore, wrist, elbowMax, reachW))
            {
                BoardReachBack++;
                BoardClear(ref middle, pose, scale, true, false);          // (the neck's floor again, not the thighs': it bites only where the board came back along the forward line)
            }
            if (bounded) BoardClearTarget++;
            if (bt != null) bt += $" bound {BtP(middle)} elbowMax {elbowMax:0}";

            // 3. The arm onto the handle. In a bash the arm is the clip's, but where the bound moved the board the arm goes with it (the old BashArmClear).
            Vector3 grip = middle + pose * Vector3.right * (ShieldHandleX * scale);
            Vector3 aim = grip - (wrist.position - fore.position).normalized * 0.07f * scale;
            Vector3 pole = upper.position + transform.TransformDirection(Vector3.Lerp(ShieldCarryPole, GuardPole, guardW));
            float ikW = armW * (1f - bashFree);
            if (bashFree > 0f && (bounded || BoardBashFist)) ikW = Mathf.Max(ikW, armW * bashFree);          // (the clip's arm, brought to the board where the bound or the fist moved it)
            SolveTwoBone(upper, fore, wrist, aim, pole, ikW);
            if (ikW > 0.01f && ShieldAlignHand && !shieldDropped)
            {
                float bend = ShieldBendFor(blow);          // (a blow's bend, or on a kite or an oval the wrist's reach in any state: HumanoidBody.GripKite)
                RollBoardToForearm(fore, wrist, ref pose, ikW);          // (a round board turned so its bar is not along the forearm: HumanoidBody.GripFloor)
                AlignShieldHand(fore, wrist, pose, ikW, bend);
                Vector3 miss = grip - FistMiddle(true), adj = Vector3.zero;
                for (int pass = 0, passes = bend > 0f ? 4 : 3; pass < passes && miss.sqrMagnitude > (pass == 0 ? 1e-5f : 4e-6f) * scale * scale; pass++)
                {
                    adj += miss;
                    SolveTwoBone(upper, fore, wrist, aim + adj, pole, ikW); AlignShieldHand(fore, wrist, pose, ikW, bend);
                    miss = grip - FistMiddle(true);
                }
                // The fist still short of the handle: the board rides on the hand, not the hand left off the board; but the bound stands (a fist drawn into the chest does not take the board there).
                if (miss.sqrMagnitude > 2.25e-4f * scale * scale)
                {
                    middle -= Vector3.ClampMagnitude(miss, 0.15f * scale) * ikW;
                    if (BoardClearKept(ref middle, pose, scale) > 0f) BoardClearFist++;
                }
            }

            if (bt != null) Debug.Log(bt + $" fist {BtP(FistMiddle(true))} grip {BtP(grip)} ikW {ikW:0.00} final {BtP(middle)} elbow {Vector3.Angle(upper.position - fore.position, wrist.position - fore.position):0}");
            // 4. The board, blended from where the arm now carries it to where it is held.
            Vector3 target = Vector3.Lerp(guardShield.position, middle, held);
            if (held < 1f && ShieldClearZ > 0f)
            {
                float z = Vector3.Dot(target - transform.position, transform.forward) / scale, zmin = ShieldClearZ * (1f - shieldBackW);
                if (z < zmin) target += transform.forward * ((zmin - z) * scale * Mathf.Clamp01(held * 4f));
            }
            if (readyRelaxW > 0f) target += ReadyHang(scale);
            if (!shieldDropped) guardShield.SetPositionAndRotation(target, Quaternion.Slerp(guardShield.rotation, pose, held));
            ShieldFinalRecord();
            if (steady && step > 1) { shUp = upper.localRotation; shFore = fore.localRotation; guardShield.GetLocalPositionAndRotation(out shLocPos, out shLocRot); shCached = true; shCachedFrame = frame; }
        }

        // The arm's reach: beyond the reach of an elbow bent elbowMax degrees the board is drawn in toward the shoulder (the 7 cm is the fist's way on from the wrist along the forearm; in the ready poses the
        // reach is measured to the wrist's target and the limit is the chord alone, gate triage 2026-11-22). True when it moved the board.
        bool BoardReach(ref Vector3 middle, Quaternion pose, float scale, Transform upper, Transform fore, Transform wrist, float elbowMax, float reachW)
        {
            float la = (fore.position - upper.position).magnitude, lb = (wrist.position - fore.position).magnitude;
            float chord = Mathf.Sqrt(Mathf.Max(0f, la * la + lb * lb - 2f * la * lb * Mathf.Cos(elbowMax * Mathf.Deg2Rad)));
            float dmax = chord + 0.07f * scale;
            Vector3 toGrip = middle + pose * Vector3.right * (ShieldHandleX * scale) - upper.position;
            float dist = toGrip.magnitude;
            float rk = ReadyStill * (1f - SideOnWeight) * Mathf.Max(readyAlertW, readyRelaxW);
            if (rk > 0f)
            {
                Vector3 toAim = toGrip - (wrist.position - fore.position).normalized * (0.07f * scale);
                dist = Mathf.Lerp(dist, toAim.magnitude, rk); dmax = Mathf.Lerp(dmax, chord, rk);
            }
            if (dist <= dmax || toGrip.sqrMagnitude < 1e-8f) return false;
            middle -= toGrip.normalized * ((dist - dmax) * reachW);
            return true;
        }

        // The reach after the body's bound: the handle brought within the same reach, but across the body's forward line (the part of the shoulder-to-handle line that is not forward is shortened), so the board
        // stays as far ahead of the chest as the bound put it and rises toward the shoulder instead; along the forward line only when that part alone is beyond the reach. True when it moved the board.
        bool BoardReachSlide(ref Vector3 middle, Quaternion pose, float scale, Transform upper, Transform fore, Transform wrist, float elbowMax, float reachW)
        {
            float la = (fore.position - upper.position).magnitude, lb = (wrist.position - fore.position).magnitude;
            float chord = Mathf.Sqrt(Mathf.Max(0f, la * la + lb * lb - 2f * la * lb * Mathf.Cos(elbowMax * Mathf.Deg2Rad)));
            float rk = ReadyStill * (1f - SideOnWeight) * Mathf.Max(readyAlertW, readyRelaxW);
            float dmax = chord + 0.07f * scale * (1f - rk);
            Vector3 v = middle + pose * Vector3.right * (ShieldHandleX * scale) - upper.position - (wrist.position - fore.position).normalized * (0.07f * scale * rk);
            if (v.sqrMagnitude <= dmax * dmax) return false;
            Vector3 fwd = transform.forward;
            float f = Vector3.Dot(v, fwd);
            Vector3 across = v - fwd * f, to;
            if (Mathf.Abs(f) < dmax && across.sqrMagnitude > 1e-8f) to = fwd * f + across.normalized * Mathf.Sqrt(dmax * dmax - f * f);
            else to = fwd * (Mathf.Sign(f) * dmax);
            middle += (to - v) * reachW;
            return true;
        }

        // The board's last place, after the arms: on the back where the chest says (the work rig's arm has moved since), the handle in the fist after a fight, the board for the eyes' fists; then the body's bound.
        void BoardFinal()
        {
            if (bFistsW > 0.001f) ParkShieldForFists(bFistsW);  // the eyes' fists up: the board where the eyes carry it (see HumanoidBody.FirstPerson), before the back slot as it was
            ApplyShieldFinal();                                 // see HumanoidBody.ShieldWork
            if (!bFront || guardShield == null || shieldDropped || shieldBackW > 0.001f) return;
            Vector3 p = guardShield.position;
            if (BoardClearKept(ref p, guardShield.rotation, Mathf.Max(0.1f, transform.lossyScale.y)) > 0f) { guardShield.position = p; BoardClearFinal++; }
        }
    }
}
