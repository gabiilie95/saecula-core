using System;

namespace Ancient.Core
{
    // How loud a log line is. A line is written when its level is at least Log.Level; Off writes nothing (not even errors).
    public enum LogLevel { Debug = 0, Info = 1, Warn = 2, Error = 3, Off = 4 }

    // What a line is about: the word a mute list names (ANCIENT_LOG_MUTE=world,interior). Add a member at the end; at most 64.
    public enum LogCat { General, World, Save, Join, Warm, Startup, Peoples, Menu, Interior, Ui, Minimap, Ground, Bodies, Path }

    // The one logging facade (au2 audit item 16, docs/LOGGING.md): `Log.Info(LogCat.World, $"WORLD nav {ms} ms")`. The text goes to Unity's log unchanged (the tools and the sections read the lines
    // as they were), but only when the level and the category's mute allow it, so a quiet run writes nothing. A line that is built every frame or in a loop asks first, so nothing is built when it
    // is dropped: `if (Log.On(LogCat.Path)) Log.Info(LogCat.Path, ...)`, or hands a lambda that takes nothing from its surroundings. Warnings and errors ignore the mute list (only the level drops them).
    // Engine-free (UnityEngine.Debug only), so the pure-logic area `logfacade` checks it; the switches are read in Log.Boot.cs (ANCIENT_LOG, ANCIENT_LOG_MUTE).
    public static partial class Log
    {
        public static LogLevel Level = LogLevel.Info;
        static ulong muted;                                 // one bit a category: its Debug and Info lines are dropped
        public static int Dropped;                          // lines the level or the mute list dropped since the start (for the tests)

        // Would a line of this category and level be written now?
        public static bool On(LogCat cat, LogLevel level = LogLevel.Info)
        {
            if (level < Level || Level == LogLevel.Off) return false;
            return level >= LogLevel.Warn || (muted & (1UL << (int)cat)) == 0;
        }

        public static void Info(LogCat cat, string message) { if (On(cat, LogLevel.Info)) UnityEngine.Debug.Log(message); else Dropped++; }
        public static void Info(LogCat cat, Func<string> message) { if (On(cat, LogLevel.Info)) UnityEngine.Debug.Log(message()); else Dropped++; }
        public static void Verbose(LogCat cat, string message) { if (On(cat, LogLevel.Debug)) UnityEngine.Debug.Log(message); else Dropped++; }
        public static void Verbose(LogCat cat, Func<string> message) { if (On(cat, LogLevel.Debug)) UnityEngine.Debug.Log(message()); else Dropped++; }
        public static void Warn(LogCat cat, string message) { if (On(cat, LogLevel.Warn)) UnityEngine.Debug.LogWarning(message); else Dropped++; }
        public static void Error(LogCat cat, string message) { if (On(cat, LogLevel.Error)) UnityEngine.Debug.LogError(message); else Dropped++; }

        public static bool Muted(LogCat cat) => (muted & (1UL << (int)cat)) != 0;

        // The level from its word (debug, info, warn or warning, error, off; any case); null, empty or an unknown word gives `fallback`.
        public static LogLevel ParseLevel(string word, LogLevel fallback)
        {
            switch ((word ?? "").Trim().ToLowerInvariant())
            {
                case "debug": case "verbose": case "all": return LogLevel.Debug;
                case "info": return LogLevel.Info;
                case "warn": case "warning": case "warnings": return LogLevel.Warn;
                case "error": case "errors": return LogLevel.Error;
                case "off": case "none": return LogLevel.Off;
            }
            return fallback;
        }

        // The mute bits of a list of category words (commas, spaces or semicolons between them; any case); unknown words are ignored and counted in `unknown`.
        public static ulong ParseMute(string list, out int unknown)
        {
            unknown = 0; ulong bits = 0;
            if (string.IsNullOrWhiteSpace(list)) return 0;
            foreach (var raw in list.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string w = raw.Trim();
                if (w.Length > 0 && char.IsLetter(w[0]) && Enum.TryParse(w, true, out LogCat c) && Enum.IsDefined(typeof(LogCat), c)) bits |= 1UL << (int)c; else unknown++;
            }
            return bits;
        }

        // Set the level and the mute list from their words (the boot does this from ANCIENT_LOG and ANCIENT_LOG_MUTE; a test can too, and puts them back after).
        public static void Configure(string level, string mute, LogLevel fallback = LogLevel.Info)
        {
            Level = ParseLevel(level, fallback);
            muted = ParseMute(mute, out _);
        }
    }
}
