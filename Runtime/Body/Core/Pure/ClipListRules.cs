using System;
using System.Collections.Generic;

namespace Ancient.Core
{
    // Which clips of Saecula Anims (com.saecula.anims) a game ships. The clips are no longer under a Resources folder (everything there went into every build of both games); each game lists what it
    // plays in its own text file `SaeculaClips.txt` (Documentation~/CLIPS.md), and its clip library (ClipLibrary, written before a build) holds only those clips, without the meshes and avatars of their files.
    //   A line is a key: the path the code asks ClipLib for, as it asked Resources before ("Mixamo", "VillageLife/Bath", "Quaternius/Animations/AnimationLibrary_Unity_Standard", one file
    //   without its extension). "*" ships everything; "-key" leaves that folder or file out and wins over any include; "#" starts a comment. A clip ships when an include covers its key and no exclude does.
    // A game with no list ships everything (the old behaviour, minus the meshes).
    public sealed class ClipListRules
    {
        readonly List<string> include = new List<string>(), exclude = new List<string>();

        public bool Everything { get; private set; }
        public IReadOnlyList<string> Includes => include;
        public IReadOnlyList<string> Excludes => exclude;

        public static ClipListRules All() { var r = new ClipListRules(); r.Everything = true; return r; }

        public static ClipListRules Parse(string text)
        {
            var r = new ClipListRules();
            if (text == null) return r;
            foreach (var raw in text.Split('\n'))
            {
                string line = raw;
                int hash = line.IndexOf('#');
                if (hash >= 0) line = line.Substring(0, hash);
                line = line.Trim();
                if (line.Length == 0) continue;
                if (line == "*") { r.Everything = true; continue; }
                bool minus = line[0] == '-';
                string key = Normal(minus ? line.Substring(1) : line);
                if (key.Length == 0) continue;
                (minus ? r.exclude : r.include).Add(key);
            }
            return r;
        }

        // A path as the code writes it, the way the keys are written: forward slashes, no slash at either end.
        public static string Normal(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            return path.Replace('\\', '/').Trim().Trim('/');
        }

        // Does the folder or file `prefix` hold `key` (the key itself, or a key under the folder). An empty prefix holds everything (Resources.LoadAll("") did).
        public static bool Covers(string prefix, string key)
        {
            if (key == null) return false;
            if (prefix.Length == 0) return true;
            if (key.Length == prefix.Length) return string.Equals(key, prefix, StringComparison.Ordinal);
            return key.Length > prefix.Length && key[prefix.Length] == '/' && key.StartsWith(prefix, StringComparison.Ordinal);
        }

        // Does a query of ClipLib (the old Resources.LoadAll folder) answer with the clips of this key.
        public static bool Answers(string query, string key) => Covers(Normal(query), key);

        public bool Ships(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            foreach (var e in exclude) if (Covers(e, key)) return false;
            if (Everything) return true;
            foreach (var i in include) if (Covers(i, key)) return true;
            return false;
        }

        // The key of a file of the package, from its asset path: ".../ThirdParty/Mixamo/Clips/MixamoGuns/Rifle_Fire.fbx" -> "MixamoGuns/Rifle_Fire". Null when the file is not under a Clips folder.
        public const string ClipsDir = "/Clips/";
        public static string KeyOf(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            string p = assetPath.Replace('\\', '/');
            int at = p.IndexOf(ClipsDir, StringComparison.Ordinal);
            if (at < 0) return null;
            string rest = p.Substring(at + ClipsDir.Length);
            int slash = rest.LastIndexOf('/'), dot = rest.LastIndexOf('.');
            if (dot > slash) rest = rest.Substring(0, dot);
            return rest.Length == 0 ? null : rest;
        }

        // One line for the log: what the list keeps and leaves out.
        public string Describe() => (Everything ? "everything" : include.Count + " folders or files") + (exclude.Count > 0 ? ", minus " + exclude.Count : "");
    }
}
