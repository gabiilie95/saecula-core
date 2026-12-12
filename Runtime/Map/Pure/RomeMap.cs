// The shared map of Rome (docs/ROME_MAP.md): streets, plots, landmarks and the hub's own pieces, each with the years it stands,
// in one frame for both games. Engine-free: Unity code reads the TextAsset and calls Load; the plain-dotnet suite does the same.
//
// Frame: metres, x along the Forum's axis (the Capitoline to the west, the Velia to the east), z away from the Forum's south
// side toward the Subura, y up. The Forum area IS Ancient Empires' Republican hub frame (capital_slice_republic.json), so the
// hub's cut needs no transform. Between districts the distances are compressed (true street and building sizes, shorter gaps).
// Years: whole years, BC negative (63 BC = -63). A thing stands from `from` to `to`, both included.
using System;
using System.Collections.Generic;

namespace Saecula.Core.Map
{
    public sealed class MapStreet
    {
        public string Id, Name, District;
        public double Width = 5;
        public bool Paved = true;
        public bool Fill;                 // houses are laid along it by PlotFill
        public double[] Xz = Array.Empty<double>();   // x0, z0, x1, z1, ...
        public double[] Y;                // ground height at each point (null: 0 everywhere)
        public int From = MapYears.Ever, To = MapYears.Forever;
        public Dictionary<string, object> Src;      // the source record kept whole (the hub's road), for a lossless cut

        public int Points => Xz.Length / 2;
        public double HeightAt(int i) => Y != null && i < Y.Length ? Y[i] : 0;
    }

    /// <summary>Anything placed at a point: a plot (house, shop, popina), a landmark (temple, gate, fountain, square), or the hub's own
    /// layers (piece, post, prop, spot). Layer says which.</summary>
    // One period's look of a spot: from and to (years, BC negative, both kept), the model's name in the shared buildings package.
    public sealed class MapLook
    {
        public int From, To;
        public string Model;
    }

    public sealed class MapThing
    {
        public string Id, Layer, Kind, Name, District, Basis;
        public double X, Z, Yaw, W, D, H;
        public int Storeys;
        public int From = MapYears.Ever, To = MapYears.Forever;
        public Dictionary<string, object> Src;

        public bool StandsIn(int year) => From <= year && year <= To;
        // A dated monument's real years (the Forum: Documentation~/FORUM.md): built and gone, where `from` may be held later for a game that
        // does not read them yet. Without them, From and To.
        public int Built = MapYears.Ever, Gone = MapYears.Forever;
        public bool BuiltBy(int year) => Built <= year && year <= Gone;
        // The spot's looks by period (one model per period, the same plot): the model for `year`, or null (the game draws it its own way).
        public readonly List<MapLook> Looks = new List<MapLook>();
        public string LookAt(int year) { foreach (var l in Looks) if (l.From <= year && year <= l.To) return l.Model; return null; }
    }

    public sealed class MapRegion
    {
        public string Id, Name;
        public double MinX, MaxX, MinZ, MaxZ;
        public int Year;
        public Dictionary<string, object> Src;        // anything the game that owns the region keeps with it (the hub's start, title, era)
        // A region may be the union of several rectangles ("parts", each [minX, maxX, minZ, maxZ]; 0.29.0): the Forum and the Subura are walked as one
        // place, but the Velia and the Carinae between them on the bounding box are not built. Bounds are then the parts' bounding box. Empty: one rectangle.
        public readonly List<double[]> Parts = new List<double[]>();

        public bool InBox(double x, double z) => x >= MinX && x <= MaxX && z >= MinZ && z <= MaxZ;

        public bool Contains(double x, double z)
        {
            if (!InBox(x, z)) return false;
            if (Parts.Count == 0) return true;
            foreach (var p in Parts) if (x >= p[0] && x <= p[1] && z >= p[2] && z <= p[3]) return true;
            return false;
        }
    }

    public static class MapYears
    {
        public const int Ever = -10000, Forever = 10000;
    }

    public sealed class RomeMap
    {
        public string Frame;
        public readonly List<MapStreet> Streets = new List<MapStreet>();
        public readonly List<MapThing> Things = new List<MapThing>();
        public readonly List<MapRegion> Regions = new List<MapRegion>();

