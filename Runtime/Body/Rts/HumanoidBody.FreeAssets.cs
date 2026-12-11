using UnityEngine;

namespace Ancient.Rts
{
    // The body's share of the free-assets wiring (Audio/FreeAssets.cs): the kit under its footsteps and its hoofbeat clock.
    public partial class HumanoidBody
    {
        internal float faHoofClock;
        Component faOwner;

        // "step.cloth", "step.lth" or "step.metal" by the armour of the unit this body is (the game says: Rts/OnFootHost.cs).
        internal string FaArmourSet()
        {
            if (faOwner == null) faOwner = OnFootHost.ArmourOwner(this);
            return faOwner != null ? OnFootHost.ArmourStepSet(faOwner) : null;
        }
    }
}
