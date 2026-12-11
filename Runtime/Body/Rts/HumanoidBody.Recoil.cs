using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A blow turned on a shield or a parry is taken in the legs (ANCIENT_RECOIL; item 7 of docs/plans/combat-anim-audit-findings.md; Combat/Combatant.Recoil.cs says when). Nothing below the arm moved before. For a body that stands
    // (it keeps the legs of the gait when it moves) and is near the camera at the Full level, for a third of a second to half:
    //   * the pelvis goes down (the knees give) and back along the way the blow travelled, quick in and slow out, by how hard it hit (`strength`, from the poise it cost);
    //   * the feet are pinned where they stood (HumanoidBody.StandReact's pin), and the foot the blow is driving back shuffles along it a hand's breadth, lifted a little, and returns: a half step, not a walk.
    // Cosmetic and local. Cost: two pelvis reads and, with the pin, two two-bone solves for a body in a recoil; nothing allocated.
    public partial class HumanoidBody
    {
        public static bool RecoilOn = Switches.Bool("ANCIENT_RECOIL", true, false);
        public static float RecoilBack = 0.04f, RecoilDown = 0.07f, RecoilStep = 0.10f, RecoilLift = 0.03f, RecoilTime = 0.42f;       // metres at full strength; seconds

        float rcT = -1f, rcDur, rcS;
        Vector3 rcDir;
        bool rcStepLeft;
        public static long RecoilsBegun;                      // what was done (the tests count)

        public bool RecoilActive => rcT >= 0f;
        public float RecoilStrength => rcT >= 0f ? rcS : 0f;
        public float RecoilShare => rcT < 0f ? 0f : RecoilCurve(rcT / rcDur);
        // How much of the legs the recoil holds: whole until the last tenth of a second.
        float RecoilFeetWeight => rcT < 0f ? 0f : 1f - Mathf.SmoothStep(0f, 1f, (rcT - (rcDur - 0.12f)) / 0.12f);

        // In over the first fifth, out over the rest.
        static float RecoilCurve(float u)
        {
            u = Mathf.Clamp01(u);
            return u < 0.2f ? Mathf.SmoothStep(0f, 1f, u / 0.2f) : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.2f) / 0.8f);
        }

        // A blow was turned (or, `wound`, taken: a wound's weight is put in the legs by the same drive, the whole-body clip alone moves them little): `strength` 0 to 1, `direction` the way the blow travelled (from the attacker toward this body).
        public void RecoilBegin(float strength, Vector3 direction, bool wound = false)
        {
            if (!(wound ? StandReactOn : RecoilOn) || animator == null || mounted || InWork || OnLadder || speedNow > StandReactMaxSpeed || bsActive) return;
            bool eyes = EyesNow(out _, out _);
            if (eyes && !FpReactOn) return;                                    // (the leader's own eyes: the view is kicked by FirstPersonHead.Hit; ANCIENT_FP_REACT puts the drive in at 40%)
            if (eyes) strength *= FpReactScale;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) direction = -BlowHeading();
            rcDir = direction.normalized;
            rcS = Mathf.Clamp01(strength);
            rcDur = RecoilTime * (0.7f + 0.5f * rcS);
            rcT = 0f;
            RecoilsBegun++;
            if (!(srPinned && StandReactActive)) PinFeet();
            // the foot more in the way of the blow's travel (further down it) is the one driven back
            if (srPinned) rcStepLeft = Vector3.Dot(srBallL - srBallR, rcDir) > 0f;
        }

        // The recoil's clock (the body's own, TickActions).
        void RecoilTick(float dt)
        {
            FlinchTick(dt);
            if (rcT < 0f) return;
            rcT += dt;
            if (rcT >= rcDur) rcT = -1f;
        }

        // Before the foot IK, after the blow step's pelvis: down and back.
        void ApplyRecoilPelvis(bool near)
        {
            ApplyStandReactHips(near);
            ApplyFlinch(near);                                      // (a man hit in a blow: HumanoidBody.Flinch)
            ApplyContactReact(near);                                // (the struck body's shove and chest turn: HumanoidBody.ImpactLock)
            ApplyBlowWeight(near);                                  // (the trunk and head swing by the blow's mass, and the attacker's lean: HumanoidBody.BlowWeight)
            ApplyReactionSprings(near);                             // (the leader's spring-damper trunk and head, hand: HumanoidBody.ReactionSprings)
            if (rcT < 0f) return;
            if (!near || mounted || animator == null || animBand != AnimLod.Full || InWork || OnLadder || bsActive || !FindLegs()) return;
            if (hipsT == null) hipsT = Bone(HumanBodyBones.Hips);
            if (hipsT == null) return;
            float k = RecoilShare * rcS * ScaleY;
            hipsT.position += rcDir * (RecoilBack * k) + Vector3.down * (RecoilDown * k);
        }

        // The pinned feet's targets for the recoil: the driven foot slid along the blow's way and back, lifted in the middle.
        void RecoilFootOffsets(ref Vector3 l, ref Vector3 r, out float liftL, out float liftR)
        {
            liftL = liftR = 0f;
            float u = Mathf.Clamp01(rcT / rcDur), s = rcS * ScaleY;
            float arc = Mathf.Sin(Mathf.Clamp01((u - 0.1f) / 0.8f) * Mathf.PI);          // a foot goes and comes back between a tenth and nine tenths of it
            Vector3 off = rcDir * (RecoilStep * s * arc);
            float lift = RecoilLift * s * arc;
            if (rcStepLeft) { l += off; liftL = lift; } else { r += off; liftR = lift; }
        }
    }
}
