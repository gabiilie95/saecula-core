using System;
using System.Collections.Generic;
using System.Globalization;

namespace Saecula.Core.Compass
{
    // THE COMPASS BAR'S RULES for either game (moved and widened from Ancient Empires' Rts/CompassRules.cs, owner 2026-11-30: "a compass top center of screen with POIs for more rpg style navigation";
    // Gabriel 2026-12-12: Subura needs it too). Where a bearing stands on the strip, which marks are drawn and in what order, how far each kind is shown and how a mark fades with the distance.
    // No engine in it: a game hands over plain marks, CompassView draws them. Bearings: 0 is north (+z), 90 east (+x), clockwise, the same as a camera's yaw.
    // New next to Ancient Empires' copy: the Gate kind (the way out of a region: a city gate, a road post) and Id on a mark, so a game can tell which mark is read out.
    public enum CompassKind { Quest = 0, Giver = 1, Place = 2, Gate = 3, Settlement = 4, Find = 5 }

    public struct CompassMark
    {
        public CompassKind kind;
        public string name;
        public string id;                      // optional: what the game calls it (a Focus result is looked up by it)
        public float bearing, metres;          // the mark's bearing from the viewer, degrees (0..360), and the flat distance
    }

    public static class CompassRules
    {
        public const float HalfView = 90f;          // the strip shows 180 degrees: the view's heading in the middle, a quarter turn at each end
        public const int MaxMarks = 12;
        public const float MinGap = 5f;             // two marks nearer than this in bearing would sit on each other: the more important one is kept
        public const float FocusDegrees = 6f;       // a mark this close to the middle is read out under the strip
        public static readonly string[] Cardinals = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };

        // The bearing of `to` seen from `from` (flat), degrees 0..360, 0 north.
        public static float Bearing(float fromX, float fromZ, float toX, float toZ)
        {
            double deg = Math.Atan2(toX - fromX, toZ - fromZ) * 180.0 / Math.PI;
            return (float)((deg % 360.0 + 360.0) % 360.0);
        }

        public static float Flat(float fromX, float fromZ, float toX, float toZ)
        {
            float dx = toX - fromX, dz = toZ - fromZ;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        // The turn from the view's heading to a bearing, -180..180 (negative: to the left).
        public static float Delta(float heading, float bearing)
        {
            float d = (bearing - heading) % 360f;
            if (d > 180f) d -= 360f; else if (d <= -180f) d += 360f;
            return d;
        }

        // Where a bearing stands on the strip: -1 (left end) .. 1 (right end), the middle 0; NaN when it is behind the view.
        public static float Offset(float heading, float bearing)
        {
            float d = Delta(heading, bearing);
            return Math.Abs(d) > HalfView ? float.NaN : d / HalfView;
        }

        // How far a kind is shown (metres): the quest, the gates and the settlements far, a find only when it is near.
        public static float RangeOf(CompassKind k)
        {
            switch (k)
            {
                case CompassKind.Quest: return 4000f;
                case CompassKind.Giver: return 600f;
                case CompassKind.Place: return 500f;
                case CompassKind.Gate: return 1200f;
                case CompassKind.Settlement: return 1500f;
                default: return 220f;
            }
        }

        // 1 near, fading to 0.45 at the edge of its range; 0 beyond it.
        public static float Strength(CompassKind k, float metres)
        {
            float r = RangeOf(k);
            if (metres > r) return 0f;
            if (metres <= r * 0.35f) return 1f;
            return 1f - 0.55f * (metres - r * 0.35f) / (r * 0.65f);
        }

        // Which marks the strip draws: those in range and in view, the followed quest first, then by kind, then near before far; at most MaxMarks.
        // Returns a new list in draw order (the one for the middle last, so it is on top).
        public static List<CompassMark> Visible(List<CompassMark> all, float heading)
        {
            var list = new List<CompassMark>(MaxMarks);
            if (all == null) return list;
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i];
                if (Strength(m.kind, m.metres) <= 0f || float.IsNaN(Offset(heading, m.bearing))) continue;
                list.Add(m);
            }
            list.Sort((a, b) => a.kind != b.kind ? ((int)a.kind).CompareTo((int)b.kind) : a.metres.CompareTo(b.metres));
            for (int i = 1; i < list.Count; i++)          // (no two marks on one spot of the strip: the earlier, more important one stays)
                for (int j = 0; j < i; j++)
                    if (Math.Abs(Delta(list[j].bearing, list[i].bearing)) < MinGap) { list.RemoveAt(i); i--; break; }
            if (list.Count > MaxMarks) list.RemoveRange(MaxMarks, list.Count - MaxMarks);
            list.Reverse();          // (the least important first: the quest is drawn last, over the rest)
            return list;
        }

        // The mark nearest the middle of the strip within FocusDegrees (quest first on a tie), or -1.
        public static int Focus(List<CompassMark> marks, float heading)
        {
            int best = -1; float bd = FocusDegrees + 0.001f; int bk = 99;
            if (marks == null) return -1;
            for (int i = 0; i < marks.Count; i++)
            {
                float d = Math.Abs(Delta(heading, marks[i].bearing)); int k = (int)marks[i].kind;
                if (d < bd - 0.0001f || (Math.Abs(d - bd) <= 0.0001f && k < bk)) { if (d <= FocusDegrees) { best = i; bd = d; bk = k; } }
            }
            return best;
        }

        // "Old Oak Outpost, 180 m": distance to the nearest ten metres, a kilometre and a tenth beyond a thousand.
        public static string Reading(CompassMark m)
        {
            string d = m.metres >= 1000f ? (m.metres / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " km" : (Math.Max(10, (int)Math.Round(m.metres / 10.0) * 10)).ToString(CultureInfo.InvariantCulture) + " m";
            return (string.IsNullOrEmpty(m.name) ? "" : m.name + ", ") + d;
        }

        // The word of the cardinal or intercardinal nearest a heading ("NE").
        public static string CardinalOf(float heading) => Cardinals[(int)Math.Round(((heading % 360f + 360f) % 360f) / 45f) % 8];

        // The one letter inside a mark's diamond.
        public static string Letter(CompassKind k)
        {
            switch (k)
            {
                case CompassKind.Quest: return "!";
                case CompassKind.Giver: return "?";
                case CompassKind.Gate: return ">";
                default: return "";
            }
        }

        // The compass is drawn when its switch is on and the viewer is on foot and nothing covers the world (a menu, a conversation, a cinematic).
        public static bool Shown(bool on, bool onFoot, bool covered) => on && onFoot && !covered;

        // Adds a mark from where the viewer stands, or none when it is out of its kind's range or on top of the viewer (under 3 m).
        public static bool Add(List<CompassMark> into, CompassKind k, string name, string id, float fromX, float fromZ, float toX, float toZ)
        {
            float metres = Flat(fromX, fromZ, toX, toZ);
            if (metres > RangeOf(k) || metres < 3f) return false;
            into.Add(new CompassMark { kind = k, name = name, id = id, metres = metres, bearing = Bearing(fromX, fromZ, toX, toZ) });
            return true;
        }
    }
}
