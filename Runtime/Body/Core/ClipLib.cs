using System.Collections.Generic;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Core
{
    // The animation clips of one folder (or one file), loaded once for the whole game (the body classes each asked for the same folders themselves). An empty folder is reported once: a figure whose clips
    // are missing stands in a T-pose in a player build. The returned array is shared: read it, do not change it.
    // Where the clips come from (0.19.0, Documentation~/CLIPS.md): Saecula Anims keeps its clips OUT of Resources (every pack went into every build of both games); a query is answered
    //   - in the editor, from the package's Clips folders through the game's list SaeculaClips.txt (EditorFind, set by Saecula.Core.Editor), so a test sees exactly what a player will;
    //   - in a player, from the game's clip library (Resources/SaeculaAnims/ClipLibrary, written before the build from the same list);
    //   - and, when neither has the folder, from Resources as before (a game's own clips, such as Ancient Empires' RunSym).
    // ANCIENT_CLIP_LIBRARY=0 ignores the list: in the editor every clip of the package answers (to compare with what the list keeps); in a player only Resources does.
    public static class ClipLib
    {
        public static bool LibraryOn = Switches.Bool("ANCIENT_CLIP_LIBRARY", true, true);

        // Set by the editor (Saecula.Core.Editor ClipLibraryWriter): the clips of the package that answer the query, through the list unless `everything`; inPackage counts the package's clips
        // that answer it whatever the list says (0: the package has nothing there, the query is a game's own Resources folder).
        public delegate AnimationClip[] Finder(string query, bool everything, out int inPackage);
        public static Finder EditorFind;

        // Set by the editor too: every clip of the package with its key and whether this game's list ships it (the smoke sections' report; loads every clip, so only for a test).
        public struct IndexRow { public string key; public AnimationClip clip; public bool ships; }
        public static System.Func<List<IndexRow>> EditorIndex;

        static readonly Dictionary<string, AnimationClip[]> cache = new Dictionary<string, AnimationClip[]>();
        static ClipLibrary library;
        static bool libraryLooked;

        // Every query asked this run (the smoke sections list them against the game's list).
        public static readonly HashSet<string> Queries = new HashSet<string>();
        // Queries the package could answer but the game's list leaves out (each is warned about once).
        public static readonly HashSet<string> NotListed = new HashSet<string>();

        public static AnimationClip[] All(string folder)
        {
            if (!AssetLookup.On) return Load(folder);
            if (cache.TryGetValue(folder, out var hit) && hit != null && hit.Length > 0 && hit[0] != null) return hit;
            var clips = Load(folder);
            if (clips.Length > 0) cache[folder] = clips;
            else if (!NotListed.Contains(ClipListRules.Normal(folder))) AssetLookup.Missing("animation clips", "Resources/" + folder, "the figures that play them stand in a T-pose; check the folder is in Saecula Anims' Clips (or a Resources directory) and its files import with clips");
            return clips;
        }

        // The first clip of one file ("Yummy260/IP_idle_01"): the old Resources.Load<AnimationClip>(path). Null when there is none.
        public static AnimationClip One(string path)
        {
            var all = All(path);
            return all.Length > 0 ? all[0] : null;
        }

        // The game's clip library in a player (null in the editor, and in a game that has none).
        public static ClipLibrary Library
        {
            get
            {
                if (!libraryLooked) { libraryLooked = true; library = Resources.Load<ClipLibrary>(ClipLibrary.ResourceName); }
                return library;
            }
        }

        static AnimationClip[] Load(string folder)
        {
            Queries.Add(ClipListRules.Normal(folder));
            if (EditorFind != null)
            {
                var got = EditorFind(folder, !LibraryOn, out int inPackage);
                if (inPackage > 0)
                {
                    if (got == null || got.Length == 0)
                    {
                        if (NotListed.Add(ClipListRules.Normal(folder)))
                            AssetLookup.Missing("animation clips (not in this game's SaeculaClips.txt)", folder, inPackage + " clip(s) of Saecula Anims are there but this game's clip list leaves them out, so a player build will not have them");
                        return new AnimationClip[0];
                    }
                    return got;
                }
            }
            else if (LibraryOn && Library != null)
            {
                var got = Library.Find(folder);
                if (got.Length > 0) return got;
            }
            return Resources.LoadAll<AnimationClip>(folder);
        }
    }
}