        public MapRegion Region(string id) => Regions.Find(r => r.Id == id);

        public static RomeMap Load(string json)
        {
            var root = MiniJson.Parse(json) as Dictionary<string, object> ?? throw new FormatException("RomeMap: the file is not an object");
            var m = new RomeMap { Frame = MiniJson.Text(root, "frame", "") };
            foreach (var o in MiniJson.List(root, "streets"))
            {
                var d = (Dictionary<string, object>)o;
                m.Streets.Add(new MapStreet
                {
                    Id = MiniJson.Text(d, "id"), Name = MiniJson.Text(d, "name"), District = MiniJson.Text(d, "district"),
                    Width = MiniJson.Num(d, "width", 5), Paved = !d.ContainsKey("paved") || MiniJson.Flag(d, "paved"), Fill = MiniJson.Flag(d, "fill"),
                    Xz = MiniJson.Nums(d, "xz"), Y = d.ContainsKey("y") ? MiniJson.Nums(d, "y") : null,
                    From = (int)MiniJson.Num(d, "from", MapYears.Ever), To = (int)MiniJson.Num(d, "to", MapYears.Forever),
                    Src = MiniJson.Obj(d, "src"),
                });
            }
            foreach (var o in MiniJson.List(root, "things"))
            {
                var d = (Dictionary<string, object>)o;
                var th = new MapThing
                {
                    Id = MiniJson.Text(d, "id"), Layer = MiniJson.Text(d, "layer", "landmark"), Kind = MiniJson.Text(d, "kind"), Name = MiniJson.Text(d, "name"),
                    District = MiniJson.Text(d, "district"), Basis = MiniJson.Text(d, "basis"),
                    X = MiniJson.Num(d, "x"), Z = MiniJson.Num(d, "z"), Yaw = MiniJson.Num(d, "yaw"), W = MiniJson.Num(d, "w"), D = MiniJson.Num(d, "d"), H = MiniJson.Num(d, "h"),
                    Storeys = (int)MiniJson.Num(d, "storeys"),
                    From = (int)MiniJson.Num(d, "from", MapYears.Ever), To = (int)MiniJson.Num(d, "to", MapYears.Forever),
                    Src = MiniJson.Obj(d, "src"),
                };
                th.Built = (int)MiniJson.Num(d, "built", th.From); th.Gone = (int)MiniJson.Num(d, "gone", th.To);
                foreach (var lo in MiniJson.List(d, "looks"))
                {
                    var ld = (Dictionary<string, object>)lo;
                    th.Looks.Add(new MapLook { From = (int)MiniJson.Num(ld, "from", MapYears.Ever), To = (int)MiniJson.Num(ld, "to", MapYears.Forever), Model = MiniJson.Text(ld, "model") });
                }
                m.Things.Add(th);
            }
            foreach (var o in MiniJson.List(root, "regions"))
            {
                var d = (Dictionary<string, object>)o;
                var b = MiniJson.Nums(d, "bounds");
                if (b.Length != 4) throw new FormatException("RomeMap: region " + MiniJson.Text(d, "id") + " needs bounds [minX, maxX, minZ, maxZ]");
                var r = new MapRegion { Id = MiniJson.Text(d, "id"), Name = MiniJson.Text(d, "name"), MinX = b[0], MaxX = b[1], MinZ = b[2], MaxZ = b[3], Year = (int)MiniJson.Num(d, "year"), Src = MiniJson.Obj(d, "src") };
                foreach (var po in MiniJson.List(d, "parts"))
                {
                    var pl = po as List<object>;
                    if (pl == null || pl.Count != 4) throw new FormatException("RomeMap: region " + r.Id + " has a part that is not [minX, maxX, minZ, maxZ]");
                    r.Parts.Add(new[] { Convert.ToDouble(pl[0]), Convert.ToDouble(pl[1]), Convert.ToDouble(pl[2]), Convert.ToDouble(pl[3]) });
                }
                m.Regions.Add(r);
            }
            return m;
        }

