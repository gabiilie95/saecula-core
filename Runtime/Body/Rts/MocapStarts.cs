using System.Collections.Generic;
using System.Globalization;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Starts and stops from Mobility Pro (job mv1; the owner, 2026-11-21: "starts, stops, turns on the spot"; the turns were tried and left out, their in-place clips carry no turn of the body; ANCIENT_MOCAP_SET plus ANCIENT_MOCAP_STARTS, on in play, off in a batch run unless 1).
    // The in-place clips (MOB1_*_IPC) carry no travel, so the body's pace through each clip is measured on the game's figure (the planted foot's travel, section startsmeasure) and kept as a table of lines
    // (Rts/MocapStartData.cs): the leader's motor follows that curve while the clip plays (Combat/CommanderController.StartStop).
    //   starts   Stand_Relaxed_To_{Walk,Jog,Run}_F          from rest to the pace of the loop it hands over to (the loop's step phase is set to where the clip ends)
    //   stops    {Walk,Jog,Run}_F_To_Stand_Relaxed[_LU|_RU] the variant whose first frame is nearest the step the body is in (measured against the loop), the motor following the clip's own slowing
    // Cosmetic and local. Cost: a dictionary lookup when a start or a stop begins; a table lookup a frame while one plays; nothing otherwise.
    public static class MocapStarts
    {
        static readonly bool on = Switches.Bool("ANCIENT_MOCAP_STARTS", false, false);          // (off in play too until the foot lock of the IK job holds the start clips' feet: the owner's rule through the coordinator, 2026-11-21)
        public static bool Force;          // (the tests': on whatever the switches say; the set must still be on)
        public static bool On => MocapSet.On && (on || Force) && Table.Count > 0;
        public static bool Disabled;       // (the tests': off for a comparison)
        public static bool Active => On && !Disabled;

        public const string P = "MOB1_";
        public static readonly string[] Gaits = { "Walk", "Jog", "Run" };
        public static readonly string[] Variants = { "", "_LU", "_RU" };
        public static string Start(int gait) => P + "Stand_Relaxed_To_" + Gaits[gait] + "_F_IPC";
        public static string Stop(int gait, int variant) => P + Gaits[gait] + "_F_To_Stand_Relaxed" + Variants[variant] + "_IPC";
        public static IEnumerable<string> Names()
        {
            for (int g = 0; g < 3; g++) { yield return Start(g); for (int v = 0; v < 3; v++) yield return Stop(g, v); }
        }

        // One clip as measured: its length, the distance the body goes in it (m at scale 1), the loop's time fraction its first and last frames match (the left heel's phase is taken off at use), the part of
        // a turn that is played, the angle it turns (degrees, positive to the right), the pace at equal moments (m/s at scale 1) and the share of the turn done at equal moments of the whole clip.
        public sealed class Info
        {
            public string name; public float length, dist, matchStart, matchEnd, from, to, angle; public float[] speed, share;
            public float SpeedAt(float t01)          // m/s at scale 1, t01 the share of the clip gone
            {
                if (speed == null || speed.Length == 0) return 0f;
                float x = Mathf.Clamp01(t01) * (speed.Length - 1);
                int i = Mathf.Min(speed.Length - 2, (int)x);
                return speed.Length == 1 ? speed[0] : Mathf.Lerp(speed[i], speed[i + 1], x - i);
            }
        }
        static Dictionary<string, Info> table;
        public static Dictionary<string, Info> Table
        {
            get
            {
                if (table != null) return table;
                table = new Dictionary<string, Info>();
                foreach (var line in MocapStartData.Lines)
                {
                    var f = line.Split('|');
                    if (f.Length < 10) continue;
                    var i = new Info { name = f[0], length = F(f[1]), dist = F(f[2]), matchStart = F(f[3]), matchEnd = F(f[4]), from = F(f[5]), to = F(f[6]), angle = F(f[7]), speed = Arr(f[8]), share = Arr(f[9]) };
                    table[i.name] = i;
                }
                return table;
            }
        }
        static float F(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : 0f;
        static float[] Arr(string s)
        {
            if (string.IsNullOrEmpty(s)) return new float[0];
            var p = s.Split(' '); var a = new float[p.Length];
            for (int k = 0; k < p.Length; k++) a[k] = F(p[k]);
            return a;
        }
        public static Info Get(string name) => Table.TryGetValue(name, out var i) ? i : null;

        public static void ForgetForTests() { table = null; }
    }
}
