using System;
using System.IO;
using System.Linq;
using Saecula.Core.Characters;

namespace Saecula.PureChecks
{
    static class KitChecks
    {
        static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, Environment.GetEnvironmentVariable("SAECULA_ROOT") ?? "."));

        [Area("kitpack")]
        static void Pack()
        {
            var bytes = File.ReadAllBytes(Path.Combine(Root, "Tools~/purelogic/fixtures/rome_clothes2.bytes"));
            var pack = KitPack.Parse(bytes, out var problem);
            Check.That(pack != null && problem == null, "rome_clothes2 parses (" + problem + ")");
            if (pack == null) return;
            Check.That(pack.Parts.Count == 16, "16 parts");
            Check.That(pack.Atlas == 2048, "atlas 2048");
            Check.That(pack.Outfits.Count == 11, "11 outfits");
            foreach (var o in pack.Outfits)
                foreach (var name in o.Parts)
                {
                    var p = pack.Part(name);
                    Check.That(p != null, $"outfit {o.Name}: part {name} is in the pack");
                    if (p != null) Check.That(p.Build == null || p.Build == o.Build, $"outfit {o.Name}: {name} is made for its build");
                }
            foreach (var p in pack.Parts)
            {
                Check.That(p.Positions.Length == p.Verts * 3 && p.Normals.Length == p.Verts * 3 && p.Uvs.Length == p.Verts * 2, p.Name + ": arrays sized by its vertices");
                Check.That(p.Triangles.All(i => i >= 0 && i < p.Verts), p.Name + ": triangles index its own vertices");
                Check.That(p.Skinned, p.Name + ": clothes are skinned");
                if (!p.Skinned) continue;
                Check.That(p.VertexGroup.All(g => g < p.GroupBones.Length), p.Name + ": every vertex names a group");
                for (int g = 0; g < p.GroupBones.Length; g++)
                {
                    float sum = p.GroupWeights[g].Sum();
                    Check.That(p.GroupBones[g].Length >= 1 && Math.Abs(sum - 1f) < 0.02f, $"{p.Name}: group {g} weights sum to 1 ({sum})");
                }
                float minY = float.MaxValue, maxY = float.MinValue;
                for (int i = 1; i < p.Positions.Length; i += 3) { minY = Math.Min(minY, p.Positions[i]); maxY = Math.Max(maxY, p.Positions[i]); }
                Check.That(minY > -0.05f && maxY < 2.0f, $"{p.Name}: sits on a body standing at 0 ({minY:0.00}..{maxY:0.00} m)");
            }
            var t = pack.Part("rome2_tunica");
            Check.That(t != null && t.Tint == "dye" && t.Hide.Contains("Tunic"), "the worker's tunic is dyed and replaces the tunic");
            Check.That(KitPack.Parse(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }, out var why) == null && why != null, "refuses bytes that are not a pack");
            var cut = new byte[bytes.Length - 100]; Array.Copy(bytes, cut, cut.Length);
            Check.That(KitPack.Parse(cut, out why) == null && why != null, "refuses a cut-short pack");
            Check.That(KitPack.ParseOutfit("a:male:x,y").Parts.Length == 2 && KitPack.ParseOutfit("bad") == null, "outfit rows");
        }
    }
}
