using System;
using System.Collections.Generic;
using System.IO;
using Saecula.Core.Buildings;

namespace Saecula.PureChecks
{
    static class BuildingChecks
    {
        static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, Environment.GetEnvironmentVariable("SAECULA_ROOT") ?? "."));
        static string Fixture(string name) => File.ReadAllText(Path.Combine(Root, "Tools~/purelogic/fixtures", name));
        static bool Near(float a, float b, float eps = 0.01f) => Math.Abs(a - b) <= eps;

        [Area("buildings")]
        static void Manifest()
        {
            var m = BuildingManifest.Parse(Fixture("RomanTavern.manifest.json"));
            Check.That(m.Key == "RomanTavern" && m.People == "rome" && m.Age == "ancient", "the tavern's manifest names it");
            Check.That(Near(m.Bounds.Sx, 9.05f) && Near(m.Bounds.Sy, 7.88f) && Near(m.Bounds.Sz, 11.78f), "bounds: x across, y up, z deep");
            Check.That(Near(m.PlotW, 9.05f) && Near(m.PlotD, 11.78f), "the plot is the footprint");
            Check.That(m.HasDoor && Near(m.DoorX, -2.2f) && Near(m.DoorZ, 5.0f) && Near(m.DoorW, 1.9f) && Near(m.DoorH, 2.6f), "the door is on the street side (+z)");
            Check.That(m.HasRoom && Near(m.Room.Sx, 7.2f) && Near(m.Room.Sy, 3.2f) && Near(m.Room.Sz, 5.2f), "the room box is in the same frame");
            Check.That(m.Solids.Count == 1 && m.Solids[0].Name == "House" && Near(m.Solids[0].Box.Sy, 6.3f), "one solid: the house");
            Check.That(!m.RealDoor && !m.Interior, "a painted door on a closed wall, no rooms of its own");
            bool threw = false; try { BuildingManifest.Parse("[1]"); } catch (FormatException) { threw = true; }
            Check.That(threw, "a manifest that is not an object is refused");
            var bare = BuildingManifest.Parse("{\"key\":\"X\"}");
            Check.That(bare.Key == "X" && !bare.HasDoor && !bare.HasRoom && bare.Solids.Count == 0, "a bare manifest parses to nothing");
        }

        [Area("buildings")]
        static void Sidecar()
        {
            var s = InteriorSidecar.Parse(Fixture("romantavern_interior.json"));
            Check.That(s.Building == "RomanTavern" && Near(s.FloorY, 0.15f), "the tavern's room names its building and floor");
            Check.That(s.Rooms.Count == 2 && s.Rooms[0].Name == "Popina" && s.Rooms[1].Name == "Lodging", "two rooms: the popina and the lodging");
            Check.That(s.Doorways.Count == 2 && s.Doorways[0].Exterior && !s.Doorways[1].Exterior, "the street door is the exterior's, the lodging's is not");
            Check.That(s.WallColliders.Count == 15 && s.Lights.Count == 6 && s.Spawns.Count == 7 && s.Objects.Count == 22, "walls, lights, places and pieces are all read");
            var bar = s.Spawns.Find(p => p.Name == "Work_Bar");
            Check.That(bar != null && bar.Kind == "Work" && Near(bar.X, 1.9f) && Near(bar.Z, 3.8f), "the keeper's place behind the bar");
            Check.That(s.Lights.Exists(l => l.Daylight) && s.Lights.Exists(l => l.Kind == "hearth" && l.Flicker), "a daylight hint and a flickering hearth");
            Check.That(s.HasCheck && s.CheckObject == "Hearth", "the handedness check names the hearth");
            Check.That(s.HideForCamera.Contains("Ceiling"), "the ceiling may be hidden");
            Check.That(s.RoomAt(0f, 1f, 3f)?.Name == "Popina" && s.RoomAt(0f, 1f, 0.5f)?.Name == "Lodging" && s.RoomAt(0f, 1f, 9f) == null, "RoomAt finds the room under a point");
            var hearth = s.Objects.Find(o => o.Name == "Hearth");
            Check.That(hearth != null && hearth.Colliders.Count == 1, "the hearth has its collision box");

            var cuts = s.ShellCuts();
            Check.That(cuts.Count == 1, "one doorway to cut through the shell");
            if (cuts.Count == 1)
            {
                var c = cuts[0];
                Check.That(Near(c.MinX, -3.15f) && Near(c.MaxX, -1.25f), "the cut is the doorway's width");
                Check.That(Near(c.MinY, 0.13f) && Near(c.MaxY, 2.75f), "from a finger under the floor to the doorway's head");
                Check.That(Near(c.MinZ, 4.2f) && Near(c.MaxZ, 5.15f), "0.6 m into the building and 0.35 m out of it across the front wall");
            }
            var wins = s.WindowCuts();
            Check.That(wins.Count == s.Windows.Count, "one cut for every window of the room");
            bool thin = true, onWall = true;
            for (int i = 0; i < wins.Count; i++)
            {
                var w = s.Windows[i]; var c = wins[i];
                float across = w.RunsAlongX ? c.MaxZ - c.MinZ : c.MaxX - c.MinX;
                if (!Near(across, 0.65f)) thin = false;
                if (c.MinY < w.Box.MinY || !Near(c.MaxY, w.Box.MaxY) || (w.RunsAlongX ? !Near(c.MinX, w.Box.MinX) || !Near(c.MaxX, w.Box.MaxX) : !Near(c.MinZ, w.Box.MinZ) || !Near(c.MaxZ, w.Box.MaxZ))) onWall = false;
            }
            Check.That(thin, "a window's cut goes 0.3 m into the building and 0.35 m out of it, no deeper");
            Check.That(onWall, "a window's cut is the window's own width and height, from just over its sill");
        }

        [Area("buildings")]
        static void WindowRecords()
        {
            var m = BuildingManifest.Parse("{\"key\":\"T\",\"windows\":[{\"at\":[1.5,4.0,5.6],\"out\":[0.0,1.0],\"w\":0.4,\"h\":1.1,\"whole\":0.8,\"depth\":0.22},{\"at\":[-6.0,7.0,1.0],\"out\":[-1.0,0.0],\"w\":0.0,\"h\":1.1,\"whole\":0.8}],\"markers\":[]}");
            Check.That(m.Windows.Count == 2, "the manifest's windows are read");
            if (m.Windows.Count == 2)
            {
                Check.That(Near(m.Windows[0].X, 1.5f) && Near(m.Windows[0].Y, 4f) && Near(m.Windows[0].OutZ, 1f) && Near(m.Windows[0].W, 0.4f) && Near(m.Windows[0].Whole, 0.8f), "a half-shut window: its open part and its whole width");
                Check.That(Near(m.Windows[1].W, 0f) && Near(m.Windows[1].OutX, -1f), "a shut window has no open part");
                Check.That(m.Windows[0].Lot >= 0 && m.Windows[0].Lot < 100 && m.Windows[0].Lot == m.Windows[0].Lot, "a window's lot is a fixed number under a hundred");
            }
            Check.That(BuildingManifest.Parse("{\"key\":\"T\",\"markers\":[]}").Windows.Count == 0, "an older manifest has no windows");
        }

        static MeshCut.Vert V(float x, float y, float z, float u, float v) => new MeshCut.Vert { Px = x, Py = y, Pz = z, Nz = 1, U = u, V = v };

        [Area("buildings")]
        static void Cut()
        {
            // a wall 8 x 4 m in the plane z = 5 (two triangles), and a doorway 1.9 x 2.6 through it
            var verts = new List<MeshCut.Vert> { V(-4, 0, 5, 0, 0), V(4, 0, 5, 1, 0), V(4, 4, 5, 1, 1), V(-4, 4, 5, 0, 1) };
            var tris = new List<int> { 0, 1, 2, 0, 2, 3 };
            var door = BBox.MinMax(-0.95f, -0.02f, 4.4f, 0.95f, 2.6f, 5.35f);
            var cut = MeshCut.Cut(verts, tris, new[] { door });
            Check.That(Near(MeshCut.Area(cut), 32f - 1.9f * 2.6f, 0.001f), "the wall loses exactly the doorway's area");
            bool inside = false, uvOk = true;
            foreach (var v in cut.Verts)
            {
                if (v.Px > -0.949f && v.Px < 0.949f && v.Py < 2.599f) inside = true;
                if (!Near(v.U, (v.Px + 4) / 8f, 0.0005f) || !Near(v.V, v.Py / 4f, 0.0005f)) uvOk = false;
            }
            Check.That(!inside, "no corner is left inside the opening");
            Check.That(uvOk, "the uv follows the cut edges");
            // a wall the box does not reach is untouched, triangle for triangle
            var far = MeshCut.Cut(verts, tris, new[] { BBox.MinMax(10, 0, 4, 12, 2, 6) });
            Check.That(far.Tris.Count == 6 && Near(MeshCut.Area(far), 32f, 0.0001f), "a wall out of reach is left whole");
            // a wall behind the box (another plane) is untouched too
            var behind = MeshCut.Cut(verts, tris, new[] { BBox.MinMax(-1, 0, 0, 1, 2, 2) });
            Check.That(Near(MeshCut.Area(behind), 32f, 0.0001f), "a box that misses the wall's plane cuts nothing");
            // two doorways
            var two = MeshCut.Cut(verts, tris, new[] { BBox.MinMax(-3, -0.02f, 4.4f, -2, 2, 5.35f), BBox.MinMax(2, -0.02f, 4.4f, 3, 2, 5.35f) });
            Check.That(Near(MeshCut.Area(two), 32f - 4f, 0.001f), "two doorways take two openings");
            // a box swallowing a whole triangle leaves nothing of it
            var all = MeshCut.Cut(verts, tris, new[] { BBox.MinMax(-5, -1, 4, 5, 5, 6) });
            Check.That(all.Tris.Count == 0, "a wall wholly inside the box is gone");
        }
    }
}
