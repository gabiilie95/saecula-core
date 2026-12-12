using System;
using System.Collections.Generic;
using Ancient.Rts;

namespace Saecula.PureChecks
{
    // Runtime/Compass: the compass bar's rules (CompassRules), moved from Ancient Empires with the checks it ran, plus the Add helper both games' sources use.
    static class CompassChecks
    {
        static bool Near(float a, float b) => Math.Abs(a - b) < 0.01f;
        static void Check(bool ok, string what) => Saecula.PureChecks.Check.That(ok, what);

        [Area("compass")]
        static void Rules()
        {
            Check(Near(CompassRules.Bearing(0, 0, 0, 10), 0f) && Near(CompassRules.Bearing(0, 0, 10, 0), 90f) && Near(CompassRules.Bearing(0, 0, 0, -10), 180f) && Near(CompassRules.Bearing(0, 0, -10, 0), 270f), "compass: bearings run from north (+z) clockwise");
            Check(Near(CompassRules.Delta(350f, 10f), 20f) && Near(CompassRules.Delta(10f, 350f), -20f), "compass: the turn is the short way round");
            Check(Near(CompassRules.Offset(0f, 0f), 0f) && Near(CompassRules.Offset(0f, 45f), 0.5f) && Near(CompassRules.Offset(0f, -90f), -1f) && float.IsNaN(CompassRules.Offset(0f, 180f)), "compass: the middle is the heading, a quarter turn is an end, behind is out");
            Check(CompassRules.CardinalOf(0f) == "N" && CompassRules.CardinalOf(92f) == "E" && CompassRules.CardinalOf(359f) == "N" && CompassRules.CardinalOf(225f) == "SW", "compass: cardinals by the nearest eighth");
            Check(CompassRules.Strength(CompassKind.Find, 50f) == 1f && CompassRules.Strength(CompassKind.Find, 300f) == 0f && CompassRules.Strength(CompassKind.Find, 200f) > 0.4f && CompassRules.Strength(CompassKind.Find, 200f) < 1f, "compass: a find is full when near, fades, and is gone beyond its range");

            var all = new List<CompassMark>
            {
                new CompassMark { kind = CompassKind.Find, name = "Loot", bearing = 10f, metres = 40f },
                new CompassMark { kind = CompassKind.Quest, name = "Wolves", bearing = 20f, metres = 900f },
                new CompassMark { kind = CompassKind.Settlement, name = "Behind", bearing = 180f, metres = 100f },
                new CompassMark { kind = CompassKind.Find, name = "Far", bearing = 5f, metres = 900f },
            };
            var v = CompassRules.Visible(all, 0f);
            Check(v.Count == 2 && v[v.Count - 1].kind == CompassKind.Quest, "compass: behind and out of range are dropped, the quest is drawn last (on top)");
            Check(CompassRules.Focus(v, 20f) >= 0 && v[CompassRules.Focus(v, 20f)].name == "Wolves" && CompassRules.Focus(v, 90f) == -1, "compass: the mark in the middle is read out, none when nothing is there");
            var many = new List<CompassMark>();
            for (int i = 0; i < 40; i++) many.Add(new CompassMark { kind = CompassKind.Place, name = "p" + i, bearing = (i * 6f + 260f) % 360f, metres = 10f + i });
            Check(CompassRules.Visible(many, 20f).Count == CompassRules.MaxMarks, "compass: at most a dozen marks");
            var dup = new List<CompassMark> { new CompassMark { kind = CompassKind.Giver, name = "a", bearing = 30f, metres = 50f }, new CompassMark { kind = CompassKind.Place, name = "b", bearing = 32f, metres = 20f }, new CompassMark { kind = CompassKind.Place, name = "c", bearing = 60f, metres = 20f } };
            var dv = CompassRules.Visible(dup, 30f);
            Check(dv.Count == 2 && dv.Exists(x => x.name == "a") && dv.Exists(x => x.name == "c"), "compass: two marks on one spot of the strip show the more important only");
            Check(CompassRules.Reading(new CompassMark { name = "Old Oak", metres = 184f }) == "Old Oak, 180 m" && CompassRules.Reading(new CompassMark { name = "", metres = 1500f }).EndsWith("1.5 km"), "compass: the reading gives the name and the distance");
            Check(CompassRules.Shown(true, true, false, true) && CompassRules.Shown(true, true, true, false) && !CompassRules.Shown(false, true, true, true) && !CompassRules.Shown(true, false, true, true) && !CompassRules.Shown(true, true, false, false), "compass: shown on foot in a match or the hub, only with the switch on");

            // Add: out of range and under-foot marks are dropped; the bearing is from the spot
            var into = new List<CompassMark>();
            Check(CompassRules.Add(into, CompassKind.Place, "Popina", 0f, 0f, 100f, 0f) && into.Count == 1 && Near(into[0].bearing, 90f) && Near(into[0].metres, 100f), "compass add: a place due east is at 90 degrees, 100 m");
            Check(!CompassRules.Add(into, CompassKind.Find, "Far find", 0f, 0f, 0f, 500f) && !CompassRules.Add(into, CompassKind.Place, "Underfoot", 0f, 0f, 1f, 1f) && into.Count == 1, "compass add: beyond the kind's range, or under the feet, is not added");
            // 0.22.0: the Gate kind
            Check(CompassRules.Strength(CompassKind.Gate, 1000f) > 0.4f && CompassRules.Strength(CompassKind.Gate, 1300f) == 0f && CompassRules.Letter(CompassKind.Gate) == ">", "a gate shows from a kilometre, with its own letter");
        }
    }
}
