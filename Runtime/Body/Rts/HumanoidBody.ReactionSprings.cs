using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Reaction springs, "Euphoria-lite" (onfoot-weight stage C, leader-physics-p2; docs/plans/hit-reaction-springs.md; ANCIENT_REACTION_SPRINGS), the LEADER only. The blow-weight reaction (HumanoidBody.BlowWeight)
    // plays a fixed curve; here a landed blow gives three SPRINGS a velocity (Combat/SpringRules.cs): the trunk (spine and chest) and the head, when the leader is struck, so the upper body is shoved along the blow,
    // goes past, rebounds and settles with overshoot; and the weapon hand, when he strikes, so a heavy swing FOLLOWS THROUGH past the contact and drags back. Additive over every layer already on (the clip, the lean, the
    // flinch, the blow weight): the trunk's turn is made in the trunk pass before the 20 degree limit (HumanoidBody.TrunkLimit), which still has the last word, and is itself capped at SpringRules.TrunkMaxDeg.
    // The kick is given by BlowWeightBegin (one line there), so it carries the blow's weapon mass, strength, mail and shield share already; a blocked blow kicks the striker's hand not at all (no commit).
    // Local clock (LocalTime: still while the impact lock holds the body). Not in the leader's own eyes beyond FpReactScale. A spring that has settled sleeps: no cost, nothing allocated.
    public partial class HumanoidBody
    {
        public static bool SpringsOn = Switches.Bool("ANCIENT_REACTION_SPRINGS", true, false);
        public static float SpringScale = 1f;                    // the Dev menu's size of every kick (0: none)
        public static long SpringKicks;                          // what was done (the tests count)
        public const float SpringExpiry = 2.5f;                  // real seconds: a body whose clock does not run is not left leaning

        SpringRules.Axis spTrunkF, spTrunkR, spHeadF, spHeadR, spHandF, spHandR;
        float spKickTime = -99f;
        bool spHandStepped;

        bool SpringLeader => legsFollow || idleRole == IdleRole.Leader;
        public bool SpringsActive => Time.unscaledTime - spKickTime < SpringExpiry && !(spTrunkF.Asleep && spTrunkR.Asleep && spHeadF.Asleep && spHeadR.Asleep && spHandF.Asleep && spHandR.Asleep);
        public float SpringTrunkDeg => Mathf.Sqrt(spTrunkF.x * spTrunkF.x + spTrunkR.x * spTrunkR.x);          // (the trunk's turn now: the tests and the picture run read it)
        public float SpringHeadDeg => Mathf.Sqrt(spHeadF.x * spHeadF.x + spHeadR.x * spHeadR.x);
        public float SpringHandDeg => Mathf.Sqrt(spHandF.x * spHandF.x + spHandR.x * spHandR.x);
        public Vector2 SpringTrunkAxes => new Vector2(spTrunkF.x, spTrunkR.x);

        // The leader is struck (`commit` false: trunk and head) or strikes (`commit` true: the weapon hand's follow-through and a little of the trunk). `dir` is the way the blow travelled (from the attacker
        // toward the struck body); `peak` is the blow-weight reaction's peak, 0 to 1. False when nothing was started (switch off, not the leader, no rig, mounted).
        public bool SpringKick(Vector3 dir, float peak, bool commit)
        {
            if (!SpringsOn || SpringScale <= 0f || animator == null || mounted || animBand != AnimLod.Full || peak <= 0.01f || !(SpringLeader || springGuest || SpringSoldier(commit))) return false;          // (springGuest: a bump's one kick, HumanoidBody.BumpReact)
            bool eyes = EyesNow(out _, out _);
            if (eyes && !FpReactOn) return false;
            float k = SpringScale * (eyes ? FpReactScale : 1f) * SpringSoldierShare();          // (a struck soldier's are a little smaller: HumanoidBody.SoldierSprings)
            dir.y = 0f;
            Vector3 d = dir.sqrMagnitude > 1e-4f ? dir.normalized : BlowHeading() * (commit ? 1f : -1f);
            Vector3 f = transform.forward; f.y = 0f; f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = transform.right; r.y = 0f; r = r.sqrMagnitude > 1e-6f ? r.normalized : Vector3.right;
            float along = Vector3.Dot(d, f), across = Vector3.Dot(d, r);
            if (commit)
            {
                SpringRules.Kick(ref spHandF, ref spHandR, peak * 3f, SpringRules.HandKick, along, across, k);          // (the commit's peak is a third of the struck man's: back to the blow's own size)
                SpringRules.Kick(ref spTrunkF, ref spTrunkR, peak, SpringRules.TrunkKick * 0.5f, along, across, k);       // (the body goes after the blade)
            }
            else
            {
                SpringRules.Kick(ref spTrunkF, ref spTrunkR, peak, SpringRules.TrunkKick, along, across, k);
                SpringRules.Kick(ref spHeadF, ref spHeadR, peak, SpringRules.HeadKick, along, across, k);                  // (the head lags the chest: it has its own, quicker spring)
            }
            spKickTime = Time.unscaledTime;
            SpringKicks++;
            if (!SpringLeader && !springGuest) SoldierSpringKicks++;
            return true;
        }

        // The springs' clock and the trunk and head turn, with the other reactions of the trunk pass (before the limit and the foot IK). Along the blow: positive tilts the top of the body forward (as the flinch does).
        void ApplyReactionSprings(bool near)
        {
            spHandStepped = false;
            if (spKickTime < -50f) return;
            if (Time.unscaledTime - spKickTime >= SpringExpiry) { SpringReset(); return; }
            if (spTrunkF.Asleep && spTrunkR.Asleep && spHeadF.Asleep && spHeadR.Asleep && spHandF.Asleep && spHandR.Asleep) { SpringReset(); return; }
            float dt = Time.deltaTime * LocalTime;
            SpringRules.Step(ref spTrunkF, SpringRules.TrunkOmega, SpringRules.TrunkZeta, dt, SpringRules.TrunkMaxDeg);
            SpringRules.Step(ref spTrunkR, SpringRules.TrunkOmega, SpringRules.TrunkZeta, dt, SpringRules.TrunkMaxDeg);
            SpringRules.Step(ref spHeadF, SpringRules.HeadOmega, SpringRules.HeadZeta, dt, SpringRules.HeadMaxDeg);
            SpringRules.Step(ref spHeadR, SpringRules.HeadOmega, SpringRules.HeadZeta, dt, SpringRules.HeadMaxDeg);
            SpringRules.Step(ref spHandF, SpringRules.HandOmega, SpringRules.HandZeta, dt, SpringRules.HandMaxDeg);
            SpringRules.Step(ref spHandR, SpringRules.HandOmega, SpringRules.HandZeta, dt, SpringRules.HandMaxDeg);
            spHandStepped = true;
            if (!near || mounted || animator == null || animBand != AnimLod.Full) return;
            Vector3 f = transform.forward; f.y = 0f; f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = transform.right; r.y = 0f; r = r.sqrMagnitude > 1e-6f ? r.normalized : Vector3.right;
            Vector3 axF = Vector3.Cross(Vector3.up, f), axR = Vector3.Cross(Vector3.up, r);
            if (!(spTrunkF.Asleep && spTrunkR.Asleep))
            {
                Rotate(HumanBodyBones.Spine, axF, spTrunkF.x * 0.4f); Rotate(HumanBodyBones.Spine, axR, spTrunkR.x * 0.4f);
                Rotate(HumanBodyBones.Chest, axF, spTrunkF.x * 0.6f); Rotate(HumanBodyBones.Chest, axR, spTrunkR.x * 0.6f);
            }
            if (!(spHeadF.Asleep && spHeadR.Asleep)) { Rotate(HumanBodyBones.Head, axF, spHeadF.x); Rotate(HumanBodyBones.Head, axR, spHeadR.x); }
        }

        // The weapon hand's follow-through, after the grip has posed the arm (first line of ApplyImpactLockHand): the upper arm and the wrist turned along the swing, the blade on the hand goes with them.
        void ApplySpringHand()
        {
            if (!spHandStepped || mounted || animator == null || animBand != AnimLod.Full) return;
            if (spHandF.Asleep && spHandR.Asleep) return;
            Vector3 f = transform.forward; f.y = 0f; f = f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            Vector3 r = transform.right; r.y = 0f; r = r.sqrMagnitude > 1e-6f ? r.normalized : Vector3.right;
            Vector3 axF = Vector3.Cross(Vector3.up, f), axR = Vector3.Cross(Vector3.up, r);
            Rotate(HumanBodyBones.RightUpperArm, axF, spHandF.x * 0.6f); Rotate(HumanBodyBones.RightUpperArm, axR, spHandR.x * 0.6f);
            Rotate(HumanBodyBones.RightHand, axF, spHandF.x * 0.4f); Rotate(HumanBodyBones.RightHand, axR, spHandR.x * 0.4f);
        }

        public void SpringReset() { spTrunkF = spTrunkR = spHeadF = spHeadR = spHandF = spHandR = default; spKickTime = -99f; spHandStepped = false; }
    }
}
