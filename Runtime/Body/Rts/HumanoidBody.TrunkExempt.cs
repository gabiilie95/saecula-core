using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Blows the trunk limit (HumanoidBody.TrunkLimit) leaves alone (found by the release check of 0.31.0, docs/plans/anim-regress-trunk-limit.md):
    //   * the keyed axe and great-sword cuts (and the leader's own Melee_Falx* and Melee_Axe* blows): the leader's two-handed style, its grip table and the recorded tip windows (sections twohand, twohandoff) are tuned on their own lean, and the limit moved the weapon's tip 1 to 3 cm and 20 to 40 ms;
    //   * NOT a blow with the shield on the arm: tried in 49bed7930 for humanattach, it did not cure it and let standing shielded blows lean 45 to 47 degrees (playprofile_moveblows), so those stay limited.
    // The fighting jog is still limited (the upright jog was the point of the limit). Off with ANCIENT_TRUNK_LIMIT_EXEMPT=0: every blow is limited, as in 35064c5a0.
    public partial class HumanoidBody
    {
        public static bool TrunkExemptOn = Switches.Bool("ANCIENT_TRUNK_LIMIT_EXEMPT", true, true);

        bool TrunkLimitExempt()
        {
            if (!TrunkExemptOn) return false;
            if (shieldCarried && guardShield != null) return false;          // (a blow with the shield on the arm stays limited: unlimited it leans 45 to 47 degrees, section playprofile_moveblows)
            string c = ActionClip(true, out _) ?? ActionClip(false, out _);
            return c != null && (c == "Axe_Horizontal" || c == "Axe_Downward" || c == "Axe_Combo3" || c.StartsWith("GSword_Slash")
                || c.StartsWith("Melee_Falx") || c.StartsWith("Melee_Axe"));          // (the leader's own falx and axe blows with the two-handed style off: Melee_FalxCleave, _FalxBack, _FalxOverhead, _AxeDiag, _AxeSweep, _AxeOverhead; section twohandoff measures them)
        }
    }
}
