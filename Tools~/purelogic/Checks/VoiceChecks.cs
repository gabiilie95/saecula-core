using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Saecula.Core.Voice;

namespace Saecula.PureChecks
{
    static class VoiceChecks
    {
        static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, Environment.GetEnvironmentVariable("SAECULA_ROOT") ?? "."));

        [Area("voicekey")]
        static void Keys()
        {
            // Pinned against Ancient Empires' story clips (StoryVoiceKey, tools/voices/gen_voices.py): the same words give the same file.
            Check.That(VoiceKey.Key("narrator", "x") == Fnv("narrator|x") && VoiceKey.Key("narrator", "x") == "675e1da4", "the key is FNV-1a of who|text, as voice_gen.py and Ancient Empires' gen_voices.py make it");
            Check.That(VoiceKey.Key("  Opimia ", "Two  asses.\n The water") == VoiceKey.Key("Opimia", "Two asses. The water"), "white space is folded before the key");
            Check.That(VoiceKey.Key("Opimia", "Two asses.").Length == 8, "eight hex digits");
            Check.That(VoiceKey.Key("Opimia", "a") != VoiceKey.Key("Calvenus", "a"), "the speaker is part of the key");
            Check.That(VoiceKey.Speaker("") == VoiceKey.Narrator && VoiceKey.Speaker(" Opimia ") == "Opimia", "no speaker is the narrator");
            Check.That(VoiceKey.Key("", "") == Fnv("|"), "the empty line still has a key");
        }

        static string Fnv(string s)
        {
            uint h = 2166136261u;
            foreach (byte x in System.Text.Encoding.UTF8.GetBytes(s)) { h ^= x; h *= 16777619u; }
            return h.ToString("x8");
        }

        [Area("lipsignal")]
        static void Signal()
        {
            const int rate = 48000; var buf = new float[1024];
            float[] Tone(float hz, float amp) { for (int i = 0; i < buf.Length; i++) buf[i] = amp * (float)Math.Sin(2 * Math.PI * hz * i / rate); return buf; }
            var sig = new LipSignal();
            LipSignal.Measure(Tone(300f, 0.3f), buf.Length, rate, 1, out float rms, out float hz);
            Check.That(Math.Abs(hz - 300f) < 30f, $"a 300 Hz tone crosses at about 300 Hz ({hz:0})");
            Check.That(Math.Abs(rms - 0.212f) < 0.01f, $"its RMS is amp/sqrt2 ({rms:0.000})");
            var two = new float[2048]; var rnd = new Random(3);
            for (int i = 0; i < 1024; i++) { two[2 * i] = 0.3f * (float)Math.Sin(2 * Math.PI * 300f * i / rate); two[2 * i + 1] = (float)(rnd.NextDouble() - 0.5); }
            LipSignal.Measure(two, two.Length, rate, 2, out _, out float hz2);
            Check.That(Math.Abs(hz2 - 300f) < 30f, $"interleaved channels read the first channel ({hz2:0} Hz)");

            LipSignal.Targets(0f, 300f, out float o0, out float w0, out float r0);
            Check.That(o0 == 0f && w0 == 0f && r0 == 0f, "silence shuts the mouth");
            LipSignal.Targets(LipSignal.LevelOf(0.15f), 300f, out float oL, out float wL, out float rL);
            Check.That(oL > 0.7f && rL > 0.5f && wL < 0.05f, $"a loud dark vowel opens and rounds ({oL:0.00} {rL:0.00} {wL:0.00})");
            LipSignal.Targets(LipSignal.LevelOf(0.15f), 2600f, out float oE, out float wE, out float rE);
            Check.That(wE > 0.6f && rE < 0.05f && oE > 0.6f, $"a bright vowel draws the lips wide ({wE:0.00})");
            LipSignal.Targets(LipSignal.LevelOf(0.08f), 6000f, out float oS, out _, out _);
            Check.That(oS < 0.45f, $"a hiss keeps the teeth close ({oS:0.00})");
            Check.That(LipSignal.LevelOf(0.001f) == 0f && LipSignal.LevelOf(0.5f) == 1f, "the loudness runs from shut to full");

            for (int k = 0; k < 6; k++) sig.Feed(Tone(250f, 0.25f), buf.Length, rate, 1, 1f / 60f);
            Check.That(sig.Open > 0.6f, $"a tenth of a second of voice opens the jaw ({sig.Open:0.00})");
            float peak = sig.Open; sig.Silence(1f / 60f);
            Check.That(sig.Open < peak && sig.Open > 0.3f, "it closes smoothly, not at once");
            for (int k = 0; k < 30; k++) sig.Silence(1f / 60f);
            Check.That(sig.Open < 0.01f, "half a second of quiet shuts it");
        }

        sealed class Head { public string name; public MouthShape.Bones bones = new MouthShape.Bones(); public List<int> index = new List<int>(); public List<V3> pos = new List<V3>(); public List<float> w = new List<float>(); public List<int> tris = new List<int>(); }

        static Head Load(string name)
        {
            var h = new Head { name = name }; var ci = CultureInfo.InvariantCulture;
            foreach (var line in File.ReadAllLines(Path.Combine(Root, "Tools~/purelogic/fixtures", name + ".txt")))
            {
                var p = line.Split(' ');
                if (p[0] == "b")
                {
                    var v = new V3(float.Parse(p[2], ci), float.Parse(p[3], ci), float.Parse(p[4], ci));
                    switch (p[1]) { case "head": h.bones.head = v; break; case "neck": h.bones.neck = v; break; case "armL": h.bones.armL = v; break; case "armR": h.bones.armR = v; break; case "foot": h.bones.foot = v; break; case "toe": h.bones.toe = v; break; }
                }
                else if (p[0] == "t") { for (int k = 1; k <= 3; k++) h.tris.Add(int.Parse(p[k], ci)); }
                else if (p[0] == "v") { h.index.Add(int.Parse(p[1], ci)); h.pos.Add(new V3(float.Parse(p[2], ci), float.Parse(p[3], ci), float.Parse(p[4], ci))); h.w.Add(float.Parse(p[5], ci)); }
            }
            var at = new Dictionary<int, int>(); for (int i = 0; i < h.index.Count; i++) at[h.index[i]] = i;
            for (int i = 0; i < h.tris.Count; i++) h.tris[i] = at[h.tris[i]];
            return h;
        }

        // The same head turned to Unity's axes (x mirrored, y up, z forward) and scaled: the fit must not care.
        static Head Turned(Head h, float scale)
        {
            V3 T(V3 v) => new V3(-v.x * scale, v.z * scale, v.y * scale);
            var t = new Head { name = h.name + " turned" };
            t.bones.head = T(h.bones.head); t.bones.neck = T(h.bones.neck); t.bones.armL = T(h.bones.armL); t.bones.armR = T(h.bones.armR); t.bones.foot = T(h.bones.foot); t.bones.toe = T(h.bones.toe);
            foreach (var p in h.pos) t.pos.Add(T(p));
            t.index.AddRange(h.index); t.w.AddRange(h.w); t.tris.AddRange(h.tris);
            return t;
        }

        [Area("mouthshape")]
        static void Mouths()
        {
            string dump = Environment.GetEnvironmentVariable("MOUTH_DUMP");
            foreach (var name in new[] { "head_male", "head_female", "head_child7" })
            {
                var h = Load(name);
                var fit = MouthShape.Measure(h.pos, h.w, h.bones);
                Check.That(fit != null, name + ": fitted");
                if (fit == null) continue;
                Console.WriteLine($"MOUTH {name}: size {fit.size:0.000} m, nose u {fit.noseU:0.000} f {fit.noseF:0.000}, lips u {fit.lipU:0.000} f {fit.lipF:0.000} front {fit.lipsFrontF:0.000}, half width {fit.halfWidth:0.000}, pocket {fit.pocket} {fit.Note}");
                Check.That(fit.pocket, name + ": the mouth pocket is found");
                Check.That(fit.size > 0.12f && fit.size < 0.3f, name + ": the head is a head's size");
                float below = (fit.noseU - fit.lipU) / fit.size;
                Check.That(below > 0.12f && below < 0.38f, $"{name}: the lips are under the nose ({below:0.00} of the head)");
                Check.That(fit.halfWidth / fit.size > 0.07f && fit.halfWidth / fit.size < 0.2f, $"{name}: the mouth is a mouth's width ({fit.halfWidth * 2f * 100f:0.0} cm)");

                var lips = MouthShape.Part(fit, h.pos, h.tris);
                int n0 = h.pos.Count;
                foreach (int o in lips.DupOf) { h.pos.Add(h.pos[o]); h.w.Add(h.w[o]); h.index.Add(-1 - o); }
                h.tris = new List<int>(lips.Triangles);
                Check.That(lips.Lower != null, name + ": the lips are told apart");
                var open = MouthShape.Open(fit, h.pos, h.w, lips.Lower); var wide = MouthShape.Wide(fit, h.pos, h.w); var round = MouthShape.Round(fit, h.pos, h.w);
                float gap = 0f, crown = 0f, upper = 0f;
                for (int i = 0; i < h.pos.Count; i++)
                {
                    fit.ToFrame(h.pos[i], out float r, out float u, out float f);
                    var dd = open[i];
                    float du = V3.Dot(dd, fit.up);
                    if (Math.Abs(r) < 0.02f && u < fit.lipU - 0.02f * fit.size && u > fit.lipU - 0.2f * fit.size && f > fit.lipF) gap = Math.Min(gap, du);          // the lower lip and chin drop
                    if (u > fit.noseU) crown = Math.Max(crown, dd.Length + wide[i].Length + round[i].Length);                                                // nothing above the nose moves
                    if (u > fit.lipU + 0.01f && Math.Abs(r) < 0.02f && f > fit.lipF) upper = Math.Min(upper, du);
                }
                Check.That(gap < -0.006f * fit.size / 0.22f, $"{name}: Open drops the lower lip ({gap * 1000f:0.0} mm)");
                Check.That(crown < 1e-4f, $"{name}: nothing above the nose moves ({crown * 1000f:0.00} mm)");
                Check.That(upper >= 0f, $"{name}: the upper lip never goes down when the jaw opens");
                Check.That(MouthShape.Largest(open) < 0.03f * fit.size / 0.22f, $"{name}: Open stays a mouth's move ({MouthShape.Largest(open) * 1000f:0.0} mm)");
                Check.That(MouthShape.Largest(wide) > 0.001f && MouthShape.Largest(wide) < 0.012f, $"{name}: Wide moves the lips a few mm ({MouthShape.Largest(wide) * 1000f:0.0})");
                Check.That(MouthShape.Largest(round) > 0.001f && MouthShape.Largest(round) < 0.012f, $"{name}: Round moves the lips a few mm ({MouthShape.Largest(round) * 1000f:0.0})");

                // The lips part at the front: the middle of the mouth, from the upper lip's lowest front vertex to the lower lip's
                // highest, opens by more than half the jaw's drop. Shut, nothing moves (a copy stands on its original).
                float upLow = float.MaxValue, lowTop = float.MinValue, upLowOpen = 0f, lowTopOpen = 0f;
                for (int i = 0; i < h.pos.Count; i++)
                {
                    fit.ToFrame(h.pos[i], out float r, out float u, out float f);
                    if (Math.Abs(r) > 0.4f * fit.halfWidth || f < fit.lipF + 0.5f * (fit.lipsFrontF - fit.lipF) || Math.Abs(u - fit.lipU) > 0.04f * fit.size) continue;
                    float uo = u + V3.Dot(open[i], fit.up);
                    if (lips.Lower[i]) { if (u > lowTop) { lowTop = u; lowTopOpen = uo; } }
                    else if (u < upLow) { upLow = u; upLowOpen = uo; }
                }
                float gapShut = upLow - lowTop, gapOpen = upLowOpen - lowTopOpen;
                Check.That(gapOpen - gapShut > 0.5f * MouthShape.InteriorDrop(fit, 1f) - 0.006f * fit.size, $"{name}: the lips part in the middle ({gapShut * 1000f:0.0} -> {gapOpen * 1000f:0.0} mm, {lips.DupOf.Count} vertices copied)");

                Check.That(MouthShape.InteriorDrop(fit, 0f) == 0f, name + ": no dark mouth when it is shut");
                float drop = MouthShape.InteriorDrop(fit, 1f);
                Check.That(drop > 0.005f && drop < 0.035f, $"{name}: the open mouth is a mouth's height ({drop * 100f:0.0} cm)");
                var strip = new V3[2 * (2 * MouthShape.Profile + 1)]; MouthShape.InteriorPoints(fit, drop, strip);
                bool inside = true; foreach (var q in strip) inside &= q.z > fit.lipF && q.z < fit.lipsFrontF + 1e-4f && Math.Abs(q.x) <= fit.halfWidth;
                Check.That(inside, name + ": the dark strip stands behind the lips' front and inside the corners");
                Check.That(MouthShape.InteriorTriangles().Length == 6 * 2 * MouthShape.Profile, name + ": the strip's triangles");
                if (!string.IsNullOrEmpty(dump))
                {
                    var sb = new System.Text.StringBuilder();
                    sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5} {6} {7} {8} {9} {10} {11}", fit.origin.x, fit.origin.y, fit.origin.z, fit.right.x, fit.right.y, fit.right.z, fit.up.x, fit.up.y, fit.up.z, fit.fwd.x, fit.fwd.y, fit.fwd.z));
                    foreach (var q in strip) sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0} {1} {2}", q.x, q.y, q.z));
                    File.WriteAllText(Path.Combine(dump, name + ".interior"), sb.ToString());
                }

                // Any axes and scale: the same offsets, turned and scaled.
                var t = Turned(h, 100f);
                var tf = MouthShape.Measure(t.pos, t.w, t.bones);
                var tl = tf != null ? MouthShape.Part(tf, t.pos, t.tris) : null; if (tl != null) foreach (int o in tl.DupOf) { t.pos.Add(t.pos[o]); t.w.Add(t.w[o]); }
                var to = tf != null ? MouthShape.Open(tf, t.pos, t.w, tl.Lower) : null;
                float most = MouthShape.Largest(open) * 100f, most2 = to != null ? MouthShape.Largest(to) : 0f;
                int lowA = 0, lowB = 0; if (lips.Lower != null) foreach (bool x in lips.Lower) if (x) lowA++; if (tl != null && tl.Lower != null) foreach (bool x in tl.Lower) if (x) lowB++;
                Check.That(tf != null && to != null && Math.Abs(tf.lipU / 100f - fit.lipU) < 1e-3f && Math.Abs(tf.halfWidth / 100f - fit.halfWidth) < 1e-3f && Math.Abs(most2 - most) < 0.03f * most && Math.Abs(lowA - lowB) <= 4,
                    $"{name}: a turned, mirrored, scaled copy gives the same mouth (largest move {most2 / 100f * 1000f:0.0} vs {most / 100f * 1000f:0.0} mm, lower lip {lowB} vs {lowA} vertices)");

                if (!string.IsNullOrEmpty(dump))
                {
                    Directory.CreateDirectory(dump);
                    foreach (var (tag, k) in new[] { ("rest", 0f), ("open", 1f) })
                    {
                        var ob = new System.Text.StringBuilder();
                        for (int i = 0; i < h.pos.Count; i++) { var q = h.pos[i] + open[i] * k; ob.AppendLine(string.Format(CultureInfo.InvariantCulture, "v {0} {1} {2}", q.x, q.y, q.z)); }
                        for (int i = 0; i + 2 < lips.Triangles.Length; i += 3) ob.AppendLine($"f {lips.Triangles[i] + 1} {lips.Triangles[i + 1] + 1} {lips.Triangles[i + 2] + 1}");
                        File.WriteAllText(Path.Combine(dump, name + "_" + tag + ".obj"), ob.ToString());
                    }
                    using var sw = new StreamWriter(Path.Combine(dump, name + ".deltas"));
                    foreach (int o in lips.DupOf) sw.WriteLine("dup " + h.index[o]);
                    for (int i = 0; i < n0; i++) if (lips.Lower[i]) sw.WriteLine("low " + h.index[i]);
                    for (int k = 0; k < lips.Triangles.Length; k += 3) { int a0 = lips.Triangles[k], b0 = lips.Triangles[k + 1], c0 = lips.Triangles[k + 2]; if (a0 >= n0 || b0 >= n0 || c0 >= n0) sw.WriteLine($"tri {h.index[a0]} {h.index[b0]} {h.index[c0]}"); }
                    for (int i = 0; i < h.pos.Count; i++)
                        sw.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0} {1:0.000000} {2:0.000000} {3:0.000000} {4:0.000000} {5:0.000000} {6:0.000000} {7:0.000000} {8:0.000000} {9:0.000000}", h.index[i],
                            open[i].x, open[i].y, open[i].z, wide[i].x, wide[i].y, wide[i].z, round[i].x, round[i].y, round[i].z));
                }
            }
        }
    }
}
