using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A fall owns the legs (Combat/FallLegsRules.cs has the why and the rule). While a clip of the whole body that is not a standing reaction plays (a knock-down, the getting up, a death, a roll), the
    // standing fix-ups let go of the legs by the clip's weight: the at-ease ankles (HumanoidBody.Loco2), the idle's weight shift (HumanoidBody.IdleLife) and the feet held by a recoil or a catch step
    // (HumanoidBody.StandReact). A standing reaction (a wound taken on the spot), a whole-body blow, an idle variant and a stroke of work are not falls: nothing changes for them. ANCIENT_FALL_LEGS=0: as before.
    public partial class HumanoidBody
    {
        public static bool FallLegsOn = Switches.Bool("ANCIENT_FALL_LEGS", true, false);
        public static long FallLegsFreed;                       // frames a standing fix-up was eased off a falling body's legs (what was done: the tests count)

        // The share of the pose a whole-body clip that is no standing reaction has now (0: none, or the switch is off).
        public float FallLegsShare => !FallLegsOn || fullCh == null || !fullCh.Active || fullCh.standReact || fullCh.keepIk || idlePlaying || InWork ? 0f : Mathf.Clamp01(fullCh.weight);

        // A standing fix-up's weight, as the fall leaves it.
        float FallLegsKeep(float w)
        {
            float share = FallLegsShare;
            if (share <= 0f || w <= 0.001f) return w;
            FallLegsFreed++;
            return w * FallLegsRules.Keep(share);
        }

        // What the ground lift's knee pole keeps of its forward reach (1: all of it; FallLegsRules.PoleKeep).
        float FallLegsPole()
        {
            float share = FallLegsShare;
            if (share <= 0f) return 1f;
            FallLegsFreed++;
            return FallLegsRules.PoleKeep(share);
        }
    }
}
