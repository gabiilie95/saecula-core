using System;
using System.Globalization;

namespace Saecula.Core.Settings
{
    // Where shared code reads its switches. Each game keeps its own table of switches (its debug menu, the online host's values, a play profile for
    // batch runs) and plugs it in here at start-up: Resolve answers a key, BatchDefaultsNow says whether this run reads batch defaults. With nothing
    // plugged in, a key is the process environment's and a batch run is one started with -batchmode (SAECULA_PROFILE=play reads play defaults).
    // Keys keep the game's own prefix (ANCIENT_*, SUBURA_*): shared code names the key its first game gave it, and a game may translate keys in Resolve.
    public static class Switches
    {
        public static Func<string, string> Resolve = Environment.GetEnvironmentVariable;
        public static Func<bool> BatchDefaultsNow;
        public static Func<bool> PlayProfileNow;

        static readonly bool batchMode = Array.IndexOf(Environment.GetCommandLineArgs(), "-batchmode") >= 0;
        static readonly bool playProfile = (Environment.GetEnvironmentVariable("SAECULA_PROFILE") ?? "").Trim().ToLowerInvariant() == "play";

        // A batch run asked to read play defaults (a game's play profile).
        public static bool PlayProfile => PlayProfileNow != null ? PlayProfileNow() : playProfile;

        // True when this run reads batch defaults.
        public static bool BatchDefaults => BatchDefaultsNow != null ? BatchDefaultsNow() : batchMode && !PlayProfile;

        // The switch's text, or null when nothing sets it.
        public static string Raw(string key) => Resolve != null ? Resolve(key) : Environment.GetEnvironmentVariable(key);

        public static string Get(string key, string fallback) { string v = Raw(key); return string.IsNullOrEmpty(v) ? fallback : v; }

        public static string Str(string key, string fallback = null) => Get(key, fallback);

        // A yes/no switch: 0, false, off, no are off; 1, true, on, yes are on; nothing (or anything else) is the default of the run (play or batch).
        public static bool Bool(string key, bool play, bool batch)
        {
            switch ((Raw(key) ?? "").Trim().ToLowerInvariant())
            {
                case "0": case "false": case "off": case "no": return false;
                case "1": case "true": case "on": case "yes": return true;
            }
            return BatchDefaults ? batch : play;
        }

        public static int Int(string key, int fallback) => int.TryParse(Raw(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;

        public static float Float(string key, float fallback) => float.TryParse(Raw(key), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
    }
}
