using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A load carried in the arms (job owc; docs/plans/ual2-clips-findings.md: Walk_Carry_Loop is a 0.65 m/s walk with the arms held in front, and at a walking pace its legs would play 2.3 times too fast).
    // So only its upper body is played, over the usual legs, looped for as long as ArmCarry(true) stands. Whoever shows a basket, a crate or a tray in his hands calls it (nothing in the game does yet:
    // the tavern's tray and the civic offerings are the first). Local animation only: nothing is saved or sent.
    public partial class HumanoidBody
    {
        public static bool ArmCarryOn = Switches.Raw("ANCIENT_ARM_CARRY") != "0";
        public const string ArmCarryClip = "Walk_Carry_Loop";
        bool armCarry;
        public bool ArmCarrying => armCarry;

        public void ArmCarry(bool on)
        {
            if (armCarry == on) return;
            armCarry = on;
            if (!on && upperCh != null && ActionClip(false, out _) == ArmCarryClip) upperCh.left = Mathf.Min(upperCh.left, FadeOut);          // (let it fade out)
        }

        // From Loco each frame: the loop is asked for again when its cycle is nearly done (a comparison and, once a cycle, a Play).
        void ArmCarryTick()
        {
            if (VillageCarryTick()) return;                                             // (a load in the hands with Village Life's carry takes: HumanoidBody.VillageCarry)
            if (!armCarry || !ArmCarryOn || !graph.IsValid() || upperCh == null) return;
            if (!upperCh.index.ContainsKey(ArmCarryClip)) return;
            string now = ActionClip(false, out _);
            if (now != null && now != ArmCarryClip) return;                                 // (a drink, a gesture, a stroke has the arms)
            if (now == ArmCarryClip && ActionTimeLeft(false) > 0.12f) return;
            var clip = Clip(ArmCarryClip);
            if (clip != null) Play(ArmCarryClip, clip.length, false, 0f, 1f, false, true);
        }
    }
}
