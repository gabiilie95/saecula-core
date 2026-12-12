namespace Ancient.Core
{
    // How a file of the audio pack is imported and kept in memory (Editor/AudioPackImporter.cs sets it, the smoke section checks it): by its folder and size.
    public enum PackKind { Music, Sting, Loop, Short, Long }

    public static class PackKinds
    {
        public const long LongEffectBytes = 24 * 1024;          // over this much Vorbis (about 2.6 s of effect) a clip stays compressed in memory

        // The timber and cannon sets are lazy, big and rarely loud together: kept compressed in memory (decoded they took about 4 MB of the worst case, 2026-11-29).
        static bool IsHeavySet(string p) => p.Contains("/sfx/wood_") || p.Contains("/sfx/cannon_");

        public static PackKind Of(string assetPath, long bytes)
        {
            if (assetPath.Contains("/music/")) return assetPath.Contains("/sting_") ? PackKind.Sting : PackKind.Music;
            if (assetPath.Contains("/amb/") && !assetPath.Contains("/bird_")) return PackKind.Loop;
            return bytes > LongEffectBytes || IsHeavySet(assetPath) ? PackKind.Long : PackKind.Short;
        }
    }
}
