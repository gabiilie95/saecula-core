using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Layer 2 of the animation pipeline, the ACTION layer's mask chosen by state (docs/plans/anim-diagnosis-2026-11-23.md, 4.2; ANCIENT_ANIM_LAYERS, step 3 part 2):
    //   * a blow struck STANDING plays on the whole body, the pack's takes (Combat/PackAttacks.cs) and now every other take too (Rome's thrust, stab and finisher, the Mixamo sword blows; not the keyed axe and great-sword cuts):
    //     the hips, the trunk and the legs are the blow's, the feet planted by the foot IK, as the pack's are;
    //   * a blow struck on the MOVE, or any upper-layer action while he moves, is the arms and the head only: the trunk comes from the gait (HumanoidBody.MovingBlow was the first step of this);
    //   * so the `Body` part is gone from the upper layer's mask for them. It stays only for an action that is not a blow and is asked for while he stands (the bow's draw, a throw, a drink, a bandage: nothing carries
    //     their trunk but their own clip) and for a rider, as before.
    // With ANCIENT_ANIM_LAYERS=0 the old path (the take in the upper mask with the trunk in it, the moving mask of ANCIENT_MOVING_BLOW_MASK). Cost: nothing a frame; one string test when a clip is asked for (cached).
    public partial class HumanoidBody
    {
        static readonly System.Collections.Generic.Dictionary<string, bool> blowTakeNames = new System.Collections.Generic.Dictionary<string, bool>();

        // A blow's take that is NOT one of the pack's (those are PackAttacks.IsAttack): the clips that play a standing blow in the upper layer today.
        public static bool IsBlowTake(string clip)
        {
            if (clip == null) return false;
            if (blowTakeNames.TryGetValue(clip, out bool v)) return v;
            v = clip.StartsWith("Melee_") || MeshyAttackVariety.IsBlow(clip) || clip.StartsWith("Sword_Attack") || clip.StartsWith("Sword_Slash")
             || ((clip.StartsWith("Sword_Light") || clip.StartsWith("Sword_Regular") || clip.StartsWith("Sword_Heavy")) && !clip.EndsWith("_Rec"));          // (the keyed axe and great-sword cuts are NOT here: the leader's two-handed style, its grip table and the recorded tip windows (twohand, twohandoff) are tuned on them in the arms' layer, with the trunk of the take; they keep that)
            blowTakeNames[clip] = v;
            return v;
        }

        // Plays on the whole body when he stands: the pack's attacks always did, the other takes with the new pipeline.
        bool WholeBlowClip(string clip) => PackAttacks.IsAttack(clip) || (AnimLayersOn && IsBlowTake(clip) && !ShieldBlowUpper);

        // A man with a shield on the arm keeps the take's chest out of his blows (they play in the arms' layer, the trunk the stance's): the whole-body take turned the chest round and the board, placed on the moved trunk,
        // went through the shoulder (sections equipfounding and humanattach; found by the release check of 0.31.0). The pack's own takes are unchanged. Off with ANCIENT_SHIELD_BLOW_UPPER=0.
        public static bool ShieldBlowUpperOn = Switches.Bool("ANCIENT_SHIELD_BLOW_UPPER", true, true);
        bool ShieldBlowUpper => ShieldBlowUpperOn && !mounted && shieldCarried && guardShield != null;

        // The upper layer's mask for an action asked for now: no trunk for a blow (any, the shield's bash too), for the arms' carry (L1: the stance arms never take the Body) and for anything while he moves; a rider keeps the old one.
        bool UpperNoBodyNow(string clip) => AnimLayersOn && !mounted && ((IsBlowTake(clip) && !ShieldBlowUpper) || PackAttacks.IsAttack(clip) || clip.StartsWith("Shield_") || clip == ArmCarryClip || speedNow > StandReactMaxSpeed);
    }
}
