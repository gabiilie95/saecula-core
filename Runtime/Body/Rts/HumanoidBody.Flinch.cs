using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A man hit in the middle of a blow still flinches (ANCIENT_FLINCH; item 5 of docs/plans/combat-anim-audit-findings.md). BodyVisuals' wound returns while the body is acting (a blow in hand, a recovery), so a man struck
    // while he swung showed nothing at all. Here an ADDITIVE flinch is put over whatever plays, after the animator: the pelvis kicked down and along the blow a few centimetres and the spine and chest bent back along it
    // some degrees, quick in and out in a third of a second. The arm's blow, the clip and the step into the blow go on under it. Not for the leader's own eyes (the view has its own kick, FirstPersonHead.Hit).
    // Cost: three bone writes a frame for the third of a second; nothing allocated.
    public partial class HumanoidBody
    {
        public static bool FlinchOn = Switches.Bool("ANCIENT_FLINCH", true, false);
        public static float FlinchDown = 0.035f, FlinchBack = 0.03f, FlinchBend = 11f, FlinchTime = Ancient.Combat.ResponseTable.Flinch;          // metres and degrees at full strength; seconds

        float fcT = -1f, fcS;
        Vector3 fcDir;
        public static long FlinchesBegun;                    // what was done (the tests count)
        public bool FlinchActive => fcT >= 0f;
        public float FlinchShare => fcT < 0f ? 0f : FlinchCurve(fcT / FlinchTime);

        static float FlinchCurve(float u) { u = Mathf.Clamp01(u); return u < 0.25f ? Mathf.SmoothStep(0f, 1f, u / 0.25f) : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.25f) / 0.75f); }

        public void FlinchBegin(float strength, Vector3 direction)
        {
            if (!FlinchOn || animator == null || mounted) return;
            bool eyes = EyesNow(out _, out _);
            if (eyes && !FpReactOn) return;
            if (eyes) strength *= FpReactScale;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) direction = -BlowHeading();
            fcDir = direction.normalized; fcS = Mathf.Clamp01(strength); fcT = 0f;
            FlinchesBegun++;
        }

        void FlinchTick(float dt) { if (fcT < 0f) return; fcT += dt; if (fcT >= FlinchTime) fcT = -1f; }

        // After the animator and the blow step's pelvis, before the foot IK (so the feet are worked on the body where it now is).
        void ApplyFlinch(bool near)
        {
            if (fcT < 0f || !near || mounted || animator == null || animBand != AnimLod.Full) return;
            if (hipsT == null) hipsT = Bone(HumanBodyBones.Hips);
            if (hipsT == null) return;
            float k = FlinchShare * fcS, s = ScaleY;
            hipsT.position += fcDir * (FlinchBack * k * s) + Vector3.down * (FlinchDown * k * s);
            Vector3 axis = Vector3.Cross(Vector3.up, fcDir);
            Rotate(HumanBodyBones.Spine, axis, FlinchBend * k * 0.5f);          // (to the trunk solver's ledger while it gathers: HumanoidBody.Solvers)
            Rotate(HumanBodyBones.Chest, axis, FlinchBend * k * 0.5f);
        }
    }
}
