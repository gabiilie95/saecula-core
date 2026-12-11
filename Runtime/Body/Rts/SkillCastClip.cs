using System.Collections.Generic;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The shield-wall skill gets a clip (owned-animations survey 2026-11-29): the Mixamo `Sword_Cast` (a raised hand over the sword stance), named by no code until now, plays in the upper body when the
    // Defender calls the wall (HeroAbilities.Class "shieldwall"; the Rally has Sword_PowerUp). Listed in the action layers without loading, as the other packs are. Cosmetic and local.
    // ANCIENT_SKILL_CAST_ANIM=0: the wall is called with no clip. (Bow_Overdraw has no skill to hang on: no archer skill exists yet.)
    public static class SkillCastClip
    {
        public static bool On = Switches.Bool("ANCIENT_SKILL_CAST_ANIM", true, true);
        public const string Clip = "Sword_Cast";
        public static void AddActions(List<string> all) { all.Add(Clip); }

        // Plays it on the leader's controller for the clip's own length; false when the switch is off or the clip is missing.
        public static bool Play(IOnFootLeader controller)
        {
            if (!On || controller == null) return false;
            var c = HumanoidBody.Clip(Clip);
            if (c == null) return false;
            controller.PlayAction(Clip, c.length);
            return true;
        }
    }
}
