using Ancient.Combat;
using UnityEngine;

namespace Ancient.Rts
{
    // The body's half of the impact lock (Combat/ImpactLock.cs; ANCIENT_IMPACT_LOCK, ANCIENT_CONTACT_REACT).
    //  * The ATTACKER's weapon hand: pinned at the wrist's place on the frame of the contact while the body's clock is held (the animation is held too, so the arm is where the blade met the body or the board), then,
    //    over a fifth of a second of the body's own time, it DRAGS on along the blow (flesh, cloth) or REBOUNDS back and a little up (shield, mail, bronze, a parry) while the pin lets the arm go back to the clip.
    //    A two-bone solve on the right arm after the clip and the grip, so the weapon on the hand goes with it. Not in the leader's own eyes (the view does not freeze; the camera's kick is the feel there).
    //  * The STRUCK body: shoved along the blade's path by the weapon's weight (hips, centimetres, the bones only: the position the simulation sees does not change) and the chest turned a few degrees toward the side
    //    the blow came from, in and out over a quarter of a second, starting when the held clock runs again. The wound clip (front, side or back, DuelRules) is started by BodyVisuals at the contact as before.
    // Cost: while it lasts (a fraction of a second near the camera) one two-bone solve on the attacker, three bone writes on the struck body; nothing allocated.
    public partial class HumanoidBody
    {
        public static float ImpactSpan = 0.20f, ContactReactTime = 0.26f;      // seconds of the body's own time: the hand's drag or rebound; the struck body's shove and twist

        float ilT = -1f, ilStrength;
        bool ilCaptured, ilRebound;
        Vector3 ilPin, ilDir;
        float crT = -1f, crShove, crTwist, crStrength;
        Vector3 crDir;
        public static long ImpactPinsDone;                    // what was done (the tests count)
        float ilStart = -9f, crStart = -9f;
        public const float LockExpiry = 0.4f;                 // real seconds: whatever the body's clock or level of detail, a pin or a shove is over by then (a body whose LateUpdate does not run never captures or ticks)
        public bool ImpactLockActive => ilT >= 0f && Time.unscaledTime - ilStart < LockExpiry;
        public bool ContactReactActive => crT >= 0f && Time.unscaledTime - crStart < LockExpiry;
        public Vector3 ImpactPinPoint => ilPin;
        public float ContactShoveNow => crT < 0f ? 0f : crShove * ShoveCurve(crT / ContactReactTime);          // (metres the hips are asked to go now; the picture run prints it)
        public string ContactReactDebug => $"crT {crT:0.000} shove {crShove * 100f:0.0} twist {crTwist:0.0} dir {crDir} strength {crStrength:0.00}";
        public string ImpactLockDebug => $"{ilT:0.000}/{ilCaptured}";

        // The weapon hand is to be pinned at the blow's contact and then follow the blow (`dir`, the way it travelled). False for a body that does not show an arm (mounted, the leader's own eyes, no rig).
        public bool ImpactLockBegin(Vector3 dir, bool rebound, float strength)
        {
            if (animator == null || mounted || EyesNow(out _, out _) || animBand != AnimLod.Full) return false;          // (a body in the animation level-of-detail slice captures on its next worked-out pose; the expiry clears it if none comes)
            dir.y = 0f;
            ilDir = dir.sqrMagnitude > 1e-4f ? dir.normalized : BlowHeading();
            ilRebound = rebound; ilStrength = Mathf.Clamp01(strength);
            ilCaptured = false; ilT = 0f; ilStart = Time.unscaledTime;
            return true;
        }

        // The struck body's shove (metres, along `dir`) and chest twist by the blow's strength.
        public void ContactReactBegin(Vector3 dir, float shove, float strength)
        {
            if (animator == null || mounted || animBand != AnimLod.Full) return;
            bool eyes = EyesNow(out _, out _);
            if (eyes && !FpReactOn) return;
            dir.y = 0f;
            crDir = dir.sqrMagnitude > 1e-4f ? dir.normalized : -BlowHeading();
            crStrength = Mathf.Clamp01(strength);
            float k = eyes ? FpReactScale : 1f;
            crShove = shove * k;
            Vector3 right = Vector3.Cross(Vector3.up, BlowHeading());
            crTwist = ImpactLockRules.Twist(Vector3.Dot(crDir, right), crStrength) * k;
            crT = 0f; crStart = Time.unscaledTime;
        }

        // The clocks, in the body's own time (TickActions): they stand still while the body is held, so the hand's move and the shove begin when the hold ends.
        void ImpactLockTick(float dt)
        {
            if (ilT >= 0f && Time.unscaledTime - ilStart >= LockExpiry) ilT = -1f;
            if (crT >= 0f && Time.unscaledTime - crStart >= LockExpiry) crT = -1f;
        }

        static float ShoveCurve(float u) { u = Mathf.Clamp01(u); return u < 0.3f ? Mathf.SmoothStep(0f, 1f, u / 0.3f) : 1f - Mathf.SmoothStep(0f, 1f, (u - 0.3f) / 0.7f); }

        // The struck body's hips and chest, with the flinch (before the foot IK, so the feet are worked on the body where it now is).
        void ApplyContactReact(bool near)
        {
            if (crT >= 0f)
            {
                crT += Time.deltaTime * LocalTime;          // (the body's own clock, here: a body that nobody moves this frame is not ticked by TickActions)
                if (crT >= ContactReactTime) { crT = -1f; return; }
            }
            if (crT < 0f || !near || mounted || animator == null || animBand != AnimLod.Full) return;
            if (hipsT == null) hipsT = Bone(HumanBodyBones.Hips);
            if (hipsT == null) return;
            float c = ShoveCurve(crT / ContactReactTime);
            hipsT.position += crDir * (crShove * c * ScaleY);
            if (Mathf.Abs(crTwist) < 0.01f) return;
            Rotate(HumanBodyBones.Chest, Vector3.up, crTwist * c);          // (to the trunk solver's ledger while it gathers: HumanoidBody.Solvers)
        }

        // The weapon hand, after the clip and the grip have posed the arm.
        void ApplyImpactLockHand()
        {
            ApplySpringHand();                                  // the weapon hand's follow-through spring: see HumanoidBody.ReactionSprings
            if (ilT < 0f) return;
            if (Time.unscaledTime - ilStart >= LockExpiry) { ilT = -1f; return; }
            if (mounted || animator == null || animBand != AnimLod.Full || EyesNow(out _, out _)) { ilT = -1f; return; }
            Transform upper = Bone(HumanBodyBones.RightUpperArm), fore = Bone(HumanBodyBones.RightLowerArm), wrist = Bone(HumanBodyBones.RightHand);
            if (upper == null || fore == null || wrist == null) { ilT = -1f; return; }
            if (!ilCaptured) { ilPin = wrist.position; ilCaptured = true; ImpactPinsDone++; }          // (the frame of the contact, as the clip shows it)
            if (ilCaptured) { ilT += Time.deltaTime * LocalTime; if (ilT >= ImpactSpan) { ilT = -1f; return; } }
            float u = ilT / ImpactSpan, s = ScaleY;
            Vector3 target = ilPin + ilDir * (ImpactLockRules.HandOffset(u, ilRebound, (ilRebound ? ImpactLockRules.ReboundMetres : ImpactLockRules.DragMetres) * ilStrength * s));
            if (ilRebound) target += Vector3.up * (0.04f * s * ilStrength * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI));
            SolveTwoBone(upper, fore, wrist, target, fore.position + transform.right * 0.1f - transform.up * 0.05f, ImpactLockRules.PinWeight(u));
        }
    }
}
