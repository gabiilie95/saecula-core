using UnityEngine;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // The body's part of the side-on sword-and-shield set (Rts/CombatClips.SwordSide.cs; docs/plans/sword-sideon-findings.md). While the set's loops have the legs the body stands
    // with the shield shoulder forward, and three things that were worked out in the body's own square frame are worked out in the turned body instead:
    //   the shield   its place is taken from where the left shoulder now is (ahead of it, a little toward the middle, a forearm below it: it follows the body down into the crouch block and round through
    //                the strafes), and its face from the UNIT's forward, not the body's: the body is turned against its unit by the set's one number (LocoSet.turn) and by nothing the board should follow.
    //                The arm is solved onto it as ever (HumanoidBody.Guard). The carried board (a soldier's) is un-turned the same way;
    //   the head     turned back by the set's turn, so he looks at the foe the pack's clips look at;
    //   the stance   the Roman leader's keyed side-on turn of the back (HumanoidBody.Stance) is let go: the clips stand side-on themselves.
    // Everything fades with the set's share, so with the set out (or the switch off) not one number here is read: ApplyGuard's pose is the old one bit for bit. Cost: for a body in the set, one
    // InverseTransformPoint and two small rotations a frame; no allocation.
    public partial class HumanoidBody
    {
        public static Vector3 SideGuardOff = new Vector3(0.04f, -0.23f, 0.22f);          // the middle of the board from the left shoulder, in the unit's frame (x right, y up, z ahead; metres at body scale 1)
        public static float SideGuardYaw = 4f, SideGuardLow = 0.70f;                     // the face's turn from the foe (degrees, to the right), and the lowest the board's middle is held (a scutum's rim clear of the ground in the crouch)
        public static float SideCarryYaw = 4f;
        public static float SideGuardLean = 4f, SideTilt = 0.4f;                         // the board's top back by this (degrees), and how much of the trunk's lean it still follows (the block's stance leans back from the foe: a scutum is held upright)
        float SideTiltKeep => 1f - (1f - SideTilt) * SideOnWeight * guardW;
        public static float SideHeadBack = 1f;                                           // how much of the set's turn the neck and head turn back
        public static float SideShoulderRate = 14f;                                      // per second: the shoulder's place followed (the board does not shake with every step)
        Vector3 ssShoulder; bool ssInit;

        // How far the side-on set has the body (0..1).
        public float SideOnWeight => CombatClips.IsSwordSide(cBuilt) || CombatClips.IsAxe1H(cBuilt) ? cShare : 0f;          // (and the leader's axe-and-shield set, Rts/CombatClips.Axe1H.cs: the board is placed in the turned body the same way)
        public bool GuardWanted => guardGoal > 0f;
        public float PaceNow => speedNow;
        bool SideOnWanted => CombatClips.IsSwordSide(cWant) || CombatClips.IsAxe1H(cWant);

#if UNITY_EDITOR
        // For the tests: the weights of the set's loops and of the stance's.
        public string CombatDebug()
        {
            var sb = new System.Text.StringBuilder("set");
            if (cW != null) for (int i = 0; i < cW.Length; i++) sb.Append($" {loco.GetInputWeight(cBase + i):0.00}");
            sb.Append(" | stance");
            for (int i = 0; i < loops.Length; i++) if (loco.GetInputWeight(i) > 0.001f) sb.Append($" {loops[i].name} {loco.GetInputWeight(i):0.00}");
            return sb.ToString();
        }
#endif

        // From ApplyGuard, before the board is placed: the neck and head back to the foe.
        void ApplySideOn()
        {
            float turn = CombatTurn;
            if (turn == 0f || SideHeadBack == 0f) return;
            Vector3 up = transform.up;
            Rotate(HumanBodyBones.Neck, up, -turn * SideHeadBack * 0.5f);
            Rotate(HumanBodyBones.Head, up, -turn * SideHeadBack * 0.5f);
        }

        // From ApplyGuard with the pose numbers of the carry and of the guard (the body's own frame): in the side-on set they are those of the turned body.
        void SideOnShield(ref Vector3 carryAt, ref float carryYaw, ref Vector3 guardAt, ref float guardYaw, ref float guardLean)
        {
            float w = SideOnWeight;
            if (w <= 0f || gUpper == null) { ssInit = false; return; }
            float turn = rigYaw + l2Off;                                                 // the body against its unit, as it is drawn this frame
            Quaternion toUnit = Quaternion.Euler(0f, turn, 0f), toBody = Quaternion.Euler(0f, -turn, 0f);
            Vector3 sh = toUnit * transform.InverseTransformPoint(gUpper.position);
            ssShoulder = ssInit ? Vector3.Lerp(ssShoulder, sh, 1f - Mathf.Exp(-SideShoulderRate * Time.deltaTime)) : sh;
            ssInit = true;
            Vector3 g = ssShoulder + SideGuardOff;
            g.y = Mathf.Max(g.y, SideGuardLow);
            guardAt = Vector3.Lerp(guardAt, toBody * g, w);
            guardYaw = Mathf.Lerp(guardYaw, SideGuardYaw - turn - shieldYawBias, w) - turn * (1f - w);          // (and the turn that is left in the body is taken off the rest, so the stance fading into Alert or Relaxed keeps the board square to the unit)          // (the baked scutum's own turn outward is for the square body: here the face is the foe's)
            guardLean = Mathf.Lerp(guardLean, SideGuardLean, w);
            carryAt = Vector3.Lerp(carryAt, toBody * carryAt, w);
            carryYaw = Mathf.Lerp(carryYaw, SideCarryYaw - turn - shieldYawBias, w) - turn * (1f - w);
        }
    }
}
