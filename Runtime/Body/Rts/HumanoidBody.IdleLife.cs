using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A living layer for people standing about (the owner, 2026-11-10: "idle pose is horrible with the straight body"; docs/plans/idle-pass-findings.md). The idle clips hold a body nearly still, trunk upright, arms
    // hanging straight and alike. After the animator, for a body that stands, is near the camera and is at the Full animation level (the pattern of RunFix: BodyVisuals.FixDistance), a slow motion is added on top:
    //   breathing    the chest rises and falls (0.9 degrees of pitch on the chest, 0.5 on the spine) and the collar bones lift with it (1.0 degree, about 0.4 cm at the shoulder), 3.8 to 5.4 s a breath;
    //   weight shift the pelvis rolls (3.0 degrees) and moves toward the loaded leg (1.5 cm) and drops 0.4 cm, the shoulders tilt the other way (1.8 degrees net), every 4 to 9 s from one leg to the other, eased over
    //                about a second; each ankle is put back where the clips and the foot solves left it (a two-bone solve, as RunFix.LevelHips does), so the unloaded knee gives and the feet do not move;
    //   head         a drift of 3.0 degrees of yaw and 1.5 of pitch over 9 to 15 s and now and then (6 to 14 s apart) a glance of up to 12 degrees, the neck taking 40% and the head 60%;
    //   arms         (unarmed, civil stance only) each elbow is brought to a bend of 16 to 24 degrees if the clip holds it straighter, the two different, and the fingers curl loosely (0.2 of a fist, 11 degrees at the knuckle).
    // Everything is a function of the body's seed (the unit's number: HumanoidBody.idleWho, set by BodyVisuals) and its own clock, no random numbers and no allocation, so two machines that share the number agree and no two
    // bodies move together. It fades in and out over half a second as the body stops and starts, never runs in the first person (the eyes sit on the head), on a rider, in work, in a guard, in an action or a death.
    // Cosmetic and local: nothing here touches the hit resolution, the wire or the saves. ANCIENT_IDLE_LIFE=0: as before.
    public partial class HumanoidBody
    {
        public static bool IdleLifeOn = Switches.Raw("ANCIENT_IDLE_LIFE") != "0";
        // The amplitudes (degrees unless said); the smoke section idlelife measures against these.
        public const float LifeBreathChest = 0.9f, LifeBreathSpine = 0.5f, LifeBreathShoulder = 1.0f;
        public const float LifeRoll = 3.0f, LifeShoulderNet = 1.8f, LifeHipShiftCm = 1.5f, LifeHipDropCm = 0.4f;
        public const float LifeHeadYaw = 3.0f, LifeHeadPitch = 1.5f, LifeGlance = 12f;
        public const float LifeElbowMin = 16f, LifeElbowMax = 24f, LifeCurl = 0.2f;

        public uint idleWho;                                    // the unit's number (BodyVisuals); 0 until it has one
        float lifeW, lifeT, lifeShift, lifeShiftV, lifeShiftGoal, lifeNextShift, lifeGlance, lifeGlanceV, lifeGlanceGoal, lifeNextGlance, lifeGlanceEnd;
        int lifeShiftIdx, lifeGlanceIdx;
        bool lifeStarted;
        float lifeLegW, lifeArmW = 1f;
        Quaternion lifeNeckWrote; bool lifeNeckHeld;
        int lifeFree;                                           // which arms were left free last frame: 1 the left, 2 the right
        public int LifeArmsFree => lifeFree;
        uint lifeSeed;
        readonly float[] lifeCurl = new float[2];
        // What was added last frame (for the tests): breath, roll, shoulder line, hips shift (cm), head yaw, head pitch, elbow left, elbow right (degrees added).
        public struct LifeNow { public float breath, roll, shoulders, shiftCm, yaw, pitch, elbowL, elbowR, ankleCm; }
        public LifeNow LifeLast;
        public float IdleLifeWeight => lifeW;
        public static int LifeBodiesDone;                       // (the census of the tests: bodies it was applied to, ever)

        // A number from 0 to 1 that is this body's own and the same on every machine (a hash of the unit's number and what it is for).
        public float LifeUnit(int salt)
        {
            uint h = (lifeSeed == 0 ? 0x9E3779B9u : lifeSeed) * 2654435761u + (uint)salt * 40503u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        bool LifeWanted()
        {
            if (!IdleLifeOn || mounted || animator == null || animBand != AnimLod.Full) return false;
            if (FixAlways) { if (animator.cullingMode != AnimatorCullingMode.AlwaysAnimate && !LodSeen) return false; }          // (the dev tools force the near rules; but an animator that is culled writes no bones, and a layer on its last pose would pile up frame on frame: equipshields' falx carrier ended up 1.5 m out)
            else if (!(fixDetail && LodSeen)) return false;
            if (Ancient.Combat.FirstPersonPose.For(this)) return false;
            if ((cadenceSpeed > 0.2f || sinceMove < 0.3f) && !(!L2Leader && cadenceSpeed <= L2LifeWalkMax)) return false;          // (locomotion pass 2: a walker breathes and looks about too; HumanoidBody.Loco2)
            if (Acting || InWork || holding || backward) return false;
            if (guardW > 0.02f || guardGoal > 0.02f || fistW > 0.01f || climbWeight > 0.01f || aimTool != null || raisedTool != null) return false;
            return true;
        }

        void ApplyIdleLife()
        {
            float dt = Time.deltaTime * LocalTime;
            bool want = LifeWanted();
            bool standingNow = want && cadenceSpeed < 0.25f && sinceMove >= 0.3f;          // (the stop-step foot hold: no leg solve or ease before it ends)
            lifeW = Mathf.MoveTowards(lifeW, want ? 1f : 0f, dt * 2f);
            if (lifeW <= 0.001f) { LifeLast = default; lifeCurl[0] = lifeCurl[1] = 0f; lifeLegW = 0f; lifeNeckHeld = false; return; }
            if (!lifeStarted)
            {
                lifeStarted = true;
                lifeSeed = idleWho != 0 ? idleWho : ownSeed != 0 ? ownSeed : (uint)name.GetHashCode();
                lifeT = LifeUnit(1) * 60f;                                           // (each body is at its own moment of its breathing)
                lifeNextShift = lifeT + 2f + LifeUnit(2) * 5f; lifeNextGlance = lifeT + 3f + LifeUnit(3) * 8f;
                lifeShiftGoal = (LifeUnit(4) < 0.5f ? -1f : 1f) * (0.5f + 0.5f * LifeUnit(5));
                lifeShift = lifeShiftGoal * 0.6f;
                LifeBodiesDone++;
            }
            lifeT += dt;
            var hips = Bone(HumanBodyBones.Hips); var neck = Bone(HumanBodyBones.Neck);
            if (hips == null) return;
            if (lifeNeckHeld && neck != null && neck.localRotation == lifeNeckWrote) return;          // (the neck is as this layer left it: the animator did not write the bones this frame, and the layer must not pile on the old pose)
            Vector3 up = transform.up, fwd = transform.forward, right = transform.right;
            bool upper = Bone(HumanBodyBones.UpperChest) != null;
            float falx = carryFalx ? Mathf.Clamp01(carryW) : 0f;                    // a falx across the shoulder rests 6 cm from the head's skin (HumanoidBody.Carry): its bearer is held to a quarter of the layer, and the head does not turn
            float w = lifeW * Mathf.Lerp(1f, 0.25f, falx);

            // ---- the schedule: the weight goes from one leg to the other, and the head glances
            if (lifeT >= lifeNextShift)
            {
                lifeShiftIdx++;
                float keep = LifeUnit(10 + lifeShiftIdx);
                lifeShiftGoal = keep < 0.2f ? lifeShiftGoal : -Mathf.Sign(lifeShiftGoal == 0f ? 1f : lifeShiftGoal) * (0.55f + 0.45f * LifeUnit(40 + lifeShiftIdx));       // (now and then he stays on the same leg)
                lifeNextShift = lifeT + 4f + 5f * LifeUnit(70 + lifeShiftIdx);
            }
            lifeShift = Mathf.SmoothDamp(lifeShift, lifeShiftGoal, ref lifeShiftV, 0.8f, 10f, dt);
            if (lifeT >= lifeNextGlance)
            {
                lifeGlanceIdx++;
                lifeGlanceGoal = (LifeUnit(100 + lifeGlanceIdx) < 0.5f ? -1f : 1f) * LifeGlance * (0.5f + 0.5f * LifeUnit(130 + lifeGlanceIdx));
                lifeGlanceEnd = lifeT + 1.0f + 1.2f * LifeUnit(160 + lifeGlanceIdx);
                lifeNextGlance = lifeT + 6f + 8f * LifeUnit(190 + lifeGlanceIdx);
            }
            if (lifeGlanceGoal != 0f && lifeT >= lifeGlanceEnd) lifeGlanceGoal = 0f;
            lifeGlance = Mathf.SmoothDamp(lifeGlance, lifeGlanceGoal, ref lifeGlanceV, 0.35f, 60f, dt);

            // ---- breathing
            float th = (lifeT / (3.8f + 1.6f * LifeUnit(6)) + LifeUnit(7)) * Mathf.PI * 2f;
            float breath = Mathf.Sin(th) + 0.25f * Mathf.Sin(2f * th + 0.6f);      // (a quicker breath in than out)
            breath *= 0.8f;                                                       // (the peak of the sum is 1.25)
            float cs = (upper ? 0.6f : 1f) * LifeBreathChest * breath * w, ss = LifeBreathSpine * breath * w, us = (upper ? 0.4f : 0f) * LifeBreathChest * breath * w;
            float sh = LifeBreathShoulder * breath * w;

            // ---- the weight shift: the hips roll and move toward the loaded leg (the ankles stay where they are), the shoulders tilt the other way
            lifeLegW = standingNow ? Mathf.MoveTowards(lifeLegW, w, dt * 2f) : 0f;                 // (the legs' part only while he stands: a solve on a stride's legs would turn the knees and feet)
            float s = lifeShift * FallLegsKeep(lifeLegW);                                       // positive: the weight on the right leg, its hip up
            float rollDeg = LifeRoll * s, shift = LifeHipShiftCm * 0.01f * s * ScaleY, drop = LifeHipDropCm * 0.01f * Mathf.Abs(s) * ScaleY;
            Transform tl = Bone(HumanBodyBones.LeftUpperLeg), kl = Bone(HumanBodyBones.LeftLowerLeg), al = Bone(HumanBodyBones.LeftFoot);
            Transform tr = Bone(HumanBodyBones.RightUpperLeg), kr = Bone(HumanBodyBones.RightLowerLeg), ar = Bone(HumanBodyBones.RightFoot);
            float ankleCm = 0f;
            if (Mathf.Abs(rollDeg) > 0.02f && tl != null && kl != null && al != null && tr != null && kr != null && ar != null)
            {
                Vector3 pl = al.position, pr = ar.position;
                Quaternion fl = al.rotation, fr = ar.rotation;
                Rotate(HumanBodyBones.Hips, fwd, rollDeg);
                hips.position += right * shift - up * drop;
                SolveTwoBone(tl, kl, al, pl, tl.position + fwd, 1f);
                SolveTwoBone(tr, kr, ar, pr, tr.position + fwd, 1f);
                al.rotation = fl; ar.rotation = fr;
                ankleCm = Mathf.Max((al.position - pl).magnitude, (ar.position - pr).magnitude) * 100f / Mathf.Max(0.1f, ScaleY);
            }
            trunkDefer = true;                                                // (the back, the shoulders and the head: one turn for each bone, before the head's own readings below: HumanoidBody.Solvers)
            // the shoulders net -LifeShoulderNet*s: the spine undoes the pelvis' roll and a little more
            float spineRoll = -(rollDeg + LifeShoulderNet * s);
            Rotate(HumanBodyBones.Spine, fwd, spineRoll * (upper ? 0.4f : 0.5f)); Rotate(HumanBodyBones.Chest, fwd, spineRoll * (upper ? 0.35f : 0.5f));
            if (upper) Rotate(HumanBodyBones.UpperChest, fwd, spineRoll * 0.25f);
            Rotate(HumanBodyBones.Spine, right, -ss); Rotate(HumanBodyBones.Chest, right, -cs);
            if (upper) Rotate(HumanBodyBones.UpperChest, right, -us);
            Rotate(HumanBodyBones.RightShoulder, fwd, sh); Rotate(HumanBodyBones.LeftShoulder, fwd, -sh);

            // ---- the head: a drift, and now and then a glance
            float drift = LifeHeadYaw * (0.7f * Mathf.Sin((lifeT / (9f + 6f * LifeUnit(8)) + LifeUnit(9)) * Mathf.PI * 2f) + 0.3f * Mathf.Sin((lifeT / (5f + 3f * LifeUnit(11)) + LifeUnit(12)) * Mathf.PI * 2f));
            float yaw = (drift + lifeGlance) * w * (1f - falx) + L2Look(standingNow, dt) * w * (1f - falx);          // (and toward the leader when he comes near: HumanoidBody.Loco2)
            float pitch = LifeHeadPitch * Mathf.Sin((lifeT / (7f + 5f * LifeUnit(13)) + LifeUnit(14)) * Mathf.PI * 2f) * w * (1f - falx);
            Rotate(HumanBodyBones.Neck, up, yaw * 0.4f); Rotate(HumanBodyBones.Head, up, yaw * 0.6f);
            TrunkEnd();
            if (neck != null) { lifeNeckWrote = neck.localRotation; lifeNeckHeld = Mathf.Abs(yaw) > 0.8f; }          // (a turn of the neck under half a degree is not told from the clip's own)
            Rotate(HumanBodyBones.Head, right, pitch);

            // ---- the arms of someone with empty hands: an elbow that is not locked, loose fingers
            float elL = 0f, elR = 0f;
            lifeArmW = Mathf.MoveTowards(lifeArmW, want && !standingNow ? 0f : 1f, dt * 3f);          // (a walker's arms are the walk's)
            bool civil = stance == Stance.Civil && stanceWeight[(int)Stance.Civil] > 0.99f && ActionWeight < 0.02f && lifeArmW > 0f;
            bool freeR = civil && gripTarget[(int)Hand.Right] < 0.05f && carryTool == null;                                                  // (a tool on the shoulder has the right arm: HumanoidBody.Carry)
            bool freeL = civil && gripTarget[(int)Hand.Left] < 0.05f && leftWorkGrip < 0.05f && (!shieldCarried || shieldBackW > 0.99f);      // (a shield on the arm has the left)
            if (freeL)
            {
                float aL = LifeElbowMin + (LifeElbowMax - LifeElbowMin) * LifeUnit(15);
                elL = Mathf.Max(0f, aL - ElbowBend(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand)) * w * lifeArmW;
                if (elL > 0.01f) Rotate(HumanBodyBones.LeftLowerArm, right, -elL);
            }
            if (freeR)
            {
                float aR = LifeElbowMin + (LifeElbowMax - LifeElbowMin) * LifeUnit(16);
                elR = Mathf.Max(0f, aR - ElbowBend(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand)) * w * lifeArmW;
                if (elR > 0.01f) Rotate(HumanBodyBones.RightLowerArm, right, -elR);
            }
            lifeCurl[(int)Hand.Left] = freeL ? LifeCurl * (0.7f + 0.6f * LifeUnit(17)) * w : Mathf.MoveTowards(lifeCurl[(int)Hand.Left], 0f, dt * 2f);
            lifeCurl[(int)Hand.Right] = freeR ? LifeCurl * (0.7f + 0.6f * LifeUnit(18)) * w : Mathf.MoveTowards(lifeCurl[(int)Hand.Right], 0f, dt * 2f);
            lifeFree = (freeL ? 1 : 0) + (freeR ? 2 : 0);
            LifeLast = new LifeNow { breath = cs, roll = rollDeg, shoulders = LifeShoulderNet * s, shiftCm = shift * 100f / Mathf.Max(0.1f, ScaleY), yaw = yaw, pitch = pitch, elbowL = elL, elbowR = elR, ankleCm = ankleCm };
        }

        // How far an elbow is bent now, in degrees (0: the arm is straight).
        float ElbowBend(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones hand)
        {
            Transform u = Bone(upper), l = Bone(lower), h = Bone(hand);
            if (u == null || l == null || h == null) return 90f;
            return Vector3.Angle(l.position - u.position, h.position - l.position);
        }
    }
}
