using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // One limit on how far the trunk may lean, for every blow and for the fighting jog (owner 2026-11-23; docs/plans/anim-diagnosis-2026-11-23.md, cause B and the board, D). It replaces HumanoidBody.AttackPose's
    // limit, which held only the pitch along the root's forward and only while one of the pack's takes played: Rome's own `Melee_Stab`, `Shield_OneShot` and `Melee_RomeFinisher` reached 35 to 45 degrees while jogging, and the
    // pack's takes turn the hips 50 to 100 degrees, so their forward fold became a SIDEWAYS lean that the pitch limit did not see (33 to 35 degrees of tilt at "pitch 18").
    // Here the tilt is the angle of the hips-to-neck line from the body's up, whichever way it leans (forward, back, left, right, the hips' turn included); what is over TrunkLimitDeg is taken out of the spine bone, about
    // the axis that stands the line up, so the legs and the hips are the take's and only the lean is limited. The board (HumanoidBody.Guard, ShieldTiltFollow) is placed after this on the limited trunk.
    // It is on while a blow plays (any clip played in phases, the pack's takes included) and while a man is in Combat readiness on the move at a jog or below (not a sprint, not a reaction on the whole body, a roll, a climb,
    // work, a ladder, a mount). It fades in and out (TrunkLimitRate) so no frame pops. Off with ANCIENT_TRUNK_LIMIT=0 (the old pack-take pitch limit, ANCIENT_COMBAT_ATTACK_POSE, is back).
    // Cost: while it is on and near the camera, three bone reads and up to three rotations a frame; nothing otherwise.
    public partial class HumanoidBody
    {
        public static bool TrunkLimitOn = Switches.Bool("ANCIENT_TRUNK_LIMIT", true, true);
        public static float TrunkLimitDeg = 20f, TrunkLimitRate = 8f, TrunkLimitMaxSpeed = 4.0f;
        float trunkLimitW;
        public float TrunkLimitShare => trunkLimitW;

        // The trunk's tilt from the body's up now, degrees, in any direction.
        public float TrunkTilt()
        {
            if (animator == null) return 0f;
            if (apHips == null) { apHips = Bone(HumanBodyBones.Hips); apNeck = Bone(HumanBodyBones.Neck) ?? Bone(HumanBodyBones.UpperChest); apSpine = Bone(HumanBodyBones.Spine); }
            if (apHips == null || apNeck == null) return 0f;
            return Vector3.Angle(apNeck.position - apHips.position, transform.up);
        }

        bool TrunkLimitWanted()
        {
            if (mounted || InWork || OnLadder) return false;
            bool blow = (fullCh != null && fullCh.Active && fullCh.phased) || (upperCh != null && upperCh.Active && upperCh.phased)          // (a blow, whatever the clip)
                     || PackAttackPlaying(out _)
                     || BlowClipPlaying();          // (the men's own swings: Play, not PlayPhased, so the check above does not see them; an5)
            if (blow) return !TrunkLimitExempt();          // (not the keyed axe and great-sword cuts, nor a blow with the shield on the arm: HumanoidBody.TrunkExempt)
            if (ready != Readiness.Combat || speedNow > TrunkLimitMaxSpeed) return false;
            return fullCh == null || !fullCh.Active;                                                                                          // (a reaction, a roll, a death on the whole body keeps its own pose)
        }

        // After the foot IK's ground work and before the guard places the board on the trunk (where ApplyAttackPose stood).
        void ApplyTrunkLimit(bool near)
        {
            if (!near || animator == null) { trunkLimitW = 0f; return; }
            trunkLimitW = Mathf.MoveTowards(trunkLimitW, TrunkLimitWanted() ? 1f : 0f, TrunkLimitRate * Time.deltaTime);
            if (trunkLimitW <= 0.001f) return;
            if (apSpine == null) { TrunkTilt(); if (apSpine == null) return; }
            int neckSlot = apNeck == Bone(HumanBodyBones.Neck) ? 3 : 2;          // (the ledger's result is what it measures: the turns below go to the ledger too, HumanoidBody.Solvers)
            for (int pass = 0; pass < 3; pass++)
            {
                Vector3 v = TrunkPoint(apNeck.position, neckSlot) - apHips.position;
                float excess = Vector3.Angle(v, transform.up) - TrunkLimitDeg;
                if (excess <= 0.5f) return;
                Vector3 axis = Vector3.Cross(v, transform.up);
                if (axis.sqrMagnitude < 1e-8f) return;
                Rotate(HumanBodyBones.Spine, axis.normalized, excess * trunkLimitW);
            }
        }
    }
}
