using Saecula.Core.Map;

namespace Saecula.PureChecks
{
    // Runtime/Map/Pure/MapRaster (0.26.0): the shared map painted as a picture for the minimap and the big map.
    static class MapRasterChecks
    {
        [Area("mapraster")]
        static void Run()
        {
            var map = new RomeMap();
            var region = new MapRegion { Id = "t", MinX = 0, MaxX = 100, MinZ = 0, MaxZ = 50 };
            map.Streets.Add(new MapStreet { Id = "s", Width = 6, Paved = true, Xz = new double[] { 0, 25, 100, 25 } });
            map.Things.Add(new MapThing { Id = "h", Layer = "piece", Kind = "building", X = 20, Z = 40, W = 16, D = 10, Yaw = 0 });
            map.Things.Add(new MapThing { Id = "f", Layer = "landmark", Kind = "field", X = 80, Z = 8, W = 30, D = 12, Yaw = 0 });
            map.Things.Add(new MapThing { Id = "p", Layer = "prop", Kind = "lamp", X = 60, Z = 40, W = 1, D = 1 });
            var pic = MapRaster.Paint(map, region, 100);
            Check.That(pic.Width == 100 && pic.Height == 50 && pic.Rgba.Length == 100 * 50 * 4 && pic.Metres == 1.0, $"a 100 x 50 m region at 100 px is 100 x 50 px, a metre a pixel ({pic.Width} x {pic.Height})");
            uint At(double x, double z) { pic.ToPixel(x, z, out double u, out double v); return pic.At((int)u, (int)v); }
            Check.That(At(50, 25) == MapRaster.Paved && At(50, 27.5) == MapRaster.Paved && At(50, 29) == MapRaster.Ground, "the street is its width, paved, row 0 at the south");
            Check.That(At(20, 40) == MapRaster.Building && At(12.5, 40) == MapRaster.Edge, "a building is filled with a wall line");
            Check.That(At(80, 8) == MapRaster.Green, "a field is green");
            Check.That(At(60, 40) == MapRaster.Ground && MapRaster.Fill(map.Things[2]) == null, "a lamp is a mark, not ground");
            Check.That(pic.Inside(99, 49) && !pic.Inside(101, 10) && !pic.Inside(10, -1), "inside and outside the picture");

            var turned = new RomeMap(); turned.Things.Add(new MapThing { Id = "r", Layer = "piece", Kind = "building", X = 50, Z = 25, W = 40, D = 4, Yaw = 90 });
            var tp = MapRaster.Paint(turned, region, 100);
            uint T(double x, double z) { tp.ToPixel(x, z, out double u, out double v); return tp.At((int)u, (int)v); }
            Check.That(T(50, 40) == MapRaster.Building && T(65, 25) == MapRaster.Ground, "a building turned a quarter lies along z");

            var big = MapRaster.Paint(map, region, 400);
            Check.That(big.Width == 400 && big.Height == 200 && big.Metres == 0.25, "a finer picture keeps the region's shape");

            // the window a panel shows
            var win = MapWindow.Around(pic, 50, 25, 20);
            Check.That(win.X0 == 40 && win.Z0 == 15 && win.W == 20 && win.D == 20, "the minimap's square is centred on him");
            win.ToPanel(50, 25, 200, 200, out double px, out double py);
            Check.That(px == 100 && py == 100, "he is in the panel's middle");
            win.ToPanel(50, 35, 200, 200, out _, out py);
            Check.That(py == 0, "north (+z) is up the panel");
            var edge = MapWindow.Around(pic, 2, 2, 20);
            Check.That(edge.X0 == 0 && edge.Z0 == 0, "at the picture's corner the square stays on the picture");
            var wide = MapWindow.Around(pic, 50, 25, 400);
            Check.That(wide.W == 100 && wide.D == 50 && wide.X0 == 0, "a span wider than the region shows all of it");
            win.Uv(pic, out double u, out double v, out double uw, out double vh);
            Check.That(u == 0.4 && v == 0.3 && uw == 0.2 && vh == 0.4, "the window as texture coordinates");
            var all = MapWindow.Whole(pic);
            Check.That(all.W == 100 && all.D == 50, "the big map shows the whole region");
        }
    }
}
