// Reads a baked kit pack, the 'EQK1' format that Ancient Empires' Blender pipeline writes (tools/blender/equipment there;
// its reader is Rts/EquipLib.LoadKit, which this mirrors byte for byte). No UnityEngine: plain arrays, so both games and
// the pure-logic suite read the same packs. Layout: 'EQK1', a uint32 JSON length, the JSON head, then per part:
// positions (3 floats a vertex), normals (3 floats), uvs (2 floats), for a skinned part one byte a vertex naming its
// weight group, then the triangles as uint16. The head's groupText rows are "bone:weight,bone:weight".
// Extraction step 3 (characters), first piece: Ancient Empires still has its own reader until it switches to this one.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Saecula.Core.Map;

namespace Saecula.Core.Characters
{
    public sealed class KitPart
    {
        public string Name, Attach, Build, Tint, Parent;
        public string[] Hide = Array.Empty<string>();
        public bool Skinned, Face;
        public int Verts, Tris;
        public float[] Positions, Normals, Uvs;     // 3, 3 and 2 floats a vertex, in Unity's axes as baked
        public int[] Triangles;
        public byte[] VertexGroup;                  // skinned: the weight group of each vertex
        public string[][] GroupBones;               // skinned: each group's bones (the body's bone names) ...
        public float[][] GroupWeights;              // ... and their weights
        public float Scale = 1f;
    }

    public sealed class KitOutfit
    {
        public string Name, Build;
        public string[] Parts;
    }

    public sealed class KitPack
    {
        public const uint Magic = 0x314B5145u;      // 'EQK1'
        public int Atlas;
        public readonly List<KitPart> Parts = new List<KitPart>();
        public readonly List<KitOutfit> Outfits = new List<KitOutfit>();

        public KitPart Part(string name) { foreach (var p in Parts) if (p.Name == name) return p; return null; }
        public KitOutfit Outfit(string name) { foreach (var o in Outfits) if (o.Name == name) return o; return null; }

        // Null with a reason when the bytes are not a pack this reader understands.
        public static KitPack Parse(byte[] data, out string problem)
        {
            problem = null;
            if (data == null || data.Length < 8 || BitConverter.ToUInt32(data, 0) != Magic) { problem = "not an EQK1 pack"; return null; }
            int jsonLen = (int)BitConverter.ToUInt32(data, 4);
            if (jsonLen <= 0 || 8 + jsonLen > data.Length) { problem = "head runs past the end"; return null; }
            var head = MiniJson.Parse(Encoding.UTF8.GetString(data, 8, jsonLen)) as Dictionary<string, object>;
            if (head == null || !(head.TryGetValue("parts", out var po) && po is List<object> parts)) { problem = "head has no parts"; return null; }
            var pack = new KitPack { Atlas = Int(head, "atlas") };
            if (head.TryGetValue("info", out var io) && io is Dictionary<string, object> info && info.TryGetValue("outfits", out var oo) && oo is List<object> outs)
                foreach (var x in outs) { var o = ParseOutfit(x as string); if (o != null) pack.Outfits.Add(o); }
            int at = 8 + jsonLen;
            foreach (var x in parts)
            {
                if (!(x is Dictionary<string, object> pi)) { problem = "a part is not an object"; return null; }
                int n = Int(pi, "verts"), tris = Int(pi, "tris"), bytes = Int(pi, "bytes"), m = tris * 3;
                bool skin = Bool(pi, "skin");
                int need = n * 32 + (skin ? n : 0) + m * 2;
                if (n < 0 || tris < 0 || at + need > data.Length || need > bytes) { problem = $"part {Str(pi, "name")} runs past its bytes"; return null; }
                var p = new KitPart { Name = Str(pi, "name"), Attach = Str(pi, "attach"), Skinned = skin, Face = Bool(pi, "face"), Verts = n, Tris = tris };
                int o = at;
                p.Positions = new float[n * 3]; Buffer.BlockCopy(data, o, p.Positions, 0, n * 12); o += n * 12;
                p.Normals = new float[n * 3]; Buffer.BlockCopy(data, o, p.Normals, 0, n * 12); o += n * 12;
                p.Uvs = new float[n * 2]; Buffer.BlockCopy(data, o, p.Uvs, 0, n * 8); o += n * 8;
                if (skin)
                {
                    p.VertexGroup = new byte[n]; Buffer.BlockCopy(data, o, p.VertexGroup, 0, n); o += n;
                    var gt = pi.TryGetValue("groupText", out var g) && g is List<object> gl ? gl : new List<object>();
                    p.GroupBones = new string[gt.Count][]; p.GroupWeights = new float[gt.Count][];
                    for (int k = 0; k < gt.Count; k++)
                    {
                        var items = ((gt[k] as string) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                        p.GroupBones[k] = new string[items.Length]; p.GroupWeights[k] = new float[items.Length];
                        for (int j = 0; j < items.Length; j++)
                        {
                            int c = items[j].LastIndexOf(':');
                            p.GroupBones[k][j] = c > 0 ? items[j].Substring(0, c) : items[j];
                            p.GroupWeights[k][j] = c > 0 ? float.Parse(items[j].Substring(c + 1), CultureInfo.InvariantCulture) : 1f;
                        }
                    }
                }
                p.Triangles = new int[m];
                for (int i = 0; i < m; i++) p.Triangles[i] = BitConverter.ToUInt16(data, o + i * 2);
                if (pi.TryGetValue("extra", out var eo) && eo is Dictionary<string, object> ex)
                {
                    p.Build = Str(ex, "build"); p.Tint = Str(ex, "tint"); p.Parent = Str(ex, "parent");
                    var hide = Str(ex, "hide"); if (!string.IsNullOrEmpty(hide)) p.Hide = hide.Split(',');
                    if (ex.TryGetValue("scale", out var s) && s is double d && d > 0) p.Scale = (float)d;
                }
                pack.Parts.Add(p);
                at += bytes;
            }
            return pack;
        }

        // "name:build:part,part,..." as the pack's info lists its outfits.
        public static KitOutfit ParseOutfit(string row)
        {
            if (string.IsNullOrEmpty(row)) return null;
            var bits = row.Split(new[] { ':' }, 3);
            if (bits.Length < 3) return null;
            return new KitOutfit { Name = bits[0], Build = bits[1], Parts = bits[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries) };
        }

        static int Int(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v is double d ? (int)d : 0;
        static bool Bool(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v is bool b && b;
        static string Str(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) ? v as string : null;
    }
}
