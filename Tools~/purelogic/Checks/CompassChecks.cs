using System;
using System.Collections.Generic;
using Saecula.Core.Compass;

namespace Saecula.PureChecks
{
    // Runtime/Compass/Pure/CompassRules.cs: the strip's sums (the checks Ancient Empires ran on its own copy, plus the Gate kind and Add).
    static class CompassChecks
    {
        static void Check(bool ok, string what) => Saecula.PureChecks.Check.That(ok, what);
        static bool Near(float a, float b) => Math.Abs(a - b) < 0.01f;

        [Area("compass")]
        static void Rules()
        {
            Check(Near(CompassRules.Bearing(0, 0, 0, 10), 0f) && Near(CompassRules.Bearing(0, 0, 10, 0), 90f) && Near(CompassRules.Bearing(0, 0, 0, -10), 180f) && Near(CompassRules.Bearing(0, 0, -10, 0), 270f), "bearings run from north (+z) clockwise");
            Check(Near(CompassRules.Delta(350f, 10f), 20f) && Near(CompassRules.Delta(10f, 350f), -20f), "the turn is the short way round");
            Check(Near(CompassRules.Offset(0f, 0f), 0f) && Near(CompassRules.Offset(0f, 45f), 0.5f) && Near(CompassRules.Offset(0f, -90f), -1f) && float.IsNaN(CompassRules.Offset(0f, 180f)), "the middle is the heading, a quarter turn is an end, behind is out");
            Check(CompassRules.CardinalOf(0f) == "N" && CompassRules.CardinalOf(92f) == "E" && CompassRules.CardinalOf(359f) == "N" && CompassRules.CardinalOf(225f) == "SW", "cardinals by the nearest eighth");
            Check(CompassRules.Strength(CompassKind.Find, 50f) == 1f && CompassRules.Strength(CompassKind.Find, 300f) == 0f && CompassRules.Strength(CompassKind.Find, 200f) > 0.4f && CompassRules.Strength(CompassKind.Find, 200f) < 1f, "a find is full when near, fades, gone beyond range");
            Check(CompassRules.Strength(CompassKind.Gate, 1000f) > 0.4f && CompassRules.Strength(CompassKind.Gate, 1300f) == 0f, "a gate shows from a kilometre");

            var all = new List<CompassMark>
            {
                new CompassMark { kind = CompassKind.Find, name = "Loot", bearing = 10f, metres = 40f },
                new CompassMark { kind = CompassKind.Quest, name = "Wolves", bearing = 20f, metres = 900f },
                new CompassMark { kind = CompassKind.Settlement, name = "Behind", bearing = 180f, metres = 100f },
                new CompassMark { kind = CompassKind.Find, name = "Far", bearing = 5f, metres = 900f },
            };
            var v = CompassRules.Visible(all, 0f);
            Check(v.Count == 2 && v[v.Count - 1].kind == CompassKind.Quest, "behind and out of range are dropped, the quest is drawn last (on top)");
            Check(CompassRules.Focus(v, 20f) >= 0 && v[CompassRules.Focus(v, 20f)].name == "Wolves" && CompassRules.Focus(v, 90f) == -1, "the mark in the middle is read out, none when nothing is there");
            var many = new List<CompassMark>();
            for (int i = 0; i < 40; i++) many.Add(new CompassMark { kind = CompassKind.Place, name = "p" + i, bearing = (i * 6f + 260f) % 360f, metres = 10f + i });
            Check(CompassRules.Visible(many, 20f).Count == CompassRules.MaxMarks, "at most a dozen marks");
            var dup = new List<CompassMark> { new CompassMark { kind = CompassKind.Giver, name = "a", bearing = 30f, metres = 50f }, new CompassMark { kind = CompassKind.Place, name = "b", bearing = 32f, metres = 20f }, new CompassMark { kind = CompassKind.Place, name = "c", bearing = 60f, metres = 20f } };
            var dv = CompassRules.Visible(dup, 30f);
            Check(dv.Count == 2 && dv.Exists(x => x.name == "a") && dv.Exists(x => x.name == "c"), "two marks on one spot of the strip show the more important only");
            Check(CompassRules.Reading(new CompassMark { name = "Old Oak", metres = 184f }) == "Old Oak, 180 m" && CompassRules.Reading(new CompassMark { name = "", metres = 1500f }).EndsWith("1.5 km"), "the reading gives the name and the distance");
            Check(CompassRules.Shown(true, true, false) && !CompassRules.Shown(false, true, false) && !CompassRules.Shown(true, false, false) && !CompassRules.Shown(true, true, true), "shown on foot with the switch on and nothing covering the world");

            var into = new List<CompassMark>();
            bool near = CompassRules.Add(into, CompassKind.Gate, "Porta Esquilina", "porta", 0, 0, 0, 500);
            bool onTop = CompassRules.Add(into, CompassKind.Gate, "Here", "here", 0, 0, 1, 1);
            bool far = CompassRules.Add(into, CompassKind.Find, "Far", "far", 0, 0, 0, 500);
            Check(near && !onTop && !far && into.Count == 1 && into[0].id == "porta" && Near(into[0].bearing, 0f) && Near(into[0].metres, 500f), "Add keeps a mark in range and drops one on the viewer or beyond its range");
            Check(CompassRules.Letter(CompassKind.Gate) == ">" && CompassRules.Letter(CompassKind.Quest) == "!" && CompassRules.Letter(CompassKind.Find) == "", "letters in the diamonds");
        }
    }
}