        /// <summary>The part of the map a game loads: things whose point lies in the region and that stand in `year`, and streets that
        /// stand in `year` with at least one point in the region (kept whole: a game clips what it draws).</summary>
        public RomeMap Cut(MapRegion r, int year)
        {
            var c = new RomeMap { Frame = Frame };
            c.Regions.Add(r);
            foreach (var s in Streets)
            {
                if (year < s.From || year > s.To) continue;
                for (int i = 0; i < s.Points; i++)
                    if (r.Contains(s.Xz[2 * i], s.Xz[2 * i + 1])) { c.Streets.Add(s); break; }
            }
            foreach (var t in Things)
                if (t.StandsIn(year) && r.Contains(t.X, t.Z)) c.Things.Add(t);
            return c;
        }

        public RomeMap Cut(string regionId, int? year = null)
        {
            var r = Region(regionId) ?? throw new ArgumentException("RomeMap: no region " + regionId);
            return Cut(r, year ?? r.Year);
        }

        /// <summary>Ground height at (x, z): the height of the nearest street, read along its segment. 0 with no streets.</summary>
        public double GroundAt(double x, double z)
        {
            double best = double.MaxValue, h = 0;
            foreach (var s in Streets)
                for (int i = 0; i + 1 < s.Points; i++)
                {
                    double ax = s.Xz[2 * i], az = s.Xz[2 * i + 1], bx = s.Xz[2 * i + 2], bz = s.Xz[2 * i + 3];
                    double t = Geo.Project(x, z, ax, az, bx, bz);
                    double px = ax + (bx - ax) * t, pz = az + (bz - az) * t;
                    double dd = (x - px) * (x - px) + (z - pz) * (z - pz);
                    if (dd < best) { best = dd; h = s.HeightAt(i) + (s.HeightAt(i + 1) - s.HeightAt(i)) * t; }
                }
            return h;
        }
    }

    /// <summary>Plan geometry on the ground (x, z).</summary>
    public static class Geo
    {
        /// <summary>Where along a-b (0..1) the point nearest to p lies.</summary>
        public static double Project(double px, double pz, double ax, double az, double bx, double bz)
        {
            double dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz;
            if (l2 < 1e-12) return 0;
            double t = ((px - ax) * dx + (pz - az) * dz) / l2;
            return t < 0 ? 0 : t > 1 ? 1 : t;
        }

        /// <summary>A rectangle on the plan: centre, half sizes along its own axes, and the angle of its local +z from world +z, in degrees,
        /// clockwise seen from above (Unity's yaw).</summary>
        public struct Rect
        {
            public double Cx, Cz, Hw, Hd, Yaw;
            public Rect(double cx, double cz, double w, double d, double yaw) { Cx = cx; Cz = cz; Hw = w / 2; Hd = d / 2; Yaw = yaw; }

            public void Axes(out double ux, out double uz, out double vx, out double vz)
            {
                double a = Yaw * Math.PI / 180;
                // local +x (width) and local +z (depth) in world terms, for a clockwise yaw
                ux = Math.Cos(a); uz = -Math.Sin(a);
                vx = Math.Sin(a); vz = Math.Cos(a);
            }
        }

        /// <summary>A street segment as a rectangle: centred between its ends, as long as the segment plus `extend` at each end, `width` wide.</summary>
        public static Rect Segment(double ax, double az, double bx, double bz, double width, double extend = 0)
        {
            double len = Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az));
            double yaw = Math.Atan2(bx - ax, bz - az) * 180 / Math.PI;
            return new Rect((ax + bx) / 2, (az + bz) / 2, width, len + 2 * extend, yaw);
        }

        /// <summary>True when the two rectangles overlap by more than `tol` (separating axis test).</summary>
        public static bool Overlap(in Rect a, in Rect b, double tol = 0.01)
        {
            a.Axes(out double aux, out double auz, out double avx, out double avz);
            b.Axes(out double bux, out double buz, out double bvx, out double bvz);
            double dx = b.Cx - a.Cx, dz = b.Cz - a.Cz;
            foreach (var (nx, nz) in new[] { (aux, auz), (avx, avz), (bux, buz), (bvx, bvz) })
            {
                double ra = a.Hw * Math.Abs(aux * nx + auz * nz) + a.Hd * Math.Abs(avx * nx + avz * nz);
                double rb = b.Hw * Math.Abs(bux * nx + buz * nz) + b.Hd * Math.Abs(bvx * nx + bvz * nz);
                if (Math.Abs(dx * nx + dz * nz) >= ra + rb - tol) return false;
            }
            return true;
        }
    }
}
