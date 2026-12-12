// The shared map painted as a picture (Saecula Core 0.26.0): a region's cut of the Rome map (streets, buildings, open ground, and any extra plots a game lays, PlotFill) drawn into RGBA bytes,
// for a minimap or a big map in either game (Runtime/UI MapPanel shows it). Engine-free: the plain-dotnet suite paints and reads it (area mapraster). Rows go from the region's south (min z) up, as
// Texture2D.LoadRawTextureData wants them; a pixel's centre is MinX + (i + 0.5) * Metres, MinZ + (j + 0.5) * Metres. The region keeps its shape: the picture is `px` wide and as tall as the region's depth.
using System;
using System.Collections.Generic;

namespace Saecula.Core.Map
{
    public sealed class MapPicture
    {
        public int Width, Height;
        public double MinX, MinZ, Metres;          // metres per pixel
        public byte[] Rgba;                        // Width * Height * 4, row 0 = min z

        // The pixel (fractions, from the picture's lower left) a world point falls on; Inside: on the picture.
        public void ToPixel(double x, double z, out double u, out double v) { u = (x - MinX) / Metres; v = (z - MinZ) / Metres; }
        public bool Inside(double x, double z) { ToPixel(x, z, out double u, out double v); return u >= 0 && v >= 0 && u < Width && v < Height; }
        public uint At(int i, int j) { int k = (j * Width + i) * 4; return (uint)(Rgba[k] << 24 | Rgba[k + 1] << 16 | Rgba[k + 2] << 8 | Rgba[k + 3]); }
    }

    public static class MapRaster
    {
        // Colours, 0xRRGGBBAA: a plain, warm parchment palette (the compass and the map share the game's UI theme on top).
        public static uint Ground = 0xB9A98AFF, Paved = 0xE4D9C0FF, Earth = 0xC9B48EFF, Building = 0x9C5B43FF, Sacred = 0xD8CFB8FF, Green = 0x8D9A63FF, Water = 0x5E7F8EFF, Dark = 0x6E6150FF, Edge = 0x4A3B2EFF;

        // What a thing is drawn as (null: not drawn; the small props, people, spots and posts are marks, not ground).
        public static uint? Fill(MapThing t)
        {
            if (t == null || t.W <= 0 || t.D <= 0) return null;
            string layer = t.Layer ?? "", kind = t.Kind ?? "";
            if (layer == "prop" || layer == "spot" || layer == "post" || kind == "person") return null;
            switch (kind)
            {
                case "field": case "campus": case "grove": case "graveyard": case "garden": return Green;
                case "square": case "comitium": case "plinth": case "podium": case "run": return Paved;
                case "fossa": case "pit": return Dark;
                case "agger": return Earth;
                case "temple": case "tholos": case "shrine": case "altar-tomb": return Sacred;
                case "lacus": case "fountain": case "basin": return Water;
                default: return Building;
            }
        }

        // Paints `cut` in `region`, `px` pixels wide (at least 8). `extra`: more things laid by the game (PlotFill's houses), may be null.
        public static MapPicture Paint(RomeMap cut, MapRegion region, int px, IEnumerable<MapThing> extra = null)
        {
            px = Math.Max(8, px);
            double w = Math.Max(1, region.MaxX - region.MinX), d = Math.Max(1, region.MaxZ - region.MinZ);
            var pic = new MapPicture { Width = px, Metres = w / px, MinX = region.MinX, MinZ = region.MinZ };
            pic.Height = Math.Max(1, (int)Math.Round(d / pic.Metres));
            pic.Rgba = new byte[pic.Width * pic.Height * 4];
            for (int k = 0; k < pic.Width * pic.Height; k++) Put(pic.Rgba, k, Ground);

            // open ground and squares first, buildings over them, streets last (a street runs through a gate's arch)
            var things = new List<MapThing>(cut.Things);
            if (extra != null) things.AddRange(extra);
            for (int pass = 0; pass < 2; pass++)
                foreach (var t in things)
                {
                    var c = Fill(t); if (c == null) continue;
                    bool open = c == Green || c == Paved || c == Dark || c == Earth || c == Water;
                    if (open != (pass == 0)) continue;
                    Rect(pic, new Geo.Rect(t.X, t.Z, t.W, t.D, t.Yaw), c.Value, pass == 1 ? Edge : (uint?)null);
                }
            foreach (var s in cut.Streets)
                for (int i = 0; i + 1 < s.Points; i++)
                    Rect(pic, Geo.Segment(s.Xz[2 * i], s.Xz[2 * i + 1], s.Xz[2 * i + 2], s.Xz[2 * i + 3], Math.Max(s.Width, 2 * pic.Metres), s.Width / 2), s.Paved ? Paved : Earth, null);
            return pic;
        }

