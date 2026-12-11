using System.Collections.Generic;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Core
{
    // The one place the game's code finds its shaders, its data files and its animation clips (ShaderLib, DataFile, ClipLib): one cache each, and one clear line when something is missing, which says
    // what the asset was and what a pink material or a T-pose in a player build means. Before, 47 files called Shader.Find / Resources.Load<Shader> their own way, 25 loaded a TextAsset and the
    // body classes each ran LoadAll<AnimationClip>, so a missing asset was a silent null and a different guess in every file.
    // ANCIENT_ASSET_LOOKUP=0: the old direct calls, with no cache and no message (the same asset is found either way; this only gates the cache and the warning).
    public static class AssetLookup
    {
        public static bool On = Switches.Bool("ANCIENT_ASSET_LOOKUP", true, true);

        static readonly HashSet<string> told = new HashSet<string>();

        // One warning per missing asset for the whole run (a lookup made every frame would flood the log); the text is what a tester pastes into a bug report.
        internal static void Missing(string kind, string path, string consequence)
        {
            if (!told.Add(kind + ":" + path)) return;
            Log.Warn(LogCat.General, "ASSETS missing " + kind + " '" + path + "': " + consequence);
        }

        // How many different assets have been reported missing (the pure-logic and smoke checks read it).
        public static int MissingCount => told.Count;
    }
}
