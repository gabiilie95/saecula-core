using System.Collections.Generic;
using UnityEngine;

namespace Ancient.Core
{
    // The animation clips of one Resources folder, loaded once for the whole game (the body classes each asked for the same folders themselves). An empty folder is reported once: a figure whose clips
    // are missing stands in a T-pose in a player build. The returned array is shared: read it, do not change it.
    public static class ClipLib
    {
        static readonly Dictionary<string, AnimationClip[]> cache = new Dictionary<string, AnimationClip[]>();

        public static AnimationClip[] All(string folder)
        {
            if (!AssetLookup.On) return Resources.LoadAll<AnimationClip>(folder);
            if (cache.TryGetValue(folder, out var hit) && hit != null && hit.Length > 0 && hit[0] != null) return hit;
            var clips = Resources.LoadAll<AnimationClip>(folder);
            if (clips.Length > 0) cache[folder] = clips;
            else AssetLookup.Missing("animation clips", "Resources/" + folder, "the figures that play them stand in a T-pose; check the folder is under a Resources directory and its fbx files import with clips");
            return clips;
        }
    }
}
