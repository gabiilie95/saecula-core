// A hand-made interior's sidecar (`<id>_interior.json`, written by the Blender build beside the interior's FBX and atlas) read without
// the engine: rooms, doorways, the walls' and the furniture's collision boxes, stairs, lights and the places people use. The format is
// Ancient Empires' (its docs/MODELLED_INTERIORS.md, "The convention"). Frame: the exterior's own (BuildingManifest): x across, y up,
// +z the street. A doorway's or a window's size is [width, height, thickness] for a wall that runs along x and [thickness, height,
// width] for one that runs along z.
using System;
using System.Collections.Generic;
using Saecula.Core.Map;

namespace Saecula.Core.Buildings
{
    public sealed class InteriorRoom { public string Name, Note; public float MinX, MinY, MinZ, MaxX, MaxY, MaxZ; public bool OpenSky; }
    public sealed class InteriorDoorway { public string Name; public BBox Box; public bool RunsAlongX, Exterior; public string RoomA, RoomB; }
    public sealed class InteriorLight { public string Name, Kind; public float X, Y, Z, R, G, B, Range, Intensity; public bool Flicker; public bool Daylight => Kind == "daylight"; }
    public sealed class InteriorSpawn { public string Name, Kind, Object; public float X, Y, Z, Yaw; }          // Kind: Bed, Seat, Work
    public sealed class InteriorObject { public string Name, Kind; public float X, Y, Z, Yaw; public readonly List<BBox> Colliders = new List<BBox>(); }
    public sealed class InteriorStair { public string Object; public float FootX, FootY, FootZ, HeadX, HeadY, HeadZ, Width; }

    public sealed class InteriorSidecar
    {
        public string Building, InteriorFile, People;
        public float FloorY;
        public string CheckObject; public float CheckX, CheckY, CheckZ; public bool HasCheck;
        public readonly List<InteriorRoom> Rooms = new List<InteriorRoom>();
        public readonly List<InteriorDoorway> Doorways = new List<InteriorDoorway>();
        public readonly List<InteriorDoorway> Windows = new List<InteriorDoorway>();
        public readonly List<BBox> WallColliders = new List<BBox>();
        public readonly List<BBox> NoGo = new List<BBox>();
        public readonly List<InteriorObject> Objects = new List<InteriorObject>();
        public readonly List<InteriorStair> Stairs = new List<InteriorStair>();
        public readonly List<InteriorLight> Lights = new List<InteriorLight>();
        public readonly List<InteriorSpawn> Spawns = new List<InteriorSpawn>();
        public readonly List<string> HideForCamera = new List<string>();
        public readonly List<string> CutDoors = new List<string>();          // doorways that are not `exterior` by flag but must be cut through the shell (the insula's shop fronts)

        public static InteriorSidecar Parse(string json)
        {
            var o = MiniJson.Parse(json) as Dictionary<string, object>;
            if (o == null) throw new FormatException("InteriorSidecar: not an object");
            var s = new InteriorSidecar { Building = J.Str(o, "building"), InteriorFile = J.Str(o, "interior"), People = J.Str(o, "people"), FloorY = (float)J.Num(o, "floor_y", 0.15) };
            foreach (var r in J.Objs(o, "rooms"))
            {
                var lo = J.Arr(r, "min"); var hi = J.Arr(r, "max");
                if (lo == null || hi == null || lo.Length < 3 || hi.Length < 3) continue;
                s.Rooms.Add(new InteriorRoom { Name = J.Str(r, "name"), Note = J.Str(r, "note"), MinX = lo[0], MinY = lo[1], MinZ = lo[2], MaxX = hi[0], MaxY = hi[1], MaxZ = hi[2], OpenSky = r.ContainsKey("open_sky") });
            }
            foreach (var d in J.Objs(o, "doorways")) { var w = Way(d); if (w != null) s.Doorways.Add(w); }
            foreach (var d in J.Objs(o, "windows")) { var w = Way(d); if (w != null) s.Windows.Add(w); }
            foreach (var b in J.Objs(o, "wall_colliders")) if (Box(b, out var bb)) s.WallColliders.Add(bb);
            foreach (var b in J.Objs(o, "nogo")) if (Box(b, out var bb)) s.NoGo.Add(bb);
            foreach (var ob in J.Objs(o, "objects"))
            {
                var p = J.Arr(ob, "pos");
                var io = new InteriorObject { Name = J.Str(ob, "name"), Kind = J.Str(ob, "kind"), Yaw = (float)J.Num(ob, "yaw") };
                if (p != null && p.Length >= 3) { io.X = p[0]; io.Y = p[1]; io.Z = p[2]; }
                foreach (var c in J.Objs(ob, "colliders")) if (Box(c, out var bb)) io.Colliders.Add(bb);
                s.Objects.Add(io);
            }
            foreach (var st in J.Objs(o, "stairs"))
            {
                var f = J.Arr(st, "foot"); var h = J.Arr(st, "head");
                if (f == null || h == null || f.Length < 3 || h.Length < 3) continue;
                s.Stairs.Add(new InteriorStair { Object = J.Str(st, "object"), FootX = f[0], FootY = f[1], FootZ = f[2], HeadX = h[0], HeadY = h[1], HeadZ = h[2], Width = (float)J.Num(st, "width", 1) });
            }
            foreach (var l in J.Objs(o, "lights"))
            {
                var p = J.Arr(l, "pos"); var c = J.Arr(l, "colour");
                if (p == null || p.Length < 3) continue;
                var il = new InteriorLight { Name = J.Str(l, "name"), Kind = J.Str(l, "kind"), X = p[0], Y = p[1], Z = p[2], Range = (float)J.Num(l, "range", 6), Intensity = (float)J.Num(l, "intensity", 1), Flicker = J.Bool(l, "flicker"), R = 1, G = 0.8f, B = 0.6f };
                if (c != null && c.Length >= 3) { il.R = c[0]; il.G = c[1]; il.B = c[2]; }
                s.Lights.Add(il);
            }
            foreach (var sp in J.Objs(o, "spawns"))
            {
                var p = J.Arr(sp, "pos");
                if (p == null || p.Length < 3) continue;
                s.Spawns.Add(new InteriorSpawn { Name = J.Str(sp, "name"), Kind = J.Str(sp, "kind"), Object = J.Str(sp, "object"), X = p[0], Y = p[1], Z = p[2], Yaw = (float)J.Num(sp, "yaw") });
            }
            s.HideForCamera.AddRange(J.Strs(o, "hide_for_camera"));
            s.CutDoors.AddRange(J.Strs(o, "cut_doors"));
            if (o.TryGetValue("check", out var co) && co is Dictionary<string, object> ck)
            {
                var p = J.Arr(ck, "unity_pos");
                if (p != null && p.Length >= 3) { s.HasCheck = true; s.CheckObject = J.Str(ck, "object"); s.CheckX = p[0]; s.CheckY = p[1]; s.CheckZ = p[2]; }
            }
            return s;
        }

