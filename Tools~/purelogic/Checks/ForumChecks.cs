using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Saecula.Core.Map;

namespace Saecula.PureChecks
{
    // The Forum of 58 BC in the shared map (0.29.0) and the regions made of parts.
    static class ForumChecks
    {
        static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, Environment.GetEnvironmentVariable("SAECULA_ROOT") ?? "."));
        static RomeMap Map() => RomeMap.Load(File.ReadAllText(Path.Combine(Root, "Runtime/Resources/SaeculaMap/rome_map.json")));

        static readonly string[] Monuments =
        {
            "forum-comitium", "forum-curia", "forum-rostra", "forum-carcer", "forum-concord", "forum-basilica-opimia", "forum-basilica-porcia", "forum-saturn",
            "forum-tabularium", "forum-janus", "forum-basilica-aemilia", "forum-cloacina", "forum-basilica-sempronia", "forum-castor", "forum-vesta",
            "forum-atrium-vestae", "forum-regia", "forum-domus-publica", "forum-fornix-fabianus", "forum-puteal", "forum-lacus-curtius", "forum-marsyas",
        };

        [Area("forum")]
        static void Forum58()
        {
            var m = Map();
            var r = m.Region("subura-forum");
            Check.That(r != null && r.Year == -58 && r.Parts.Count == 2, "region subura-forum: 58 BC, two parts");
            if (r == null) return;
            var cut = m.Cut(r, -58);
            foreach (var id in Monuments) Check.That(cut.Things.Any(t => t.Id == id), "58 BC shows " + id);
            Check.That(cut.Things.Any(t => t.Id == "compitum-square") && cut.Things.Any(t => t.Id == "milestone-labicana"), "the same region still holds the Subura's crossroads and the Esquiline fields");
            Check.That(cut.Streets.Any(s => s.Id == "forum-argiletum") && cut.Streets.Any(s => s.Id == "argiletum") && cut.Streets.Any(s => s.Id == "clivus-suburanus"), "the Argiletum runs from the Forum to the Clivus");
            var lower = m.Streets.First(s => s.Id == "forum-argiletum"); var upper = m.Streets.First(s => s.Id == "argiletum");
            Check.That(Math.Abs(lower.Xz[lower.Xz.Length - 2] - upper.Xz[0]) < 1e-9 && Math.Abs(lower.Xz[lower.Xz.Length - 1] - upper.Xz[1]) < 1e-9, "the Forum's Argiletum ends where the Subura's begins");

            // The hub's year shows none of the dated Forum (Ancient Empires' hub moves onto it in its own stage), and no hub record shows in 58 BC.
            var hub = m.Cut("hub-republic");
            Check.That(!hub.Things.Any(t => t.Id.StartsWith("forum-")) && !hub.Streets.Any(s => s.Id.StartsWith("forum-")), "210 BC: the dated Forum is not drawn over the hub");
            Check.That(!cut.Things.Any(t => t.Src != null) && !cut.Streets.Any(s => s.Src != null), "58 BC: none of the hub's own records");

            // Years that matter in 58 BC and after.
            Check.That(!m.Cut(r, -50).Things.Any(t => t.Id == "forum-curia" || t.Id == "forum-basilica-porcia"), "the Curia and the Basilica Porcia burn in 52 BC");
            Check.That(!m.Cut(r, -54).Things.Any(t => t.Id == "forum-basilica-sempronia"), "Caesar's Basilica Julia replaces the Sempronia from 54 BC");
            Check.That(m.Cut(r, -60).Things.Any(t => t.Id == "forum-tabularium") && !m.Cut(r, -80).Things.Any(t => t.Id == "forum-tabularium"), "the Tabularium stands from 78 BC");

            // Every monument stands on its own ground: inside the region, on none of the others and on no street (the square under them all excepted).
            var mons = cut.Things.Where(t => t.Id.StartsWith("forum-") && t.Kind != "square").ToList();
            foreach (var t in mons)
            {
                var a = new Geo.Rect(t.X, t.Z, t.W, t.D, t.Yaw);
                a.Axes(out double ux, out double uz, out double vx, out double vz);
                bool inside = true;
                foreach (var (sx, sz) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }) inside &= r.Contains(t.X + ux * a.Hw * sx + vx * a.Hd * sz, t.Z + uz * a.Hw * sx + vz * a.Hd * sz);
                Check.That(inside, t.Id + " inside the region");
                foreach (var o in mons) if (string.CompareOrdinal(o.Id, t.Id) > 0) Check.That(!Geo.Overlap(a, new Geo.Rect(o.X, o.Z, o.W, o.D, o.Yaw), 0.05), t.Id + " clear of " + o.Id);
                if (t.Kind == "arch") continue;          // (the Fabian arch spans the Via Sacra)
                foreach (var s in cut.Streets.Where(s => s.Id.StartsWith("forum-")))
                    for (int i = 0; i + 1 < s.Points; i++)
                        Check.That(!Geo.Overlap(a, Geo.Segment(s.Xz[2 * i], s.Xz[2 * i + 1], s.Xz[2 * i + 2], s.Xz[2 * i + 3], s.Width), 0.05), t.Id + " clear of " + s.Id + " " + i);
                Check.That(t.Basis != null && (t.Basis.Contains("ATTESTED") || t.Basis.Contains("ASSUMED")), t.Id + " says what is attested");
            }
            var arch = cut.Things.First(t => t.Id == "forum-fornix-fabianus");
            var sacra = m.Streets.First(s => s.Id == "forum-via-sacra");
            Check.That(Geo.Overlap(new Geo.Rect(arch.X, arch.Z, arch.W, arch.D, arch.Yaw), Geo.Segment(sacra.Xz[2], sacra.Xz[3], sacra.Xz[4], sacra.Xz[5], sacra.Width)), "the Fabian arch stands over the Via Sacra");

            // Houses PlotFill lays along the Argiletum stay off the Forum's buildings.
            var plots = PlotFill.Fill(cut, r, 1);
            Check.That(plots.Any(p => p.Name.Contains("Argiletum")), "houses line the Argiletum");
            foreach (var p in plots.Where(p => p.Z < 232))
                foreach (var t in mons) Check.That(!Geo.Overlap(new Geo.Rect(p.X, p.Z, p.W, p.D, p.Yaw), new Geo.Rect(t.X, t.Z, t.W, t.D, t.Yaw)), p.Id + " clear of " + t.Id);
        }

        // Each spot's looks by period (one layout, the model of its time: Gabriel 2026-12-12): they run from built to gone with no gap and no overlap,
        // and the years each game asks for get the model of their time.
        [Area("forum")]
        static void Looks()
        {
            var m = Map();
            var looked = m.Things.Where(t => t.Looks.Count > 0).ToList();
            Check.That(looked.Count >= 8, "at least 8 Forum spots have looks (" + looked.Count + ")");
            foreach (var t in looked)
            {
                Check.That(t.Looks[0].From == t.Built && t.Looks[t.Looks.Count - 1].To == t.Gone, t.Id + ": its looks run from built " + t.Built + " to gone " + t.Gone);
                for (int i = 0; i + 1 < t.Looks.Count; i++) Check.That(t.Looks[i + 1].From == t.Looks[i].To + 1, t.Id + ": look " + (i + 1) + " follows look " + i + " with no gap or overlap");
                foreach (var l in t.Looks) Check.That(!string.IsNullOrEmpty(l.Model) && l.Model.StartsWith("Roman"), t.Id + ": a look names a model (" + l.Model + ")");
                Check.That(t.LookAt(t.Built - 1) == null && t.LookAt(t.Gone + 1) == null, t.Id + ": no look before it was built or after it was gone");
            }
            string At(string id, int y) => m.Things.First(t => t.Id == id).LookAt(y);
            Check.That(At("forum-vesta", -550) == "RomanAedesVestaeHut" && At("forum-vesta", -210) == "RomanAedesVestae", "Vesta: a thatched hut in the Founding years, the round temple in 210 BC");
            Check.That(At("forum-castor", -210) == "RomanTempleCastorArchaic" && At("forum-castor", -58) == "RomanTempleCastor", "Castor: the archaic temple in 210 BC, Metellus's in 58 BC");
            Check.That(At("forum-concord", -210) == "RomanTempleConcordCamillan" && At("forum-concord", -58) == "RomanTempleConcord", "Concord: Camillus's in 210 BC, Opimius's in 58 BC");
            Check.That(At("forum-comitium", -210) == "RomanComitiumEarly" && At("forum-comitium", -58) == "RomanComitium", "the Comitium: the open floor in 210 BC, the round steps in 58 BC");
            Check.That(At("forum-regia", -210) == "RomanRegiaArchaic" && At("forum-regia", -58) == "RomanRegia", "the Regia: before the fire of 148 BC, after it");
            Check.That(At("forum-rostra", -400) == null && At("forum-rostra", -338) == "RomanRostraVetera", "the Rostra: none before the prows of Antium (338 BC)");
            var c = m.Things.First(t => t.Id == "forum-curia");
            Check.That(c.Built == -600 && c.Gone == -53 && c.BuiltBy(-210) && c.BuiltBy(-58) && !c.BuiltBy(-50), "the Curia's real years: built and gone read, BuiltBy");
            var sq = m.Things.First(t => t.Id == "compitum-square");
            Check.That(sq.Built == sq.From && sq.Gone == sq.To && sq.Looks.Count == 0, "a thing without built/gone/looks: Built = From, Gone = To, no looks");
        }

        [Area("regionoutline")]
        static void Outline()
        {
            var one = new MapRegion { MinX = 0, MaxX = 10, MinZ = 0, MaxZ = 5 };
            var e1 = RegionOutline.Edges(one);
            Check.That(e1.Count == 4 && Math.Abs(e1.Sum(e => e.Length) - 30) < 1e-9, "one rectangle: four sides, 30 m");

            var two = new MapRegion { MinX = 0, MaxX = 30, MinZ = 0, MaxZ = 20 };
            two.Parts.Add(new double[] { 0, 10, 0, 10 }); two.Parts.Add(new double[] { 0, 30, 10, 20 });
            Check.That(two.Contains(5, 5) && two.Contains(25, 15) && !two.Contains(25, 5), "parts: inside either, not in the box's empty corner");
            var e2 = RegionOutline.Edges(two);
            Check.That(Math.Abs(e2.Sum(e => e.Length) - 100) < 1e-9, "an L of two parts: 100 m of edge (the seam is not an edge)");
            Check.That(!e2.Any(e => e.Az == 10 && e.Bz == 10 && e.Ax < 10 - 1e-9), "no wall on the seam");
            Check.That(e2.Any(e => e.Az == 10 && e.Bz == 10 && Math.Abs(e.Ax - 10) < 1e-9 && Math.Abs(e.Bx - 30) < 1e-9 && e.Nz == -1), "the inner corner's step faces out (-z)");
            foreach (var e in e2)
            {
                double mx = (e.Ax + e.Bx) / 2, mz = (e.Az + e.Bz) / 2;
                Check.That(two.Contains(mx - e.Nx * 0.1, mz - e.Nz * 0.1) && !two.Contains(mx + e.Nx * 0.1, mz + e.Nz * 0.1), "an edge has the region inside and nothing outside");
            }

            var r = Map().Region("subura-forum");
            var e3 = RegionOutline.Edges(r);
            Check.That(!e3.Any(e => e.Az == 232 && e.Bz == 232 && e.Bx <= 140 + 1e-9), "Forum and Subura: no wall where the Argiletum climbs out");
            foreach (var e in e3)
            {
                double mx = (e.Ax + e.Bx) / 2, mz = (e.Az + e.Bz) / 2;
                Check.That(r.Contains(mx - e.Nx * 0.1, mz - e.Nz * 0.1) && !r.Contains(mx + e.Nx * 0.1, mz + e.Nz * 0.1), "subura-forum edge at " + mx + "," + mz + " faces out");
            }
        }
    }
}
