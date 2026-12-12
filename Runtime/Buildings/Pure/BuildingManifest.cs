// A building model's manifest (`<Model>.manifest.json`, written by the Blender build beside the FBX and its atlas) read without the
// engine: bounds, the main door, the room box and the solids a walker collides with. Frame: x across, y up, +z the street (the door
// side), metres, origin at the middle of the plot on the ground. The imported FBX has its door side on -z: a loader turns it half a
// turn about y to stand in this frame (BuildingPiece does).
using System;
using System.Collections.Generic;
using Saecula.Core.Map;

namespace Saecula.Core.Buildings
{
    public struct BBox
    {
        public float Cx, Cy, Cz, Sx, Sy, Sz;          // centre and size
        public BBox(float cx, float cy, float cz, float sx, float sy, float sz) { Cx = cx; Cy = cy; Cz = cz; Sx = sx; Sy = sy; Sz = sz; }
        public float MinX => Cx - Sx / 2; public float MaxX => Cx + Sx / 2;
        public float MinY => Cy - Sy / 2; public float MaxY => Cy + Sy / 2;
        public float MinZ => Cz - Sz / 2; public float MaxZ => Cz + Sz / 2;
        public bool Holds(float x, float y, float z) => x >= MinX && x <= MaxX && y >= MinY && y <= MaxY && z >= MinZ && z <= MaxZ;
        public static BBox MinMax(float x0, float y0, float z0, float x1, float y1, float z1) => new BBox((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, x1 - x0, y1 - y0, z1 - z0);
    }

    public sealed class NamedBox { public string Name; public BBox Box; }

    public sealed class BuildingManifest
    {
        public string Key, People, Age;
        public BBox Bounds;
        public float PlotW, PlotD;                      // the plot (footprint): across and deep
        public bool HasDoor; public float DoorX, DoorZ, DoorFloor, DoorW, DoorH;
        public bool HasRoom; public BBox Room;
        public bool RealDoor;                           // the model has a real doorway into a room of its own (nothing to cut)
        public bool Interior;                           // the model carries its own rooms (floors, inner walls, furniture) in the same FBX
        public int Triangles;
        public readonly List<NamedBox> Solids = new List<NamedBox>();
        /// <summary>The model's windows (manifest `windows`, written by the bake since 2026-12-12; empty for an older manifest): the middle
        /// of the part that shows the room's dark, at the back of its reveal, in the manifest's frame.</summary>
        public readonly List<ManifestWindow> Windows = new List<ManifestWindow>();

        public static BuildingManifest Parse(string json)
        {
            var o = MiniJson.Parse(json) as Dictionary<string, object>;
            if (o == null) throw new FormatException("BuildingManifest: not an object");
            var m = new BuildingManifest { Key = J.Str(o, "key"), People = J.Str(o, "people"), Age = J.Str(o, "age"), Triangles = (int)J.Num(o, "triangles") };
            m.Interior = J.Bool(o, "interior");
            if (o.TryGetValue("bounds", out var bo) && bo is Dictionary<string, object> b)
            {
                var lo = J.Arr(b, "min"); var hi = J.Arr(b, "max");
                if (lo != null && hi != null && lo.Length >= 3 && hi.Length >= 3) m.Bounds = BBox.MinMax(lo[0], lo[1], lo[2], hi[0], hi[1], hi[2]);
            }
            var fp = J.Arr(o, "footprint");
            if (fp != null && fp.Length >= 2) { m.PlotW = fp[0]; m.PlotD = fp[1]; } else { m.PlotW = m.Bounds.Sx; m.PlotD = m.Bounds.Sz; }
            if (o.TryGetValue("door", out var dobj) && dobj is Dictionary<string, object> d)
            {
                var p = J.Arr(d, "position");
                if (p != null && p.Length >= 3) { m.HasDoor = true; m.DoorX = p[0]; m.DoorZ = p[2]; m.DoorFloor = (float)J.Num(d, "floor"); m.DoorW = (float)J.Num(d, "width"); m.DoorH = (float)J.Num(d, "height"); }
            }
            if (o.TryGetValue("game", out var gobj) && gobj is Dictionary<string, object> g && g.TryGetValue("room", out var robj) && robj is Dictionary<string, object> gr)
                m.RealDoor = J.Bool(gr, "real");
            if (o.TryGetValue("markers", out var mobj) && mobj is List<object> marks)
                foreach (var it in marks)
                {
                    if (!(it is Dictionary<string, object> k)) continue;
                    string name = J.Str(k, "name"); var p = J.Arr(k, "position"); var s = J.Arr(k, "size");
                    if (name == null || p == null || s == null || p.Length < 3 || s.Length < 3) continue;
                    var box = new BBox(p[0], p[1], p[2], s[0], s[1], s[2]);
                    if (name == "RoomBox") { m.HasRoom = true; m.Room = box; }
                    else if (name.StartsWith("Solid_", StringComparison.Ordinal)) m.Solids.Add(new NamedBox { Name = name.Substring(6), Box = box });
                }
            if (o.TryGetValue("windows", out var wobj) && wobj is List<object> wins)
                foreach (var it in wins)
                {
                    if (!(it is Dictionary<string, object> k)) continue;
                    var at = J.Arr(k, "at"); var n = J.Arr(k, "out");
                    float w = (float)J.Num(k, "w"), h = (float)J.Num(k, "h");
                    if (at == null || n == null || at.Length < 3 || n.Length < 2) continue;
                    m.Windows.Add(new ManifestWindow { X = at[0], Y = at[1], Z = at[2], OutX = n[0], OutZ = n[1], W = w, H = h, Whole = (float)J.Num(k, "whole", w) });
                }
            return m;
        }
    }

    /// <summary>A window of a model: W is the open part's width (0 when both leaves are shut), Whole the opening's.</summary>
    public sealed class ManifestWindow
    {
        public float X, Y, Z, OutX, OutZ, W, H, Whole;
        /// <summary>A fixed number 0..99 from the window's place: which windows have a lamp behind them at night.</summary>
        public int Lot => (int)(Math.Abs(X * 37.1f + Y * 91.7f + Z * 53.3f) * 10f) % 100;
    }

    /// <summary>Small readers over MiniJson's dictionaries.</summary>
    public static class J
    {
        public static string Str(Dictionary<string, object> o, string k) => o != null && o.TryGetValue(k, out var v) ? v as string : null;
        public static double Num(Dictionary<string, object> o, string k, double or = 0) => o != null && o.TryGetValue(k, out var v) && v is double d ? d : or;
        public static bool Bool(Dictionary<string, object> o, string k) => o != null && o.TryGetValue(k, out var v) && v is bool b && b;
        public static float[] Arr(Dictionary<string, object> o, string k)
        {
            if (o == null || !o.TryGetValue(k, out var v) || !(v is List<object> l)) return null;
            var a = new float[l.Count];
            for (int i = 0; i < l.Count; i++) { if (l[i] is double d) a[i] = (float)d; else return null; }
            return a;
        }
        public static List<Dictionary<string, object>> Objs(Dictionary<string, object> o, string k)
        {
            var r = new List<Dictionary<string, object>>();
            if (o != null && o.TryGetValue(k, out var v) && v is List<object> l) foreach (var it in l) if (it is Dictionary<string, object> d) r.Add(d);
            return r;
        }
        public static List<string> Strs(Dictionary<string, object> o, string k)
        {
            var r = new List<string>();
            if (o != null && o.TryGetValue(k, out var v) && v is List<object> l) foreach (var it in l) if (it is string s) r.Add(s);
            return r;
        }
    }
}
