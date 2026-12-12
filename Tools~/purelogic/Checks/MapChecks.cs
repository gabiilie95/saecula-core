using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Saecula.Core.Map;

namespace Saecula.PureChecks
{
    static class MapChecks
    {
        static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, Environment.GetEnvironmentVariable("SAECULA_ROOT") ?? "."));
        static RomeMap Map() => RomeMap.Load(File.ReadAllText(Path.Combine(Root, "Runtime/Resources/SaeculaMap/rome_map.json")));

        [Area("minijson")]
        static void Json()
        {
            var o = MiniJson.Parse("{\"a\":[1,2.5,-3e2,true,false,null],\"b\":\"x\\\"y\\n\\u00e9\",\"c\":{}}") as Dictionary<string, object>;
            Check.That(o != null && ((List<object>)o["a"]).Count == 6, "parses an array");
            Check.That((double)((List<object>)o["a"])[2] == -300, "parses exponents");
            Check.That((string)o["b"] == "x\"y\né", "parses escapes");
            Check.That(MiniJson.Write(MiniJson.Parse(MiniJson.Write(o))) == MiniJson.Write(o), "write and read agree");
            bool threw = false; try { MiniJson.Parse("{\"a\":1,}"); } catch (FormatException) { threw = true; }
            Check.That(threw, "refuses a trailing comma");
        }

        [Area("geo")]
        static void Shapes()
        {
            var a = new Geo.Rect(0, 0, 10, 4, 0);
            Check.That(Geo.Overlap(a, new Geo.Rect(9, 0, 10, 4, 0)), "touching boxes that overlap by 1 m overlap");
            Check.That(!Geo.Overlap(a, new Geo.Rect(10.5, 0, 10, 4, 0)), "boxes apart do not");
            Check.That(Geo.Overlap(a, new Geo.Rect(0, 0, 1, 30, 90)), "a turned box across overlaps");
            Check.That(!Geo.Overlap(new Geo.Rect(0, 0, 2, 2, 45), new Geo.Rect(3.0, 0, 2, 2, 45)), "turned diamonds side by side do not");
            var seg = Geo.Segment(0, 0, 0, 10, 4);
            Check.That(Math.Abs(seg.Hd - 5) < 1e-9 && Math.Abs(seg.Cz - 5) < 1e-9 && Math.Abs(seg.Yaw) < 1e-9, "a north segment is a box along z");
            seg.Axes(out double ux, out double uz, out double vx, out double vz);
            var east = Geo.Segment(0, 0, 10, 0, 4); east.Axes(out ux, out uz, out vx, out vz);
            Check.That(Math.Abs(vx - 1) < 1e-9 && Math.Abs(vz) < 1e-9, "an east segment's length runs along x (yaw 90)");
        }

        [Area("map")]
        static void Load()
        {
            var m = Map();
            Check.That(m.Streets.Count > 40 && m.Things.Count > 300, "the map loads its streets and things");
            foreach (var id in new[] { "hub-republic", "hub-capena", "subura", "subura-slice", "subura-esquiline", "palatine", "velabrum", "forum-boarium", "docks", "circus" })
                Check.That(m.Region(id) != null, "region " + id);
            Check.That(m.Things.Select(t => t.Id).Distinct().Count() == m.Things.Count, "thing ids are unique");
            Check.That(m.Streets.Select(t => t.Id).Distinct().Count() == m.Streets.Count, "street ids are unique");
            foreach (var s in m.Streets)
            {
                Check.That(s.Xz.Length >= 4 && s.Xz.Length % 2 == 0, s.Id + ": at least one segment");
                Check.That(s.Y == null || s.Y.Length == s.Points, s.Id + ": one height per point");
                Check.That(s.From <= s.To, s.Id + ": years in order");
            }

            // Years: the Temple of Honos and Virtus (205 BC) is not in the hub's year (210 BC), the Temple of Honos (234 BC) is.
            var capena = m.Cut("hub-capena");
            Check.That(capena.Things.Any(t => t.Id == "temple-honos") && !capena.Things.Any(t => t.Id == "temple-honos-virtus"), "the hub's year shows Honos, not yet Virtus");
            Check.That(m.Cut("hub-capena", -100).Things.Any(t => t.Id == "temple-honos-virtus"), "a later year shows Virtus");
            Check.That(capena.Things.Any(t => t.Id == "porta-capena") && capena.Streets.Any(s => s.Id == "capena-road"), "the hub's cut reaches the Porta Capena");
            Check.That(!capena.Things.Any(t => t.District == "subura"), "the hub's cut holds nothing of the Subura");

            // The Subura climbs from the Forum toward the Esquiline.
            Check.That(m.GroundAt(20, 330) < m.GroundAt(270, 330) && m.GroundAt(270, 330) < m.GroundAt(470, 420), "the Clivus Suburanus climbs east");
            Check.That(Math.Abs(m.GroundAt(270, 330) - m.GroundAt(20, 330) - 8) < 0.5, "the slice's street climbs about 8 m");
        }

        [Area("esquiline")]
        static void EsquilineFields()
        {
            var m = Map();
            var cut = m.Cut("subura-esquiline");
            Check.That(cut.Things.Any(t => t.Id == "porta-esquilina") && cut.Streets.Any(s => s.Id == "clivus-suburanus") && cut.Things.Any(t => t.Id == "popina-crossroads"), "the cut holds the slice's block, the Clivus and the gate");
            Check.That(cut.Streets.Any(s => s.Id == "via-labicana") && cut.Streets.Any(s => s.Id == "via-praenestina"), "both roads leave by the gate");
            Check.That(cut.Things.Count(t => t.Kind.Contains("tomb") || t.Kind == "columbarium" || t.Kind == "tumulus") > 20, "the roads are lined with tombs");
            Check.That(cut.Things.Any(t => t.Kind == "graveyard") && cut.Things.Any(t => t.Kind == "agger") && cut.Things.Any(t => t.Kind == "campus") && cut.Things.Count(t => t.Kind == "milestone") == 2, "graveyard, rampart, execution ground and two milestones");
            var lab = cut.Streets.First(s => s.Id == "via-labicana"); var pra = cut.Streets.First(s => s.Id == "via-praenestina");
            // no tomb or building stands on a road
            foreach (var t in cut.Things.Where(t => t.W > 0 && t.D > 0 && t.District == "esquiline" && (t.Kind.Contains("tomb") || t.Kind == "columbarium" || t.Kind == "tumulus" || t.Kind == "inn")))
            {
                var r = new Geo.Rect(t.X, t.Z, t.W, t.D, t.Yaw);
                foreach (var s in new[] { lab, pra })
                    for (int i = 0; i + 1 < s.Points; i++)
                        Check.That(!Geo.Overlap(r, Geo.Segment(s.Xz[2 * i], s.Xz[2 * i + 1], s.Xz[2 * i + 2], s.Xz[2 * i + 3], s.Width)), t.Id + " stands on " + s.Id);
            }
            Check.That(cut.Things.Where(t => t.Kind == "milestone").All(t => cut.Region("subura-esquiline") == null || m.Region("subura-esquiline").Contains(t.X, t.Z)), "milestones inside the region");
            Check.That(cut.GroundAt(836, 337) > cut.GroundAt(470, 420) && !m.Cut("hub-capena").Things.Any(t => t.District == "esquiline"), "the fields rise outward and stay out of the hub's cut");
        }

        [Area("hubroundtrip")]
        static void HubRoundTrip()
        {
            var m = Map();
            var original = MiniJson.Parse(File.ReadAllText(Path.Combine(Root, "Tools~/map/fixtures/capital_slice_republic.json")));
            var r = m.Region("hub-republic");
            var cut = m.Cut(r, r.Year);
            var back = LayerExport.Export(cut, r, "roads", LayerExport.CapitalLayers);
            Check.That(MiniJson.Write(back, true) == MiniJson.Write(original, true), "the hub's cut exports capital_slice_republic.json unchanged");
            var wide = m.Region("hub-capena");
            var back2 = LayerExport.Export(m.Cut(wide, wide.Year), wide, "roads", LayerExport.CapitalLayers);
            Check.That(MiniJson.Write(back2, true) == MiniJson.Write(original, true), "the wider Capena cut still carries the whole hub, nothing more of it");
        }

        [Area("plotfill")]
        static void Plots()
        {
            var m = Map();
            foreach (var id in new[] { "subura-slice", "subura", "hub-capena" })
            {
                var r = m.Region(id);
                var cut = m.Cut(r, id.StartsWith("hub") ? -58 : r.Year);
                foreach (int seed in new[] { 1, 2, 9 })
                {
                    var plots = PlotFill.Fill(cut, r, seed);
                    string tag = id + " seed " + seed;
                    if (id != "hub-capena") Check.That(plots.Count >= 12, tag + ": houses along the streets (" + plots.Count + ")");
                    var streets = new List<(string, Geo.Rect)>();
                    foreach (var s in cut.Streets)
                        for (int i = 0; i + 1 < s.Points; i++)
                            streets.Add((s.Id, Geo.Segment(s.Xz[2 * i], s.Xz[2 * i + 1], s.Xz[2 * i + 2], s.Xz[2 * i + 3], s.Width)));
                    var solid = cut.Things.Where(t => t.W > 0 && t.D > 0).ToList();
                    for (int i = 0; i < plots.Count; i++)
                    {
                        var p = plots[i];
                        var pr = new Geo.Rect(p.X, p.Z, p.W, p.D, p.Yaw);
                        Check.That(r.Contains(p.X, p.Z), tag + ": " + p.Id + " inside the region");
                        foreach (var (sid, sr) in streets) Check.That(!Geo.Overlap(pr, sr), tag + ": " + p.Id + " clear of " + sid);
                        foreach (var t in solid) Check.That(!Geo.Overlap(pr, new Geo.Rect(t.X, t.Z, t.W, t.D, t.Yaw)), tag + ": " + p.Id + " clear of " + t.Id);
                        for (int j = i + 1; j < plots.Count; j++)
                            Check.That(!Geo.Overlap(pr, new Geo.Rect(plots[j].X, plots[j].Z, plots[j].W, plots[j].D, plots[j].Yaw)), tag + ": " + p.Id + " clear of " + plots[j].Id);
                        if (p.District == "subura") Check.That(p.Storeys >= 4 && p.Storeys <= 6, tag + ": Subura insulae are 4-6 storeys");
                    }
                    var again = PlotFill.Fill(cut, r, seed);
                    Check.That(again.Count == plots.Count && again.Zip(plots, (a, b) => a.X == b.X && a.Z == b.Z).All(x => x), tag + ": same seed, same plots");
                }
            }
            string dump = Environment.GetEnvironmentVariable("SAECULA_MAP_DUMP");          // a folder: writes <region>.json (streets, things, plots of seed 1) for Tools~/map/plan.py
            if (!string.IsNullOrEmpty(dump))
                foreach (var id in new[] { "subura", "subura-slice", "hub-capena" })
                {
                    var r = m.Region(id); var cut = m.Cut(r, id.StartsWith("hub") ? r.Year : -58);
                    var plots = id.StartsWith("hub") ? new List<MapThing>() : PlotFill.Fill(cut, r, 1);
                    object T(MapThing t) => new Dictionary<string, object> { { "id", t.Id }, { "layer", t.Layer }, { "kind", t.Kind }, { "x", t.X }, { "z", t.Z }, { "yaw", t.Yaw }, { "w", t.W }, { "d", t.D } };
                    var o = new Dictionary<string, object>
                    {
                        { "bounds", new List<object> { r.MinX, r.MaxX, r.MinZ, r.MaxZ } },
                        { "streets", cut.Streets.Select(s => (object)new Dictionary<string, object> { { "id", s.Id }, { "width", s.Width }, { "xz", s.Xz.Cast<object>().ToList() } }).ToList() },
                        { "things", cut.Things.Select(T).ToList() },
                        { "plots", plots.Select(T).ToList() },
                    };
                    Directory.CreateDirectory(dump);
                    File.WriteAllText(Path.Combine(dump, id + ".json"), MiniJson.Write(o));
                }

            var slice = m.Cut("subura-slice");
            Check.That(slice.Things.Count(t => t.Kind == "popina") == 1, "the slice holds the popina");
            var pop = slice.Things.First(t => t.Kind == "popina");
            var sq = slice.Things.First(t => t.Kind == "square");
            Check.That(Math.Abs((pop.X - pop.W / 2) - (sq.X + sq.W / 2)) < 0.5, "the popina stands beside the crossroads square");
        }
    }
}
