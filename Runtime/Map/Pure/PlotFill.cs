// Lays houses along the map's `fill` streets: plots front the street with their door toward it, never cover a street, a landmark,
// an authored plot or each other, and stay inside the region. Deterministic for a seed. The Subura gets tall insulae; other districts
// lower houses. The result is a list of MapThing plots (layer "plot", kind "insula" or "house"); nothing in the map is changed.
using System;
using System.Collections.Generic;

namespace Saecula.Core.Map
{
    public sealed class PlotRules
    {
        public double MinFrontage = 12, MaxFrontage = 28;
        public double[] Depths = { 18, 14, 10 };
        public double Gap = 0.3;              // from the street's edge to the house front
        public double Step = 2;               // how far to slide on when a plot does not fit
        public double GroundStorey = 4.0, UpperStorey = 3.2;

        public int StoreysFor(string district, Random rng) =>
            district == "subura" ? 4 + rng.Next(3) : 2 + rng.Next(2);       // Subura insulae 4-6 storeys; elsewhere 2-3
    }

    public static class PlotFill
    {
        public static List<MapThing> Fill(RomeMap cut, MapRegion region, int seed, PlotRules rules = null)
        {
            rules = rules ?? new PlotRules();
            var rng = new Random(seed);
            var blockers = new List<Geo.Rect>();
            foreach (var s in cut.Streets)
                for (int i = 0; i + 1 < s.Points; i++)
                    blockers.Add(Geo.Segment(s.Xz[2 * i], s.Xz[2 * i + 1], s.Xz[2 * i + 2], s.Xz[2 * i + 3], s.Width, s.Width / 2));
            foreach (var t in cut.Things)
                if (t.W > 0 && t.D > 0) blockers.Add(new Geo.Rect(t.X, t.Z, t.W, t.D, t.Yaw));

            var plots = new List<MapThing>();
            int n = 0;
            foreach (var s in cut.Streets)
            {
                if (!s.Fill) continue;
                for (int i = 0; i + 1 < s.Points; i++)
                {
                    double ax = s.Xz[2 * i], az = s.Xz[2 * i + 1], bx = s.Xz[2 * i + 2], bz = s.Xz[2 * i + 3];
                    double len = Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
                    if (len < rules.MinFrontage) continue;
                    double dx = (bx - ax) / len, dz = (bz - az) / len;
                    foreach (int side in new[] { 1, -1 })
                    {
                        double nx = side * dz, nz = side * -dx;          // side 1: right of travel, -1: left
                        double yaw = Math.Atan2(-nx, -nz) * 180 / Math.PI; // the door faces back to the street
                        double along = 0;
                        while (len - along >= rules.MinFrontage)
                        {
                            double w = rules.MinFrontage + rng.NextDouble() * (rules.MaxFrontage - rules.MinFrontage);
                            if (w > len - along) w = len - along;
                            bool placed = false;
                            foreach (double depth in rules.Depths)
                            {
                                for (double tryW = w; tryW >= rules.MinFrontage - 1e-9 && !placed; tryW -= 4)
                                {
                                    double mid = along + tryW / 2;
                                    double off = s.Width / 2 + rules.Gap + depth / 2;
                                    double cx = ax + dx * mid + nx * off, cz = az + dz * mid + nz * off;
                                    var r = new Geo.Rect(cx, cz, tryW - 0.4, depth, yaw);
                                    if (!Inside(region, r) || Hits(r, blockers)) continue;
                                    blockers.Add(r);
                                    int storeys = rules.StoreysFor(s.District, rng);
                                    plots.Add(new MapThing
                                    {
                                        Id = "plot-" + s.Id + "-" + (n++), Layer = "plot", Kind = s.District == "subura" ? "insula" : "house",
                                        Name = (s.District == "subura" ? "Insula on the " : "House on the ") + (s.Name ?? s.Id), District = s.District,
                                        X = cx, Z = cz, Yaw = yaw, W = tryW - 0.4, D = depth,
                                        Storeys = storeys, H = rules.GroundStorey + rules.UpperStorey * (storeys - 1),
                                        From = s.From, To = s.To, Basis = "generated (PlotFill)",
                                    });
                                    along += tryW;
                                    placed = true;
                                }
                                if (placed) break;
                            }
                            if (!placed) along += rules.Step;
                        }
                    }
                }
            }
            return plots;
        }

        static bool Inside(MapRegion region, in Geo.Rect r)
        {
            r.Axes(out double ux, out double uz, out double vx, out double vz);
            foreach (var (a, b) in new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) })
            {
                double x = r.Cx + ux * r.Hw * a + vx * r.Hd * b, z = r.Cz + uz * r.Hw * a + vz * r.Hd * b;
                if (!region.Contains(x, z)) return false;
            }
            return true;
        }

        static bool Hits(in Geo.Rect r, List<Geo.Rect> blockers)
        {
            foreach (var b in blockers) if (Geo.Overlap(r, b)) return true;
            return false;
        }
    }
}
