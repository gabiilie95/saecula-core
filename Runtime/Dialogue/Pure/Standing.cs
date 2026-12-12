// How a faction sees the player: two numbers, as in the Subura RPG plan (reputation = regard and fear), not one. Regard runs -100..100
// (hated .. loved), fear 0..100 (nobody .. dread). Answers move them (TalkEffect.Regard / Fear), checks read them (TalkNeed.Regard /
// Fear), and Label names the pair for a window or a log in this package's own words. Engine-free; a game keeps one Standing for the player.
using System;
using System.Collections.Generic;

namespace Saecula.Core.Dialogue
{
    public sealed class Standing
    {
        public const int RegardMin = -100, RegardMax = 100, FearMin = 0, FearMax = 100;
        readonly Dictionary<string, int> regard = new Dictionary<string, int>();
        readonly Dictionary<string, int> fear = new Dictionary<string, int>();

        public int Regard(string faction) => faction != null && regard.TryGetValue(faction, out int v) ? v : 0;
        public int Fear(string faction) => faction != null && fear.TryGetValue(faction, out int v) ? v : 0;

        public void AddRegard(string faction, int d) { if (faction != null) regard[faction] = Clamp(Regard(faction) + d, RegardMin, RegardMax); }
        public void AddFear(string faction, int d) { if (faction != null) fear[faction] = Clamp(Fear(faction) + d, FearMin, FearMax); }

        public IEnumerable<string> Factions()
        {
            var s = new SortedSet<string>(regard.Keys, StringComparer.Ordinal); s.UnionWith(fear.Keys);
            return s;
        }

        public void Clear() { regard.Clear(); fear.Clear(); }

        public string Label(string faction) => StandingRules.Label(Regard(faction), Fear(faction));

        static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    }

    public static class StandingRules
    {
        // Regard bands: hostile <= -30 < cold <= -5 < neutral < 5 <= warm < 30 <= close. Fear bands: low < 10 <= wary < 40 <= dread.
        public static int RegardBand(int r) => r <= -30 ? 0 : r <= -5 ? 1 : r < 5 ? 2 : r < 30 ? 3 : 4;
        public static int FearBand(int f) => f < 10 ? 0 : f < 40 ? 1 : 2;

        static readonly string[,] Labels =
        {
            //  low fear          some fear          dread
            { "Enemy",          "Hated rival",     "Hated and feared" },   // hostile
            { "Distrusted",     "Resented",        "Feared" },             // cold
            { "Stranger",       "Watched",         "Dreaded" },            // neutral
            { "Liked",          "Respected",       "Respected and feared" }, // warm
            { "Friend",         "Trusted muscle",  "Master of the street" }, // close
        };

        public static string Label(int regard, int fear) => Labels[RegardBand(regard), FearBand(fear)];
    }
}
