using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // WHEN the shield is slung on the back (the owner, 2026-10-29: "when leader works shield does not get stored on back and it behaves weird"; docs/plans/leader-sheathe-findings.md). HumanoidBody.Guard has the
    // sling itself (the shield goes round the left side to the back, fixed to the chest bone, and the left arm is let go of); this is the rule for it. The shield is on the back while the hands are busy: a tool
    // in both hands or a stroke by hand (the pose of the work, the held wind-up of the hand-work rhythm), a ladder, and the sheathed pose of the leader (BodyVisuals.Sheathe). It goes there and comes back in
    // ShieldStowSeconds, as a villager's tool is put away (BodyVisuals.StowSeconds), and it stays on the back a moment after the last stroke so that the pause between two blows, or the step to the next tree,
    // is not the end of the work. A fight ends it at once (EndShieldStow: a blow, a wound, the guard raised). The load on the back (LoadRig) pushes it out behind the load.
    public partial class HumanoidBody
    {
        public static float ShieldStowSeconds = 0.25f;          // the put-away and the return (it was 0.31 s and began only with the stroke)
        public static float ShieldStowGrace = 0.6f;             // seconds on the back after the hands were last busy
        public static bool ShieldStowLadder = false;            // a ladder takes both hands too, but with the board on his back the climbing pose puts it 11 to 13 cm through the hips (the human art pass's checker, `equippeoples`, 13 high rows): off, the shield stays on the arm there as it did
        public bool shieldPropHand;                              // BodyVisuals.SetWeapon: what is in the hand is a prop or a tool (a jug, a pail, a basket, a sickle), not a weapon
        public bool shieldStowForced;                            // BodyVisuals.Sheathe: the weapon is put away, the shield rides on the back beside it
        public float shieldPackDepth;                            // how far the load on the back (LoadRig) pushes the slung shield out behind it (metres at full size; RtsUnit.ShowLoad sets it)
        public static float ShieldFightSeconds = 1.5f;          // after a blow, a wound or the guard the work in hand does not take the shield to the back for this long unless a new stroke is struck
        // The load on his back slings the shield only while he is at ease (Readiness.Relaxed). The owner's rc9 video (2026-11-24, "for spear, when I attack it sheathes the shield"): with 25 in his backpack,
        // which the leader nearly always has, the load rule put the board on his back 1.5 s after any guard or wound and kept it there through his own blows (they never ended the stay: only the guard,
        // a wound or a soldier's swing did, BodyVisuals.ShieldStow), so he fought with the shield slung. In Alert or Combat (a foe near, the weapon just drawn, a blow given or taken in the last 4 s) the
        // board is on the arm whatever he carries; a jug, a pail or a tool in the hand still slings it. ANCIENT_SHIELD_FIGHT_KEEP=0: the rule of 0.30.1 (any load, any readiness).
        public static bool ShieldFightKeep = Switches.Raw("ANCIENT_SHIELD_FIGHT_KEEP") != "0";
        // The owner's answer (2026-11-24, after sh1): "the shield stays on the arm whenever the weapon is drawn, and is slung on the back only when the weapon is sheathed". So the load no longer slings it
        // at all while the weapon is out, at ease or not: the sheathed pose slings it (shieldStowForced), and a jug, a pail or a tool in the hand still does. ANCIENT_SHIELD_DRAWN_KEEP=0: sh1's rule (the load
        // slings it at ease); ANCIENT_SHIELD_FIGHT_KEEP=0 as well: the rule of 0.30.1.
        public static bool ShieldDrawnKeep = Switches.Raw("ANCIENT_SHIELD_DRAWN_KEEP") != "0";
        bool LoadSlingsShield => !ShieldFightKeep || (!ShieldDrawnKeep && ready == Readiness.Relaxed);
        float stowUntil = -1f, fightUntil = -1f;

        // Where the shield rides on the back: in the chest bone's frame and in the hips', blended, so that the board follows the bend of the trunk only in part. Fixed to the chest alone (as it was) a man stooping at
        // his work, the trunk 25 to 30 degrees over, had the board standing out behind him like a plank, its foot a quarter of a metre off his legs.
        public static float ShieldBackBendShare = 0.6f;          // 1: all the chest's turn (the old slot), 0: the hips' alone
        Transform backHips; Vector3 backHipsPos; Quaternion backHipsRot;

        void CalibrateBackHips()
        {
            backHips = Bone(HumanBodyBones.Hips);
            if (backHips == null) return;
            backHipsPos = backHips.InverseTransformPoint(transform.TransformPoint(ShieldBackAt));
            backHipsRot = Quaternion.Inverse(backHips.rotation) * ShieldPose(ShieldBackYaw, ShieldBackLean);
        }

        void BackSlot(out Vector3 pos, out Quaternion rot)
        {
            if (chestBone == null) { pos = transform.TransformPoint(ShieldBackAt); rot = ShieldPose(ShieldBackYaw, ShieldBackLean); return; }
            pos = chestBone.TransformPoint(backLocalPos); rot = chestBone.rotation * backLocalRot;
            if (backHips == null || ShieldBackBendShare >= 1f) return;
            pos = Vector3.Lerp(backHips.TransformPoint(backHipsPos), pos, ShieldBackBendShare);
            rot = Quaternion.Slerp(backHips.rotation * backHipsRot, rot, ShieldBackBendShare);
        }

        // For the tests: where the slot is now in the body's own frame (metres), from the chest alone, from the hips alone, and as blended.
        public void DebugBackSlots(out Vector3 chest, out Vector3 hips, out Vector3 blended)
        {
            chest = hips = blended = Vector3.zero;
            if (chestBone == null) return;
            chest = transform.InverseTransformPoint(chestBone.TransformPoint(backLocalPos));
            if (backHips != null) hips = transform.InverseTransformPoint(backHips.TransformPoint(backHipsPos));
            BackSlot(out var p, out _); blended = transform.InverseTransformPoint(p);
        }

        // Is the shield to be on the back this frame? (Every frame from ApplyGuard: a few comparisons.)
        bool StowWanted()
        {
            bool hands = (InWork || workLen > 0f || holding || raisingKeyed) && Time.time >= fightUntil;          // (a fight is not the work, though the work's stance is still held for a second or two: TickWork)
            if (!hands && ((burden > 0.01f && LoadSlingsShield) || shieldPropHand) && Time.time >= fightUntil) hands = true;          // (a load on the back or a jug, pail or tool in the hand: the shield is slung, it is never left floating, even where the load clips it; the load only at ease: ShieldFightKeep)
            bool climbing = climbFrame >= Time.frameCount - 1;
            if (ShieldStowLadder && climbing) hands = true;
            if (hands) { stowUntil = Time.time + ShieldStowGrace; handsLast = Time.time; }
            if (climbing && !ShieldStowLadder) return false;                                // (on a ladder the shield is on the arm, as it was, sheathed or not: see ShieldStowLadder)
            return hands || shieldStowForced || Time.time < stowUntil || ShieldWalkHold();
        }

        // Work that has no stroke of its own (picking, the pail, the rod) or a stroke that has begun: the hands are busy for this long from now, and whatever fight came before is over.
        public void ShieldHandsBusy(float seconds) { fightUntil = -1f; stowUntil = Mathf.Max(stowUntil, Time.time + seconds); handsLast = Mathf.Max(handsLast, Time.time + seconds); }

        // A fight, a wound or the guard: the shield is wanted on the arm now, not after the grace, and the work's stance that is still held does not count for the next ShieldFightSeconds (a new stroke ends that).
        public void EndShieldStow() { stowUntil = -1f; handsLast = walkLast = -99f; fightUntil = Time.time + ShieldFightSeconds; }

        public bool ShieldStowed => shieldBackW > 0.95f;
    }
}
