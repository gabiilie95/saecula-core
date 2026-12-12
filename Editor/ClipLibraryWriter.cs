using System;
using System.Collections.Generic;
using System.IO;
using Ancient.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Saecula.Core.EditorTools
{
    // The editor side of the clip lists (Documentation~/CLIPS.md). Saecula Anims keeps its clips under ThirdParty/<vendor>/Clips/ (not Resources), so nothing ships unless a game asks for it:
    //   - in the editor, ClipLib asks this class (ClipLib.EditorFind): the package's clip files through the game's list Assets/**/SaeculaClips.txt, so play mode and the batch tests see what a player will;
    //   - before every player build (IPreprocessBuildWithReport, and the games' own build methods call Write first), Write() puts the listed clips into <list folder>/Resources/SaeculaAnims/ClipLibrary.asset,
    //     the one asset a player reads them from. It references clips, not files: a file's meshes, avatar and materials stay out of the build.
    // Menu: Saecula > Write clip library. Batch: -executeMethod Saecula.Core.EditorTools.ClipLibraryWriter.WriteBatch
    [InitializeOnLoad]
    public sealed class ClipLibraryWriter : IPreprocessBuildWithReport
    {
        public const string PackageRoot = "Packages/com.saecula.anims";
        public const string ListFile = "SaeculaClips.txt";
        const string Fallback = "Assets/SaeculaAnims";

        public int callbackOrder => -100;
        public void OnPreprocessBuild(BuildReport report)
        {
            int n = Write(out int total);
            if (n == 0 && total > 0) throw new BuildFailedException("SAECULA CLIPS: the clip list ships none of Saecula Anims' " + total + " clips: every figure would stand in a T-pose (check " + ListFile + ")");
        }

        static ClipLibraryWriter() { ClipLib.EditorFind = Find; ClipLib.EditorIndex = Index; }

        // ---- the package's clip files, by key (paths only; a file's clips are loaded the first time a query reaches it)
        struct FileRow { public string key, path; }
        static List<FileRow> files;
        static readonly Dictionary<string, AnimationClip[]> clipsOf = new Dictionary<string, AnimationClip[]>();

        static List<FileRow> Files()
        {
            if (files != null) return files;
            files = new List<FileRow>();
            string root;
            try { root = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(PackageRoot)?.resolvedPath ?? Path.GetFullPath(PackageRoot); } catch (Exception) { return files; }
            root = root.Replace('\\', '/').TrimEnd('/');
            if (!Directory.Exists(root)) return files;
            foreach (var full in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                if (!(full.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) || full.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))) continue;
                string rel = full.Replace('\\', '/').Substring(root.Length).TrimStart('/');
                if (rel.Contains("~/")) continue;                       // (folders ending in ~ are not imported: Unwired~)
                string path = PackageRoot + "/" + rel;
                string key = ClipListRules.KeyOf(path);
                if (key != null) files.Add(new FileRow { key = key, path = path });
            }
            files.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
            return files;
        }

        static AnimationClip[] ClipsOf(string path)
        {
            if (clipsOf.TryGetValue(path, out var have) && (have.Length == 0 || have[0] != null)) return have;
            var list = new List<AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__", StringComparison.Ordinal)) list.Add(c);
            return clipsOf[path] = list.ToArray();
        }

        // ---- the game's list
        static string listPath, listText;
        static DateTime listTime;
        static ClipListRules rules;

        public static string ListPath
        {
            get
            {
                if (listPath != null && File.Exists(listPath)) return listPath;
                listPath = null;
                foreach (var guid in AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(ListFile), new[] { "Assets" }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(guid);
                    if (p.EndsWith("/" + ListFile, StringComparison.Ordinal)) { listPath = p; break; }
                }
                return listPath;
            }
        }

        public static ClipListRules Rules()
        {
            var p = ListPath;
            if (p == null) { if (rules == null || listText != null) { rules = ClipListRules.All(); listText = null; } return rules; }
            var t = File.GetLastWriteTimeUtc(p);
            if (rules == null || listText == null || t != listTime)
            {
                listTime = t;
                listText = File.ReadAllText(p);
                rules = ClipListRules.Parse(listText);
            }
            return rules;
        }

        static AnimationClip[] Find(string query, bool everything, out int inPackage)
        {
            inPackage = 0;
            var r = Rules();
            string q = ClipListRules.Normal(query);
            List<AnimationClip> found = null;
            foreach (var f in Files())
            {
                if (!ClipListRules.Covers(q, f.key)) continue;
                var clips = ClipsOf(f.path);
                inPackage += clips.Length;
                if (!everything && !r.Ships(f.key)) continue;
                (found ??= new List<AnimationClip>()).AddRange(clips);
            }
            return found != null ? found.ToArray() : new AnimationClip[0];
        }

        static List<ClipLib.IndexRow> Index()
        {
            var r = Rules();
            var rows = new List<ClipLib.IndexRow>();
            foreach (var f in Files()) foreach (var c in ClipsOf(f.path)) rows.Add(new ClipLib.IndexRow { key = f.key, clip = c, ships = r.Ships(f.key) });
            return rows;
        }

        // ---- the library a player reads
        public static string OutputPath
        {
            get
            {
                var p = ListPath;
                string dir = p != null ? p.Substring(0, p.LastIndexOf('/')) : Fallback;
                return dir + "/Resources/" + ClipLibrary.ResourceName + ".asset";
            }
        }

        [MenuItem("Saecula/Write clip library")]
        public static void WriteMenu() => Write(out _);

        public static void WriteBatch() => Write(out _);

        // Writes the library; returns how many clips it holds (total: how many the package has).
        public static int Write(out int total)
        {
            files = null;                                  // (a fresh look at the package: a pin bump changes it)
            var r = Rules();
            var lib = ScriptableObject.CreateInstance<ClipLibrary>();
            total = 0;
            int filesShipped = 0;
            foreach (var f in Files())
            {
                var clips = ClipsOf(f.path);
                total += clips.Length;
                if (!r.Ships(f.key) || clips.Length == 0) continue;
                filesShipped++;
                foreach (var c in clips) lib.clips.Add(new ClipLibrary.Entry { key = f.key, clip = c });
            }
            lib.list = listText ?? "*  (no " + ListFile + ": everything)";
            lib.packageClips = total;

            string outPath = OutputPath;
            MakeFolders(outPath.Substring(0, outPath.LastIndexOf('/')));
            var have = AssetDatabase.LoadAssetAtPath<ClipLibrary>(outPath);
            if (have != null) { EditorUtility.CopySerialized(lib, have); EditorUtility.SetDirty(have); UnityEngine.Object.DestroyImmediate(lib); }
            else AssetDatabase.CreateAsset(lib, outPath);
            AssetDatabase.SaveAssets();
            int n = have != null ? have.clips.Count : lib.clips.Count;
            Debug.Log($"SAECULA CLIPS: wrote {outPath}: {n} of {total} clips ({filesShipped} of {Files().Count} files), list {(ListPath ?? "none")}: {r.Describe()}");
            return n;
        }

        static void MakeFolders(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            int slash = folder.LastIndexOf('/');
            string parent = folder.Substring(0, slash);
            MakeFolders(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
        }
    }
}
