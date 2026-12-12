// The edge of a region as straight pieces (0.29.0): where a game puts the walls that keep the player on built ground. A region of one
// rectangle has four; a region of parts (MapRegion.Parts) has the outer edges of their union only, never the seam where two parts meet.
// Subura fences its walked map with them (the Forum and the Subura are one place since 2026-12-12); Ancient Empires' hub can fence the
// Forum the same way. Engine-free; the pure suite checks it (area 'regionoutline').
using System;
using System.Collections.Generic;

namespace Saecula.Core.Map
{
    public readonly struct EdgePiece
    {
        public readonly double Ax, Az, Bx, Bz;      // the ends
        public readonly double Nx, Nz;              // the outward normal (one of the four axes)
        public EdgePiece(double ax, double az, double bx, double bz, double nx, double nz) { Ax = ax; Az = az; Bx = bx; Bz = bz; Nx = nx; Nz = nz; }
        public double Length => Math.Abs(Bx - Ax) + Math.Abs(Bz - Az);
    }

    public static class RegionOutline
    {
        public static List<EdgePiece> Edges(MapRegion r)
        {
            var parts = r.Parts.Count > 0 ? r.Parts : new List<double[]> { new[] { r.MinX, r.MaxX, r.MinZ, r.MaxZ } };
            var list = new List<EdgePiece>();
            for (int i = 0; i < parts.Count; i++)
            {
                var p = parts[i];
                // the four sides: along x at z = minZ (outward -z) and maxZ (+z); along z at x = minX (-x) and maxX (+x)
                Side(parts, i, true, p[2], p[0], p[1], 0, -1, list);
                Side(parts, i, true, p[3], p[0], p[1], 0, 1, list);
                Side(parts, i, false, p[0], p[2], p[3], -1, 0, list);
                Side(parts, i, false, p[1], p[2], p[3], 1, 0, list);
            }
            return list;
        }

        // One side of part i, from a to b along its axis at `at` across it: the stretches where the ground just outside belongs to no other part.
        static void Side(List<double[]> parts, int i, bool alongX, double at, double a, double b, double nx, double nz, List<EdgePiece> into)
        {
            var free = new List<(double, double)> { (a, b) };
            for (int k = 0; k < parts.Count && free.Count > 0; k++)
            {
                if (k == i) continue;
                var q = parts[k];
                // the other part covers the outside of this side where it reaches across `at` toward the outward normal
                double lo, hi; bool covers;
                if (alongX) { covers = nz > 0 ? q[2] <= at && q[3] > at : q[2] < at && q[3] >= at; lo = q[0]; hi = q[1]; }
                else { covers = nx > 0 ? q[0] <= at && q[1] > at : q[0] < at && q[1] >= at; lo = q[2]; hi = q[3]; }
                if (!covers) continue;
                var next = new List<(double, double)>();
                foreach (var (f0, f1) in free)
                {
                    if (hi <= f0 || lo >= f1) { next.Add((f0, f1)); continue; }
                    if (lo > f0) next.Add((f0, lo));
                    if (hi < f1) next.Add((hi, f1));
                }
                free = next;
            }
            foreach (var (f0, f1) in free)
            {
                if (f1 - f0 < 1e-6) continue;
                into.Add(alongX ? new EdgePiece(f0, at, f1, at, nx, nz) : new EdgePiece(at, f0, at, f1, nx, nz));
            }
        }
    }
}