        /// <summary>The boxes to open in the shell's wall at the room's windows (every `windows` row: the room's own wall has a hole there
        /// and the model paints a dark inset over it), across the wall only, so the room is seen from the street and daylight falls in.</summary>
        public List<BBox> WindowCuts(float into = 0.3f, float outOf = 0.35f)
        {
            var cuts = new List<BBox>();
            foreach (var w in Windows)
            {
                float y0 = w.Box.MinY + 0.02f, y1 = w.Box.MaxY;
                if (w.RunsAlongX)
                {
                    bool front = w.Box.Cz >= 0;
                    cuts.Add(BBox.MinMax(w.Box.MinX, y0, front ? w.Box.Cz - into : w.Box.Cz - outOf, w.Box.MaxX, y1, front ? w.Box.Cz + outOf : w.Box.Cz + into));
                }
                else
                {
                    bool east = w.Box.Cx >= 0;
                    cuts.Add(BBox.MinMax(east ? w.Box.Cx - into : w.Box.Cx - outOf, y0, w.Box.MinZ, east ? w.Box.Cx + outOf : w.Box.Cx + into, y1, w.Box.MaxZ));
                }
            }
            return cuts;
        }

        /// <summary>The boxes to open in the shell's wall so its doorways are real: each doorway flagged `exterior` or named in
        /// `cut_doors`, 0.6 m into the building and 0.35 m out of it across the wall, from a finger under the floor to the doorway's head.</summary>
        public List<BBox> ShellCuts(float into = 0.6f, float outOf = 0.35f)
        {
            var cuts = new List<BBox>();
            foreach (var d in Doorways)
            {
                if (!d.Exterior && !CutDoors.Contains(d.Name)) continue;
                float y0 = FloorY - 0.02f, y1 = d.Box.MaxY;
                if (d.RunsAlongX)
                {
                    bool front = d.Box.Cz >= 0;          // which side of the building the wall is on: the inside is toward the middle
                    float z0 = front ? d.Box.Cz - into : d.Box.Cz - outOf, z1 = front ? d.Box.Cz + outOf : d.Box.Cz + into;
                    cuts.Add(BBox.MinMax(d.Box.MinX, y0, z0, d.Box.MaxX, y1, z1));
                }
                else
                {
                    bool east = d.Box.Cx >= 0;
                    float x0 = east ? d.Box.Cx - into : d.Box.Cx - outOf, x1 = east ? d.Box.Cx + outOf : d.Box.Cx + into;
                    cuts.Add(BBox.MinMax(x0, y0, d.Box.MinZ, x1, y1, d.Box.MaxZ));
                }
            }
            return cuts;
        }

        public InteriorRoom RoomAt(float x, float y, float z)
        {
            foreach (var r in Rooms) if (x >= r.MinX && x <= r.MaxX && z >= r.MinZ && z <= r.MaxZ && y >= r.MinY - 0.3f && y <= r.MaxY) return r;
            return null;
        }

        static InteriorDoorway Way(Dictionary<string, object> d)
        {
            if (!Box(d, out var bb)) return null;
            var rooms = J.Strs(d, "rooms");
            return new InteriorDoorway { Name = J.Str(d, "name"), Box = bb, RunsAlongX = J.Str(d, "run") != "z", Exterior = J.Bool(d, "exterior"), RoomA = rooms.Count > 0 ? rooms[0] : null, RoomB = rooms.Count > 1 ? rooms[1] : null };
        }

        static bool Box(Dictionary<string, object> d, out BBox b)
        {
            b = default;
            var c = J.Arr(d, "centre"); var s = J.Arr(d, "size");
            if (c == null || s == null || c.Length < 3 || s.Length < 3) return false;
            b = new BBox(c[0], c[1], c[2], s[0], s[1], s[2]);
            return true;
        }
    }
}
