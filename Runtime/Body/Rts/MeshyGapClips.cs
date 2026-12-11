using System.Collections.Generic;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Six Meshy text-to-motion clips that fill gaps in our mocap (docs/plans/meshy-trial.md, wave 4b, judged side by side with ours on 2026-11-29): a salute, a victory pose with the sword raised, a sheathe, a guarded retreat, a low thrust under the shield and an overhead cut.
    // They are Humanoid clips in Assets/_Project/Resources/MeshyGap (named after their files: Meshy_Salute, Meshy_Victory, Meshy_Sheathe, Meshy_Retreat, Meshy_LowThrust, Meshy_OverheadCut), read lazily the first time one is asked for, like the other packs.
    // Two replace a mocap clip where one is played (Sword_PowerUp -> Meshy_Victory, Sword_Sheath -> Meshy_Sheathe); the rest are playable by name (PlayAction("Meshy_Salute", seconds)): the action's `seconds` fits the 3 to 6 s Meshy clip to the game's timing, so they are sped up to fit.
    // A clip that is not imported yet changes nothing (the mocap clip plays). Switch ANCIENT_MESHY_GAP_ANIMS (on in play, off in a batch run). Placeholders: listed in docs/placeholders.md.
    public static class MeshyGapClips
    {
        public static bool On = Switches.Bool("ANCIENT_MESHY_GAP_ANIMS", true, false);
        public const string Folder = "MeshyGap";
        public static readonly string[] All = { "Meshy_Salute", "Meshy_Victory", "Meshy_Sheathe", "Meshy_Retreat", "Meshy_LowThrust", "Meshy_OverheadCut", "Cine_Bow", "Cine_Clasp", "Cine_Offer", "Cine_Point", "Cine_Oath", "Cine_Farewell", "Cine_Beckon" };
        // mocap clip -> the Meshy clip that replaces it
        static readonly Dictionary<string, string> Replaces = new Dictionary<string, string> { { "Sword_PowerUp", "Meshy_Victory" }, { "Sword_Sheath", "Meshy_Sheathe" } };
        static HashSet<string> own;
        static bool loaded;

        public static bool Has(string clipName) { if (own == null) own = new HashSet<string>(All); return own.Contains(clipName); }
        public static bool Mapped(string mocapClip, out string meshy) { meshy = null; return On && Replaces.TryGetValue(mocapClip, out meshy); }
        public static void Ensure() { if (loaded) return; loaded = true; using (CoreWatch.Watch("load the Meshy gap animations", 60)) HumanoidBody.AddClips(Folder); }
        public static bool Loaded => loaded;
        // The four clips that replace nothing are listed as actions without loading (the upper-body channel, as any clip not in the whole-body set; the file is read the first time one plays).
        public static void AddActions(List<string> all) { foreach (var n in All) if (!Replaced(n)) all.Add(n); }
        static bool Replaced(string meshy) { foreach (var kv in Replaces) if (kv.Value == meshy) return true; return false; }
    }
}
