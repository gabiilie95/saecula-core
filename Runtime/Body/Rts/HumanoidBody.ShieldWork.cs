using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The shield while the leader works (docs/plans/shield-handling-work-findings.md, the owner 2026-11-01: "fix shield holding and shield moving when gathering or building").
    //
    // The shield is a child of the left forearm (HumanoidDress), and ApplyGuard puts it on his back by setting its WORLD place. A tool in both hands then has the left hand moved after that: the work rig
    // (ApplyWorkRig: both fists moved to where the stroke lands, the second fist put on the shaft) turns the left arm again, and the board, hanging from that forearm, went with it: on his back it
    // jumped 3 to 15 cm a frame (the biggest 27 cm) at every stroke, a board that swung about on its own while the axe came down. So the place it was given is kept in the chest bone's frame and put
    // on again as the last thing the body does in the frame (ApplyShieldFinal, after the rigs), wherever the arm now is. Off with ANCIENT_SHIELD_WORK=0 (the 0.15.0 rule, for the lab's "before").
    public partial class HumanoidBody
    {
        public static bool ShieldWorkFix = Switches.Raw("ANCIENT_SHIELD_WORK") != "0";

        // A walk from one place of work to the next (a tree to the next tree is a second or two) keeps the board on the back: with the grace of a stroke alone (ShieldStowGrace, 0.6 s) he set out, the
        // board began its way back to the arm a moment after, and had to turn round in the middle of it as the next stroke came. Walking within this long of the last work, the board stays; stopping or
        // fighting ends it as ever.
        public static float ShieldStowWalkGrace = 2.5f, ShieldWalkSpeed = 0.8f;
        float handsLast = -99f, walkLast = -99f;               // when the hands were last busy (set in StowWanted, cleared by EndShieldStow), and when he was last walking on from work
        bool ShieldWalkHold()
        {
            if (!ShieldWorkFix || Time.time < fightUntil) return false;
            if (speedNow > ShieldWalkSpeed && Time.time - handsLast < ShieldStowWalkGrace) walkLast = Time.time;
            return Time.time - walkLast < ShieldStowGrace;           // (and the grace of a stroke after he stops: the next tree is a step and a click away)
        }

        // The left fist on the shield's handle (0 to 1, as ApplyGuard weighs its arm solve), and so not on the shaft of the tool. A blow or a wound ends the stay on the back at once, but the work's stance is held
        // for a second or two after it, and the work rig put the left fist back on the shaft after the guard had put it on the handle: the fist stood 11 cm off the handle for as long (docs/plans/leader-work-clips-findings.md).
        // The rig takes the fist to the shaft only by the share of it the shield does not have.
        // Whatever then moves the left fist after the guard has put it there (the feet's ground fix drops the hips on uneven ground, 5 cm; a blow's lunge) is carried over to the board: from the moment a fight wants the shield back on the arm the board's handle is put in the fist at the end of the frame (ApplyShieldFinal). The sweep from his back is then the hand's own: the board is in it from the first frame.
        float shieldArmW; bool shieldEverBack, shieldGlue;
        void ShieldArmNote(bool seen, bool backWanted)
        {
            shieldArmW = ShieldWorkFix && seen && guardShield != null && !shieldDropped ? Mathf.Max(guardW, shieldCarryW) * (1f - shieldBackW) : 0f;
            if (shieldBackW > 0f) shieldEverBack = true;
            shieldGlue = shieldArmW > 0.001f && shieldEverBack && !backWanted && Time.time < fightUntil + 0.5f && !EyesFistsUp;           // (only after a blow, a wound or the guard, and only a body that has slung its shield on his back, so the leader's: a soldier's is left as it was)
        }
        float ShieldFreeHand => 1f - shieldArmW;

        // The builder's hammer's shorter handle and the leader's narrower pack of logs (docs/plans/leader-work-clips-findings.md); read when a figure is made (ANCIENT_WORK_CLIPS=0: the old ones).
        public static bool WorkClipsFix = Switches.Raw("ANCIENT_WORK_CLIPS") != "0";

        bool shieldFinalOn; Vector3 shieldFinalPos; Quaternion shieldFinalRot;

        // From ApplyGuard once the shield has been placed this frame: where it is, in the chest bone's frame, if it is (partly) slung on the back.
        void ShieldFinalRecord()
        {
            shieldFinalOn = false;
            if (!ShieldWorkFix || shieldBackW <= 0.001f || shieldDropped || chestBone == null || guardShield == null) return;
            guardShield.GetPositionAndRotation(out var p, out var r);
            shieldFinalPos = chestBone.InverseTransformPoint(p); shieldFinalRot = Quaternion.Inverse(chestBone.rotation) * r;
            shieldFinalOn = true;
        }

        // For the tests: the middle of the slot on the back as the rule puts it now, in the body's frame at scale 1.
        public Vector3 DebugBackTarget()
        {
            if (chestBone == null) return Vector3.zero;
            BackSlot(out var p, out _);
            p += transform.TransformVector(ShieldBackOffset());
            return transform.InverseTransformPoint(p) / Mathf.Max(0.1f, transform.lossyScale.y);
        }

        // The last of LateUpdate: the board where the chest says it is, whatever the arm that carried it was made to do since.
        void ApplyShieldFinal()
        {
            if (shieldFinalOn)
            {
                shieldFinalOn = false;
                guardShield.SetPositionAndRotation(chestBone.TransformPoint(shieldFinalPos), chestBone.rotation * shieldFinalRot);
            }
            if (!shieldGlue || guardShield == null) return;
            shieldGlue = false;
            guardShield.GetPositionAndRotation(out var p, out var r);
            Vector3 handle = p + r * Vector3.right * (ShieldHandleX * Mathf.Max(0.1f, transform.lossyScale.y));
            guardShield.position = p + (FistMiddle(true) - handle) + (readyRelaxW > 0f ? ReadyHang(Mathf.Max(0.1f, transform.lossyScale.y)) : Vector3.zero);          // (at ease the board hangs below the hand: HumanoidBody.Readiness)
        }
    }
}