        // Fills an oriented rectangle (pixel centres inside it), with an outline of one pixel when `edge` is given (a building's wall line).
        public static void Rect(MapPicture pic, in Geo.Rect r, uint fill, uint? edge)
        {
            r.Axes(out double ux, out double uz, out double vx, out double vz);
            double ex = Math.Abs(ux) * r.Hw + Math.Abs(vx) * r.Hd, ez = Math.Abs(uz) * r.Hw + Math.Abs(vz) * r.Hd;
            int i0 = Math.Max(0, (int)Math.Floor((r.Cx - ex - pic.MinX) / pic.Metres)), i1 = Math.Min(pic.Width - 1, (int)Math.Ceiling((r.Cx + ex - pic.MinX) / pic.Metres));
            int j0 = Math.Max(0, (int)Math.Floor((r.Cz - ez - pic.MinZ) / pic.Metres)), j1 = Math.Min(pic.Height - 1, (int)Math.Ceiling((r.Cz + ez - pic.MinZ) / pic.Metres));
            double rim = pic.Metres;
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    double x = pic.MinX + (i + 0.5) * pic.Metres - r.Cx, z = pic.MinZ + (j + 0.5) * pic.Metres - r.Cz;
                    double a = Math.Abs(x * ux + z * uz), b = Math.Abs(x * vx + z * vz);
                    if (a > r.Hw || b > r.Hd) continue;
                    bool onEdge = edge.HasValue && r.Hw > 2 * rim && r.Hd > 2 * rim && (a > r.Hw - rim || b > r.Hd - rim);
                    Put(pic.Rgba, j * pic.Width + i, onEdge ? edge.Value : fill);
                }
        }

        static void Put(byte[] rgba, int k, uint c) { k *= 4; rgba[k] = (byte)(c >> 24); rgba[k + 1] = (byte)(c >> 16); rgba[k + 2] = (byte)(c >> 8); rgba[k + 3] = (byte)c; }
    }
}

namespace Saecula.Core.Map
{
    // The part of a map picture a panel shows (Saecula Core 0.26.0): the minimap's square of `span` metres around the walker, kept on the picture where it can be, or the whole picture for the big map.
    // Panel units: x right, y down, from the panel's upper left (UI Toolkit); world: x east along the frame, z up the panel.
    public struct MapWindow
    {
        public double X0, Z0, W, D;          // the world rectangle shown

        public static MapWindow Around(MapPicture pic, double cx, double cz, double span)
        {
            double pw = pic.Width * pic.Metres, pd = pic.Height * pic.Metres;
            double w = Math.Min(span, pw), d = Math.Min(span, pd);
            double x0 = Math.Max(pic.MinX, Math.Min(pic.MinX + pw - w, cx - w / 2)), z0 = Math.Max(pic.MinZ, Math.Min(pic.MinZ + pd - d, cz - d / 2));
            return new MapWindow { X0 = x0, Z0 = z0, W = w, D = d };
        }

        public static MapWindow Whole(MapPicture pic) => new MapWindow { X0 = pic.MinX, Z0 = pic.MinZ, W = pic.Width * pic.Metres, D = pic.Height * pic.Metres };

        public void ToPanel(double x, double z, double panelW, double panelH, out double px, out double py) { px = (x - X0) / W * panelW; py = panelH - (z - Z0) / D * panelH; }

        // The window as texture coordinates (0..1 from the picture's lower left): x, y, width, height.
        public void Uv(MapPicture pic, out double u, out double v, out double uw, out double vh)
        {
            double pw = pic.Width * pic.Metres, pd = pic.Height * pic.Metres;
            u = (X0 - pic.MinX) / pw; v = (Z0 - pic.MinZ) / pd; uw = W / pw; vh = D / pd;
        }
    }
}
