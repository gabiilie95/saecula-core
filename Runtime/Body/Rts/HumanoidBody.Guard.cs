using UnityEngine;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The guard (the founder blocking): the shield is held up in front of the left shoulder, its face to the front and its top up, and the left hand is put on its grip behind the
    // middle of the board. The shield rides on the left forearm (HumanoidDress), turned for the arm as the sword-and-shield idle carries it; in the Mixamo block clips the forearm is
    // somewhere else (the shield came up sideways, its face to the left, or lay on its side), so while the guard is up the pose is made rather than borrowed: the shield is put where a
    // man holds it and the arm is solved onto its grip (the same two-bone solve as the second hand on a tool, HumanoidBody.Reach). The clip still gives the sword arm and the body.
    // It blends in and out over `GuardBlend` seconds, and when it is out the shield is exactly where the forearm carries it.
    //
    // A shield is carried the same way when its bearer is on the move or stands without the sword stance's own guard: in front of the left side at the height of the hip, the
    // arm bent, the shield tilted out (docs/HUMAN_ART_PASS.md). The walking loops let the left arm hang, and a shield riding on a hanging forearm drags its rim along the ground
    // or through the thigh (a scutum is 1.16 m tall). The carry is the same solve as the guard with another pose, and the guard blends from it.
    public partial class HumanoidBody
    {
        public Transform guardShield;                       // the shield's root (HumanoidDress.shield), set by whoever dresses the body
        float guardW, guardGoal, shieldCarryW, shieldBackW, shieldActW;
        public bool shieldDropped;                          // the shield has been let go of (a death): the arm fades out of its pose, the shield is left where it fell (BodyVisuals.Drop)
        public bool shieldCarried;                          // a shield is on the arm and may be carried in front (set by BodyVisuals; not for riders)
        public static bool ShieldCarryOn = true;
        public static float CarryBlend2 = Ancient.Combat.ResponseTable.ShieldCarry;
        // The carried pose (as GuardAt and the rest, for the shield at rest on the arm): the middle of the board, how far the face turns out and its top leans back, the elbow's pole.
        public static Vector3 ShieldCarryAt = new Vector3(-0.26f, 1.0f, 0.32f);
        public static float ShieldCarryYaw = 8f, ShieldCarryLean = 12f;
        public static Vector3 ShieldCarryPole = new Vector3(-0.45f, -0.5f, -0.05f);
        // At work (two hands on a tool, a stroke by hand) the shield is slung on the back: the left arm is free, and a shield on a bent, working arm swung through the ground.
        public static bool ShieldBackOn = true;
        public static Vector3 ShieldBackAt = new Vector3(0f, 1.2f, -0.31f);
        public static float ShieldBackYaw = 180f, ShieldBackLean = 6f;
        // A rider's shield: out in front of the left thigh and the knee (resting along the thigh it went 8 cm into it), the arm bent up to it.
        public static bool RiderShieldOn = true;
        public static Vector3 RiderShieldAt = new Vector3(-0.30f, 1.2f, 0.50f);
        public static float RiderShieldYaw = 20f, RiderShieldLean = 10f;
        public static float ShieldActingOut = 0.12f;          // metres at full size
        public static float ShieldTiltFollow = 0.9f;         // how far the shield in front follows the lean of the trunk (the one on the back follows it all the way)
        public static float ShieldBackSwing = 0.45f;          // how far out to the left it swings on its way between the front and the back
        // The baked scutum wraps further round its bearer than the procedural board did, so it is carried a little further out, turned a little more out, and slung a little further back
        // (EquipRome sets these for a Roman figure with one; zero is the old pose): body units in the body's own axes, degrees.
        public Vector3 shieldAtBias, shieldBackBias; public float shieldYawBias, shieldActBias, shieldGripBias;
        public float ShieldHandleX => GuardGrip + shieldGripBias;          // how far behind the board's middle the handle is (body units): the fist is put there, the baked scutum's bar is built there
        public static float ShieldClearZ = 0.30f;            // the least the middle of the board is ahead of the body's middle while it comes in (the chest is 0.14 deep, a scutum wraps 0.12 toward it)
        bool shieldHeld;
        Vector3 shieldRestPos; Quaternion shieldRestRot;

        public static float GuardBlend = Ancient.Combat.ResponseTable.Guard;
        // Where the middle of the shield is held, in the body's own frame (x to the right, y up, z forward; metres at body scale 1): in front of the left shoulder, at chest height.
        public static Vector3 GuardAt = new Vector3(-0.17f, 1.17f, 0.40f);
        // How far the face turns from straight ahead (degrees, to the right: it covers a little of the middle), and how far its top leans back.
        public static float GuardYaw = 10f, GuardLean = 8f;
        // How far behind the board's middle the fist is (the handle), and the elbow's pole: down, out to the side and a little back.
        public static float GuardGrip = 0.055f;
        public static Vector3 GuardPole = new Vector3(-0.35f, -0.5f, -0.05f);

        public static float ShieldClearChest = 0.26f;          // the least the middle of the board is held ahead of the base of the neck when it is drawn in to the arm (the chest is 0.14 deep, a scutum wraps 0.12)
        public static float ShieldWristBend = 12f;            // how far the wrist may bend, degrees, to bring the knuckles along the handle when the forearm lies nearly along it (0 leaves the hand continuing the forearm)
        public static float ShieldElbowBlow = 118f;           // the same in a blow with the sword stance out (112 drew a scutum 8.1 cm into the upper chest at the end of a thrust; 124 makes 68 elbows medium); the guard and the carry keep ShieldElbowMax
        public static float ShieldElbowMax = 112f;            // the straightest the shield arm is made to be (the angle at the elbow, degrees); 0 leaves the pose as the body fixes it
        public static bool ShieldAlignHand = Switches.Raw("ANCIENT_SHIELD_ALIGN") != "0";          // (=0: the old hand, for the lab's before)
        Transform gIndex, gLittle;
        // Turn the left hand about the wrist so that the line of its knuckles lies along the shield's bar and the fingers point on along the forearm (by `w` of the way).
        void AlignShieldHand(Transform fore, Transform wrist, Quaternion pose, float w, float bend = 0f)
        {
            if (gIndex == null) { gIndex = Bone(HumanBodyBones.LeftIndexProximal); gLittle = Bone(HumanBodyBones.LeftLittleProximal); }
            if (gIndex == null || gLittle == null) return;
            Vector3 across = pose * Vector3.forward;
            Vector3 kCur = (gIndex.position - gLittle.position).normalized;
            Vector3 dCur = ((gIndex.position + gLittle.position) * 0.5f - wrist.position).normalized;
            Vector3 dDes = (wrist.position - fore.position).normalized;
            Vector3 kDes = Vector3.Dot(kCur, across) >= 0f ? across : -across;
            if (dCur.sqrMagnitude < 0.5f) return;
            // The hand continues the forearm, with the knuckles along the bar. In a blow the forearm may lie nearly along the bar (a turned board, a twisted trunk), and a hand that continues it cannot
            // have its knuckles along the bar too (they are square to it): it was left as the clip had it, knuckles 87 to 89 degrees off the bar. In a blow (`bend` is ShieldWristBend, else 0) the wrist bends instead, up to that many degrees
            // toward square to the bar, which is what a wrist does, and the knuckles come as near the bar as that lets them.
            float dk = Vector3.Dot(dDes, kDes);
            if (bend <= 0f && Mathf.Abs(dk) > 0.95f) return;          // (outside a blow the hand is left as the clip had it, as it always was)
            if (Mathf.Abs(dk) > 0.6f && bend > 0f)
            {
                Vector3 square = dDes - dk * kDes;
                if (square.sqrMagnitude > 1e-6f)
                {
                    float off = Mathf.Asin(Mathf.Clamp01(Mathf.Abs(dk))) * Mathf.Rad2Deg;          // how far the forearm is from square to the bar
                    dDes = Vector3.Slerp(dDes, square.normalized, Mathf.Min(1f, bend / Mathf.Max(off, 0.01f))).normalized;
                }
            }
            Quaternion q = Quaternion.LookRotation(dDes, kDes) * Quaternion.Inverse(Quaternion.LookRotation(dCur, kCur));
            if (w < 1f) q = Quaternion.Slerp(Quaternion.identity, q, w);
            wrist.rotation = q * wrist.rotation;
        }

        // The shield's turn for a yaw (the face turned that far from straight ahead) and lean (its top back that far), in the body's axes.
        Quaternion ShieldPose(float yaw, float lean)
        {
            Vector3 face = Quaternion.AngleAxis(yaw, transform.up) * transform.forward;
            Vector3 up = Quaternion.AngleAxis(-lean, Vector3.Cross(transform.up, face)) * transform.up;
            Vector3 across = Vector3.Cross(-face, up);
            return Quaternion.LookRotation(across, up);
        }

        // Where the shield rides on the back, kept in the chest bone's own frame, taken from the body standing as it is made.
        Transform chestBone; Vector3 backLocalPos; Quaternion backLocalRot; bool backCal;
        public void CalibrateBack()
        {
            backCal = true;
            chestBone = Bone(HumanBodyBones.UpperChest) ?? Bone(HumanBodyBones.Chest);
            if (chestBone == null) return;
            backLocalPos = chestBone.InverseTransformPoint(transform.TransformPoint(ShieldBackAt));
            backLocalRot = Quaternion.Inverse(chestBone.rotation) * ShieldPose(ShieldBackYaw, ShieldBackLean);
            CalibrateBackHips();                                // (and in the hips' frame: HumanoidBody.Stow)
        }

        public void SetGuard(bool on) { guardGoal = on ? 1f : 0f; }
        public float GuardWeight => guardW;
        public float ShieldBackWeight => shieldBackW;           // how far the shield is slung on the back (for work)

        // The arm that carries the shield, as the arm that carries a tool (HumanoidBody.Carry): beyond BodyVisuals.HoldDistance of the camera it is worked out on every lodStep-th frame
        // and the local turns of the two bones and the shield are put back on the frames between. Not worked out at all for a body nobody sees (its weights run on, so that it is in
        // the pose when it comes into view).
        Transform gUpper, gFore, gWrist, gHips, gNeck;
        Quaternion shUp, shFore, shLocRot; Vector3 shLocPos; bool shCached; int shCachedFrame;

        void ApplyGuard(bool seen)
        {
            TickReadiness(Time.deltaTime);                                                                  // (relaxed, alert or in combat: HumanoidBody.Readiness)
            ApplyStance();                                                                                  // the Roman leader's side-on stance behind the shield: see HumanoidBody.Stance
            ApplySideOn();                                                                                  // the side-on sword set: the head back to the foe (HumanoidBody.SwordSide; nothing without the set)
            shieldFinalOn = false;
            if (guardShield == null && guardW <= 0f && guardGoal <= 0f && shieldCarryW <= 0f && shieldBackW <= 0f) return;            // (nobody with a shield: nothing)
            guardW = Mathf.MoveTowards(guardW, guardGoal, Time.deltaTime / Mathf.Max(0.01f, StatePosture(Ancient.Combat.PostureKind.Guard, guardW, guardGoal, GuardBlend)));          // (by the body's state: HumanoidBody.StatePostures)
            bool carry = ShieldCarryOn && shieldCarried && guardShield != null && (!mounted || RiderShieldOn) && climbFrame < Time.frameCount - 1;          // (the sword stance's idle held the shield across the chest, 8 cm into it, and its blows dropped the shield arm into the ground: it is carried like anyone's)
            shieldCarryW = Mathf.MoveTowards(shieldCarryW, carry ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, Acting && carry ? 0.12f : CarryBlend2));       // (quicker when a blow is on: the arm was not on the shield for the first third of it)
            bool back = ShieldBackOn && shieldCarried && guardShield != null && ShieldSlingWanted() && guardGoal <= 0f;          // (on foot HumanoidBody.Stow, on horseback the sheathed pose: HumanoidBody.ShieldUnderLoad)          // (the rule is in HumanoidBody.Stow)
            shieldBackW = Mathf.MoveTowards(shieldBackW, back ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, ShieldStowSeconds));
            LoadOverShield();                                         // (the pack over the slung board: HumanoidBody.ShieldUnderLoad)
            ShieldArmNote(seen, back);                                // (how far the left fist is on the shield's handle: the work rig leaves it there, HumanoidBody.ShieldWork)
            float held = Mathf.Max(guardW, Mathf.Max(shieldCarryW, shieldBackW));
            float bashFree = BashArmFree; held *= 1f - bashFree;                                                                // (a bash's clip carries the board for a moment: HumanoidBody.BashArm)
            if (guardShield == null) return;
            if (bashFree > 0f && seen) { if (gUpper == null) { gUpper = Bone(HumanBodyBones.LeftUpperArm); gFore = Bone(HumanBodyBones.LeftLowerArm); gWrist = Bone(HumanBodyBones.LeftHand); gHips = Bone(HumanBodyBones.Hips); gNeck = Bone(HumanBodyBones.Neck) ?? Bone(HumanBodyBones.UpperChest); } BashArmClear(bashFree); }          // (the clip's arm may not draw the board into the chest: HumanoidBody.BashArm)
            if (held <= 0f || !seen)
            {
                if (shieldHeld && !shieldDropped) { guardShield.localPosition = shieldRestPos; guardShield.localRotation = shieldRestRot; shieldHeld = false; }
                shCached = false;
                return;
            }
            bool steady = held >= 1f && guardW <= 0.001f && shieldBackW <= 0.001f && shieldActW <= 0.001f && !Acting && !mounted && !shieldDropped && !ReadyBlending;          // (a board still moving from one state of readiness to another is worked out every frame, not replayed)
            int step = ArmStep(), frame = Time.frameCount;
            if (steady && shCached && shieldHeld && step > 1 && !ArmDue(step, frame) && frame - shCachedFrame < step)
            {
                gUpper.localRotation = shUp; gFore.localRotation = shFore; guardShield.SetLocalPositionAndRotation(shLocPos, shLocRot);
                return;
            }
            shCached = false;
            if (shieldDropped) { }                                                                         // (let go of: the arm still lets go of the pose over its fraction of a second, the shield is not touched)
            else if (!shieldHeld) { shieldRestPos = guardShield.localPosition; shieldRestRot = guardShield.localRotation; shieldHeld = true; }
            else { guardShield.localPosition = shieldRestPos; guardShield.localRotation = shieldRestRot; }     // back where the forearm carries it, for this frame's pose

            if (gUpper == null) { gUpper = Bone(HumanBodyBones.LeftUpperArm); gFore = Bone(HumanBodyBones.LeftLowerArm); gWrist = Bone(HumanBodyBones.LeftHand); gHips = Bone(HumanBodyBones.Hips); gNeck = Bone(HumanBodyBones.Neck) ?? Bone(HumanBodyBones.UpperChest); }
            Transform upper = gUpper, fore = gFore, wrist = gWrist;
            if (upper == null || fore == null || wrist == null) return;
            float scale = Mathf.Max(0.1f, transform.lossyScale.y);

            // The pose: the middle of the board, and the way it faces (its own x is the thickness, the face toward -x; y is up; z is across).
            // (the carry and the guard blend with each other, and either with the sling on the back)
            // (While the sword arm is at its blow the shield is held a hand's breadth further out to the left, off the line the blade crosses.)
            shieldActW = Mathf.MoveTowards(shieldActW, Acting && stance == Stance.Sword ? 1f : 0f, Time.deltaTime / 0.15f);
            Vector3 carryAt = mounted ? RiderShieldAt : ShieldCarryAt; float carryYaw = mounted ? RiderShieldYaw : ShieldCarryYaw, carryLean = mounted ? RiderShieldLean : ShieldCarryLean;
            if (!mounted) ReadyShield(ref carryAt, ref carryYaw, ref carryLean);
            Vector3 guardAt = GuardAt; float guardYaw = GuardYaw, guardLean = GuardLean;
            if (!mounted) Ancient.Combat.FirstPersonPose.Shield(this, ref carryAt, ref carryYaw, ref carryLean, ref guardAt, ref guardYaw, ref guardLean);          // (the eyes' own places for the board, lower and out to the left: Combat/FirstPersonPose.cs)
            SideOnShield(ref carryAt, ref carryYaw, ref guardAt, ref guardYaw, ref guardLean);                             // (the side-on sword set: the board placed in the turned body, its face to the unit's front: HumanoidBody.SwordSide)
            RunFeelShield(ref carryAt, ref carryYaw, ref carryLean);                                                        // (at a run the board is tucked to his side and rides with the stride: HumanoidBody.RunFeel)
            Vector3 middle = transform.TransformPoint(Vector3.Lerp(carryAt, guardAt, guardW) + shieldAtBias + Vector3.left * ((ShieldActingOut + shieldActBias) * shieldActW * (1f - guardW))) + ShieldPushOffset();          // (the combat extras' shield bash drives the board forward: HumanoidBody.ShieldPush)
            Quaternion pose = ShieldPose(Mathf.Lerp(carryYaw, guardYaw, guardW) + shieldYawBias, Mathf.Lerp(carryLean, guardLean, guardW));
            RoofShield(ref middle, ref pose);                                                                               // (the testudo's roof: HumanoidBody.Roof)
            // In front it leans with the body: a stroke, a stoop or a stagger bends the trunk, and a shield left upright in the air in front of it went into the chest.
            var hipsB = gHips; var neckB = gNeck;
            if (hipsB != null && neckB != null && ShieldTiltFollow > 0f)
            {
                Vector3 spine = neckB.position - hipsB.position;
                if (spine.sqrMagnitude > 1e-6f)
                {
                    var tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(transform.up, spine.normalized), ShieldTiltFollow * SideTiltKeep);          // (the side-on set's board stays nearer upright: HumanoidBody.SwordSide; 1 without it)
                    middle = hipsB.position + tilt * (middle - hipsB.position);
                    pose = tilt * pose;
                }
            }
            if (shieldBackW > 0f)
            {
                // On the back it is fixed to the chest bone (the back bends where it bends: a shield held off the line from the hips to the neck sank into the hump of a stooping back),
                // and on its way there it goes round the side: out to the left and back first, in across behind the body last (a straight line went through the chest, and so did the middle of an arc).
                if (!backCal) CalibrateBack();
                BackSlot(out Vector3 hereB, out Quaternion poseB);                      // (the slot on the back, which follows the trunk's bend only in part: HumanoidBody.Stow)
                hereB += transform.TransformVector(ShieldBackOffset());
                Vector3 f = transform.InverseTransformPoint(middle), b = transform.InverseTransformPoint(hereB);
                float bw = shieldBackW;
                float zw = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(bw / 0.5f)), xw = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((bw - 0.4f) / 0.6f));
                middle = transform.TransformPoint(new Vector3(Mathf.Lerp(f.x, b.x, xw) - ShieldBackSwing * transform.lossyScale.y * Mathf.Sin(Mathf.PI * bw), Mathf.Lerp(f.y, b.y, bw), Mathf.Lerp(f.z, b.z, zw)));
                pose = Quaternion.Slerp(pose, poseB, bw);
            }

            // The shield is held where the arm can hold it: the board's place is fixed to the body, the shoulder is not (a lunge or a lean takes it back), and a handle beyond the arm's reach
            // left the arm straight and the fist short of it, the shield floating off the hand. Beyond the reach of an elbow bent ShieldElbowMax degrees the board is drawn in toward the shoulder.
            float armHold = Mathf.Max(guardW, shieldCarryW) * (1f - shieldBackW) * (1f - bashFree);
            bool blow = Acting && stance == Stance.Sword && shieldBackW <= 0.001f && guardW <= 0.001f && BlowClipPlaying();          // (the attack phases only: the guard's steps and the carry are as they were before the sword set)
            float elbowMax = ReadyElbowMax(blow ? ShieldElbowBlow : ShieldElbowMax);
            if (armHold > 0f && elbowMax > 0f)
            {
                float la = (fore.position - upper.position).magnitude, lb = (wrist.position - fore.position).magnitude;
                float dmax = Mathf.Sqrt(Mathf.Max(0f, la * la + lb * lb - 2f * la * lb * Mathf.Cos(elbowMax * Mathf.Deg2Rad))) + 0.07f * scale;
                Vector3 toGrip = middle + pose * Vector3.right * (ShieldHandleX * scale) - upper.position;
                float dist = toGrip.magnitude;
                // (gate triage 2026-11-22: the 7 cm is the fist's way on from the wrist along the forearm, true only when the grip lies on that line: at the side, as in Relaxed, it does not, and the slack cancelled every limit over about 160 degrees, the arm hanging straight at 173. In the ready poses the reach is measured to the wrist's target and the limit is the chord alone.)
                float rk = ReadyStill * (1f - SideOnWeight) * Mathf.Max(readyAlertW, readyRelaxW);
                if (rk > 0f)
                {
                    Vector3 toAim = toGrip - (wrist.position - fore.position).normalized * (0.07f * scale);
                    float dmaxAim = Mathf.Sqrt(Mathf.Max(0f, la * la + lb * lb - 2f * la * lb * Mathf.Cos(elbowMax * Mathf.Deg2Rad)));
                    dist = Mathf.Lerp(dist, toAim.magnitude, rk); dmax = Mathf.Lerp(dmax, dmaxAim, rk);
                }
                if (dist > dmax)
                {
                    // Not drawn in to less than ShieldClearChest ahead of the base of the neck, wherever the lunge has put the chest (a Celtic founder's round board went 8 cm into it in a blow): the fist is short of the handle there instead.
                    Vector3 chest = gNeck != null ? gNeck.position : transform.position + transform.up * (1.4f * scale);
                    float zWas = Vector3.Dot(middle - chest, transform.forward) / scale;
                    middle -= toGrip / dist * ((dist - dmax) * armHold);
                    float zNow = Vector3.Dot(middle - chest, transform.forward) / scale;
                    if (zNow < ShieldClearChest && zNow < zWas) middle += transform.forward * ((Mathf.Min(ShieldClearChest, zWas) - zNow) * scale);
                }
            }

            // The arm first (the shield follows the forearm it rides on), the wrist a little short of the middle of the fist, the fist behind the board's middle.
            Vector3 grip = middle + pose * Vector3.right * (ShieldHandleX * scale);
            Vector3 aim = grip - (wrist.position - fore.position).normalized * 0.07f * scale;
            Vector3 pole = upper.position + transform.TransformDirection(Vector3.Lerp(ShieldCarryPole, GuardPole, guardW));
            float armW = Mathf.Max(guardW, shieldCarryW) * (1f - shieldBackW) * (1f - bashFree);
            SolveTwoBone(upper, fore, wrist, aim, pole, armW);       // the arm is free when the shield is on the back
            if (armW > 0.01f && ShieldAlignHand && !shieldDropped)
            {
                // The fist round the handle: the knuckles along the bar (the shield's own across axis) and the hand continuing the forearm, then the arm once more for where the turned
                // hand has put the middle of the fist (the first solve took it to be 7 cm on from the wrist along the forearm).
                float bend = ShieldBendFor(blow);          // (a blow's bend, or on a kite or an oval the wrist's reach in any state: HumanoidBody.GripKite)
                RollBoardToForearm(fore, wrist, ref pose, armW);          // (a round board turned so its bar is not along the forearm: HumanoidBody.GripFloor)
                AlignShieldHand(fore, wrist, pose, armW, bend);
                Vector3 miss = grip - FistMiddle(true), adj = Vector3.zero;
                for (int pass = 0, passes = bend > 0f ? 4 : 3; pass < passes && miss.sqrMagnitude > (pass == 0 ? 1e-5f : 4e-6f) * scale * scale; pass++)          // (a bent wrist moves the fist as it turns: the arm is brought on again until the fist is on the handle, a few millimetres, at most three times)
                {
                    adj += miss;
                    SolveTwoBone(upper, fore, wrist, aim + adj, pole, armW); AlignShieldHand(fore, wrist, pose, armW, bend);
                    miss = grip - FistMiddle(true);
                }
                // The fist still short of the handle after the passes (a take's wrist turned far from the bar, the wind-up of a pack blow: 7 to 11 cm): the board rides on the hand, not the hand left off the board.
                if (miss.sqrMagnitude > 2.25e-4f * scale * scale) middle -= Vector3.ClampMagnitude(miss, 0.15f * scale) * armW;
            }

            // Then the shield itself, blended from where the arm now carries it to where it is held.
            Vector3 target = Vector3.Lerp(guardShield.position, middle, held);
            // Coming in from where the arm rests (across the chest), it is pushed ahead of the chest at once rather than through it.
            if (held < 1f && ShieldClearZ > 0f)
            {
                float z = Vector3.Dot(target - transform.position, transform.forward) / scale, zmin = ShieldClearZ * (1f - shieldBackW);
                if (z < zmin) target += transform.forward * ((zmin - z) * scale * Mathf.Clamp01(held * 4f));
            }
            if (readyRelaxW > 0f) target += ReadyHang(scale);                    // (at ease the board hangs from the hand, its rim near the ground: HumanoidBody.Readiness)
            if (!shieldDropped) guardShield.SetPositionAndRotation(target, Quaternion.Slerp(guardShield.rotation, pose, held));
            ShieldFinalRecord();                                // (a board on the back is put on again after the work rig: HumanoidBody.ShieldWork)
            if (steady && step > 1) { shUp = upper.localRotation; shFore = fore.localRotation; guardShield.GetLocalPositionAndRotation(out shLocPos, out shLocRot); shCached = true; shCachedFrame = frame; }
        }
    }
}
