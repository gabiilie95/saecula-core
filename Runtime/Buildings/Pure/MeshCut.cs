// Cuts boxes out of a triangle mesh's surface, without the engine: each triangle is split by a box's six planes and what lies inside
// is dropped, so a painted door on a closed wall becomes a real opening. Positions, normals and the first uv are carried along the
// cut edges. The same sums as Ancient Empires' doorway cut (its ModelledArt.Rooms.cs, CutBoxes), on plain arrays.
using System.Collections.Generic;

namespace Saecula.Core.Buildings
{
    public static class MeshCut
    {
        public struct Vert { public float Px, Py, Pz, Nx, Ny, Nz, U, V; }

        public sealed class Soup
        {
            public readonly List<Vert> Verts = new List<Vert>();
            public readonly List<int> Tris = new List<int>();
        }

        static float Axis(in Vert v, int axis) => axis == 0 ? v.Px : axis == 1 ? v.Py : v.Pz;

        static Vert Lerp(in Vert a, in Vert b, float t) => new Vert
        {
            Px = a.Px + (b.Px - a.Px) * t, Py = a.Py + (b.Py - a.Py) * t, Pz = a.Pz + (b.Pz - a.Pz) * t,
            Nx = a.Nx + (b.Nx - a.Nx) * t, Ny = a.Ny + (b.Ny - a.Ny) * t, Nz = a.Nz + (b.Nz - a.Nz) * t,
            U = a.U + (b.U - a.U) * t, V = a.V + (b.V - a.V) * t,
        };

        /// <summary>Splits a convex polygon by the plane `axis = at`: `low` takes the part under it, `high` the part over it.</summary>
        public static void Split(List<Vert> poly, int axis, float at, List<Vert> low, List<Vert> high)
        {
            low.Clear(); high.Clear();
            int n = poly.Count;
            for (int i = 0; i < n; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % n];
                float da = Axis(a, axis) - at, db = Axis(b, axis) - at;
                if (da <= 0) low.Add(a);
                if (da >= 0) high.Add(a);
                if ((da < 0 && db > 0) || (da > 0 && db < 0))
                {
                    var m = Lerp(a, b, da / (da - db));
                    low.Add(m); high.Add(m);
                }
            }
        }

        /// <summary>The mesh without what lies inside any of the boxes.</summary>
        public static Soup Cut(IList<Vert> verts, IList<int> tris, IList<BBox> boxes)
        {
            var outp = new Soup();
            var work = new List<List<Vert>>(); var next = new List<List<Vert>>();
            var low = new List<Vert>(8); var high = new List<Vert>(8);
            for (int i = 0; i + 2 < tris.Count; i += 3)
            {
                var a = verts[tris[i]]; var b = verts[tris[i + 1]]; var c = verts[tris[i + 2]];
                bool near = false;
                foreach (var box in boxes)
                {
                    bool apart = false;
                    for (int ax = 0; ax < 3 && !apart; ax++)
                    {
                        float lo = ax == 0 ? box.MinX : ax == 1 ? box.MinY : box.MinZ, hi = ax == 0 ? box.MaxX : ax == 1 ? box.MaxY : box.MaxZ;
                        float pa = Axis(a, ax), pb = Axis(b, ax), pc = Axis(c, ax);
                        if ((pa <= lo && pb <= lo && pc <= lo) || (pa >= hi && pb >= hi && pc >= hi)) apart = true;
                    }
                    if (!apart) { near = true; break; }
                }
                if (!near) { Emit(outp, a, b, c); continue; }
                work.Clear(); work.Add(new List<Vert> { a, b, c });
                foreach (var box in boxes)
                {
                    next.Clear();
                    foreach (var pl in work)
                    {
                        var cur = new List<Vert>(pl);
                        for (int ax = 0; ax < 3 && cur.Count >= 3; ax++)
                        {
                            float lo = ax == 0 ? box.MinX : ax == 1 ? box.MinY : box.MinZ, hi = ax == 0 ? box.MaxX : ax == 1 ? box.MaxY : box.MaxZ;
                            Split(cur, ax, lo, low, high);                      // under the box's low face: kept
                            if (Area(low) > 1e-9f) next.Add(new List<Vert>(low));
                            cur.Clear(); cur.AddRange(high);
                            if (cur.Count < 3) break;
                            Split(cur, ax, hi, low, high);                      // over its high face: kept
                            if (Area(high) > 1e-9f) next.Add(new List<Vert>(high));
                            cur.Clear(); cur.AddRange(low);                     // what is left lies between the two planes
                        }
                        // (the remainder is inside the box: the opening)
                    }
                    work.Clear(); work.AddRange(next);
                }
                foreach (var pl in work) for (int k = 1; k + 1 < pl.Count; k++) Emit(outp, pl[0], pl[k], pl[k + 1]);
            }
            return outp;
        }

        static void Emit(Soup s, in Vert a, in Vert b, in Vert c)
        {
            int n = s.Verts.Count;
            s.Verts.Add(a); s.Verts.Add(b); s.Verts.Add(c);
            s.Tris.Add(n); s.Tris.Add(n + 1); s.Tris.Add(n + 2);
        }

        /// <summary>A polygon's area (a fan from its first corner).</summary>
        public static float Area(List<Vert> p)
        {
            double sum = 0;
            for (int k = 1; k + 1 < p.Count; k++)
            {
                double ax = p[k].Px - p[0].Px, ay = p[k].Py - p[0].Py, az = p[k].Pz - p[0].Pz;
                double bx = p[k + 1].Px - p[0].Px, by = p[k + 1].Py - p[0].Py, bz = p[k + 1].Pz - p[0].Pz;
                double cx = ay * bz - az * by, cy = az * bx - ax * bz, cz = ax * by - ay * bx;
                sum += System.Math.Sqrt(cx * cx + cy * cy + cz * cz) * 0.5;
            }
            return (float)sum;
        }

        public static float Area(Soup s)
        {
            float sum = 0; var tri = new List<Vert>(3);
            for (int i = 0; i + 2 < s.Tris.Count; i += 3) { tri.Clear(); tri.Add(s.Verts[s.Tris[i]]); tri.Add(s.Verts[s.Tris[i + 1]]); tri.Add(s.Verts[s.Tris[i + 2]]); sum += Area(tri); }
            return sum;
        }
    }
}
