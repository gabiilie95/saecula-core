using Ancient.Core;

namespace Saecula.PureChecks
{
    // Runtime/Body/Core/Pure/ClipListRules: which clips of Saecula Anims a game's SaeculaClips.txt ships (Documentation~/CLIPS.md).
    static class ClipChecks
    {
        [Area("cliplist")]
        static void Rules()
        {
            Check.That(ClipListRules.KeyOf("Packages/com.saecula.anims/ThirdParty/Mixamo/Clips/MixamoGuns/Rifle_Fire.fbx") == "MixamoGuns/Rifle_Fire", "a file's key is its path under Clips, without the extension");
            Check.That(ClipListRules.KeyOf("Packages/com.saecula.anims/ThirdParty/Quaternius/Clips/Quaternius/Animations/AnimationLibrary_Unity_Standard.fbx") == "Quaternius/Animations/AnimationLibrary_Unity_Standard", "the base library keeps the path the body asks for");
            Check.That(ClipListRules.KeyOf("Packages\\com.saecula.anims\\ThirdParty\\MoCapCentral\\Clips\\VillageLife\\Bath\\MCU_am_BathWood_Idle_01.anim") == "VillageLife/Bath/MCU_am_BathWood_Idle_01", "back slashes read as slashes");
            Check.That(ClipListRules.KeyOf("Packages/com.saecula.anims/ThirdParty/Quaternius/Resources/Quaternius/Characters/Superhero_Male_FullBody.fbx") == null, "a file outside Clips (the bodies, still in Resources) has no key");

            Check.That(ClipListRules.Answers("Mixamo", "Mixamo/Work_Chop") && !ClipListRules.Answers("Mixamo", "MixamoGuns/Rifle_Fire"), "a folder answers its own files, not a folder whose name starts the same (Resources.LoadAll(\"Mixamo\") never reached MixamoGuns)");
            Check.That(ClipListRules.Answers("VillageLife", "VillageLife/Bath/MCU_am_BathWood_Idle_01") && ClipListRules.Answers("VillageLife/Bath/", "VillageLife/Bath/MCU_am_BathWood_Idle_01"), "a folder answers its sub-folders; a trailing slash is the same folder");
            Check.That(ClipListRules.Answers("Quaternius/Animations/AnimationLibrary_Unity_Standard", "Quaternius/Animations/AnimationLibrary_Unity_Standard"), "a query of one file answers that file");
            Check.That(ClipListRules.Answers("", "Yummy260/IP_idle_01"), "an empty query answers everything (as Resources.LoadAll(\"\") did)");

            var r = ClipListRules.Parse("# Subura\nMixamo\nVillageLife   # the townsfolk\n-VillageLife/Rake\n\nQuaternius/Animations/AnimationLibrary_Unity_Standard\n");
            Check.That(r.Includes.Count == 3 && r.Excludes.Count == 1 && !r.Everything, "comments and blank lines are skipped; '-' marks a leave-out");
            Check.That(r.Ships("Mixamo/Work_Chop") && r.Ships("VillageLife/Bath/MCU_am_BathWood_Idle_01") && !r.Ships("VillageLife/Rake/MCU_am_Rake_Hoe_01"), "an include ships its folder; a leave-out wins inside it");
            Check.That(!r.Ships("MixamoGuns/Rifle_Fire") && !r.Ships("Quaternius/Animations/AnimationLibrary2_Unity_Moves") && r.Ships("Quaternius/Animations/AnimationLibrary_Unity_Standard"), "nothing ships that no line names");
            var all = ClipListRules.Parse("*\n-MixamoGuns\n");
            Check.That(all.Everything && all.Ships("Yummy260/IP_idle_01") && !all.Ships("MixamoGuns/Rifle_Fire"), "'*' ships everything but the leave-outs");
            Check.That(ClipListRules.All().Ships("HorseRider/A_Rider_MountUP_Left") && !ClipListRules.Parse("").Ships("Mixamo/Work_Chop"), "no list file ships everything; an empty list ships nothing");
            Check.That(!r.Ships(null) && !r.Ships(""), "no key, no clip");
        }
    }
}
