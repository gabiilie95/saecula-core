// A talking mouth for a head that has none: our bodies (Quaternius Universal Base Characters and the shapes made from them) have no
// jaw bone and no blend shapes, but their heads are modelled with lips and a shallow mouth pocket behind them. This finds the lips
// in a head's vertices and makes three shapes from them, which a game adds to a copy of the mesh as blend shapes (MouthRig):
//   Open   the jaw turned down about a hinge in front of the ear (the lower lip, chin and jaw go; the upper lip lifts a little);
//   Wide   the lips drawn back at the corners ("ee");
//   Round  the lips pushed forward and gathered ("oo").
// Everything is measured in the head's own frame, built from bone positions (head, neck, the two upper arms, a foot and its toes),
// so a mesh in any axes, scale or mirroring gives the same shapes, and a man, a woman or a child's head is fitted by its own size.
// Engine-free (the pure-logic suite fits the real heads kept in Tools~/purelogic/fixtures).
using System;
using System.Collections.Generic;

namespace Saecula.Core.Voice
{
    public struct V3
    {
        public float x, y, z;
        public V3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static V3 operator +(V3 a, V3 b) => new V3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static V3 operator *(V3 a, float k) => new V3(a.x * k, a.y * k, a.z * k);
        public static float Dot(V3 a, V3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public float Length => (float)Math.Sqrt(x * x + y * y + z * z);
        public V3 Normalized { get { float l = Length; return l > 1e-9f ? this * (1f / l) : new V3(0, 0, 0); } }
        public override string ToString() => $"({x:0.000},{y:0.000},{z:0.000})";
    }

    public static class MouthShape
    {
        public const string OpenName = "MouthOpen", WideName = "MouthWide", RoundName = "MouthRound";
        public const int Profile = 6;
        public const float OpenDegrees = 11f;          // the jaw at full Open (a wide spoken "ah"; shouting would be about 20)

        // Bone positions in the mesh's own space (for a skinned mesh: the inverse bind pose of each bone applied to the origin).
        public sealed class Bones { public V3 head, neck, armL, armR, foot, toe; }

        // What was found: the frame (origin at the head bone; right, up, forward unit vectors) and, in that frame (metres), the lips.
        public sealed class Fit
        {
            public V3 origin, right, up, fwd;
            public float size;                  // the head's depth front to back (an adult's about 0.22 m): every distance below is scaled by it
            public float noseU, noseF;          // the tip of the nose
            public float lipU, lipF;            // the deepest point of the mouth pocket on the middle line: the line where the lips meet
            public float lipsFrontF;            // the front of the lips
            public float halfWidth;             // half the width of the mouth (corner to middle)
            public float hingeU, hingeF;        // the jaw's hinge
            public float[] lipFront = new float[Profile + 1];          // the front of the lips at Profile+1 steps from the middle to the corner
            public bool pocket;                 // a real mouth pocket was found (false: the lips' place is a guess from the nose)
            public int headVerts;
            public string Note = "";

            public void ToFrame(V3 p, out float r, out float u, out float f) { var d = p - origin; r = V3.Dot(d, right); u = V3.Dot(d, up); f = V3.Dot(d, fwd); }
            public V3 FromFrame(float r, float u, float f) => right * r + up * u + fwd * f;          // (a direction: no origin)
        }

        // The frame from the bones: up from the neck to the head, forward from a foot to its toes, right across the shoulders;
        // made square to each other.
        public static bool Frame(Bones b, out V3 right, out V3 up, out V3 fwd)
        {
            up = (b.head - b.neck).Normalized;
            var f0 = b.toe - b.foot; fwd = (f0 - up * V3.Dot(f0, up)).Normalized;
            var r0 = b.armR - b.armL; r0 = r0 - up * V3.Dot(r0, up); right = (r0 - fwd * V3.Dot(r0, fwd)).Normalized;
            return up.Length > 0.5f && fwd.Length > 0.5f && right.Length > 0.5f;
        }

        // Finds the lips. headWeight[i]: how much vertex i follows the head bone (and anything hung from it), 0..1.
        public static Fit Measure(IReadOnlyList<V3> pos, IReadOnlyList<float> headWeight, Bones bones)
        {
            var fit = new Fit { origin = bones.head };
            if (!Frame(bones, out fit.right, out fit.up, out fit.fwd)) { fit.Note = "no frame from the bones"; return null; }
            int n = pos.Count;
            var R = new float[n]; var U = new float[n]; var F = new float[n];
            float fMin = float.MaxValue, fMax = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                fit.ToFrame(pos[i], out R[i], out U[i], out F[i]);
                if (headWeight[i] < 0.5f) continue;
                fit.headVerts++;
                if (F[i] < fMin) fMin = F[i]; if (F[i] > fMax) fMax = F[i];
            }
            if (fit.headVerts < 50) { fit.Note = "too few head vertices (" + fit.headVerts + ")"; return null; }
            float H = fit.size = fMax - fMin;

            // The nose: the farthest forward head vertex near the middle line, above the bottom of the head.
            float bestF = float.MinValue;
            for (int i = 0; i < n; i++)
                if (headWeight[i] >= 0.5f && Math.Abs(R[i]) < 0.06f * H && F[i] > bestF) { bestF = F[i]; fit.noseU = U[i]; fit.noseF = F[i]; }

            // The mouth pocket: a vertex on the middle line, a little to a good way under the nose, with lips in front of it both
            // just above and just below (under the chin the neck behind is not a lip). The deepest such dip is where the lips meet;
            // the front of the lips is the farther forward of the two lips there.
            var mid = new List<int>();
            for (int i = 0; i < n; i++)
            {
                if (headWeight[i] < 0.3f || Math.Abs(R[i]) > 0.05f * H) continue;
                float below = fit.noseU - U[i];
                if (below < 0.06f * H || below > 0.48f * H || F[i] < fit.noseF - 0.4f * H) continue;
                mid.Add(i);
            }
            float best = 0f, front = float.MinValue;
            foreach (int i in mid)
            {
                float up = float.MinValue, down = float.MinValue;
                foreach (int j in mid)
                {
                    float du = U[j] - U[i];
                    if (du > 0.004f * H && du < 0.08f * H) up = Math.Max(up, F[j]);
                    else if (du < -0.004f * H && du > -0.08f * H) down = Math.Max(down, F[j]);
                }
                if (up == float.MinValue || down == float.MinValue) continue;
                float dip = Math.Min(up, down) - F[i];
                if (dip > best) { best = dip; fit.lipU = U[i]; fit.lipF = F[i]; front = Math.Max(up, down); }
            }
            fit.lipsFrontF = front;
            fit.pocket = best > 0.06f * H;
            if (!fit.pocket)
            {
                fit.lipU = fit.noseU - 0.22f * H; fit.lipF = fit.noseF - 0.12f * H; fit.lipsFrontF = fit.noseF - 0.06f * H;
                fit.Note = "no mouth pocket found: the lips are placed from the nose";
            }

            // The mouth's half width: the farthest a dip with lip above and below it reaches from the middle line, near the lip line.
            float half = 0f;
            if (fit.pocket)
            {
                var near = new List<int>();
                for (int i = 0; i < n; i++)
                    if (headWeight[i] >= 0.3f && Math.Abs(U[i] - fit.lipU) < 0.09f * H && Math.Abs(R[i]) < 0.3f * H && F[i] > fit.lipF - 0.25f * H) near.Add(i);
                foreach (int i in near)
                {
                    if (Math.Abs(U[i] - fit.lipU) > 0.04f * H || Math.Abs(R[i]) <= half) continue;
                    float up = float.MinValue, down = float.MinValue;
                    foreach (int j in near)
                    {
                        if (Math.Abs(R[j] - R[i]) > 0.015f * H) continue;
                        float du = U[j] - U[i];
                        if (du > 0.004f * H && du < 0.08f * H) up = Math.Max(up, F[j]);
                        else if (du < -0.004f * H && du > -0.08f * H) down = Math.Max(down, F[j]);
                    }
                    if (up != float.MinValue && down != float.MinValue && Math.Min(up, down) - F[i] > 0.03f * H) half = Math.Abs(R[i]);
                }
            }
            fit.halfWidth = half > 0.05f * H && half < 0.25f * H ? half : 0.115f * H;

            // The front of the lips along the mouth, middle to corner (the face curves back toward the corners).
            for (int k = 0; k <= Profile; k++)
            {
                float rk = fit.halfWidth * k / Profile, best2 = float.MinValue;
                for (int i = 0; i < n; i++)
                    if (headWeight[i] >= 0.3f && Math.Abs(U[i] - fit.lipU) < 0.03f * H && Math.Abs(Math.Abs(R[i]) - rk) < fit.halfWidth / Profile && F[i] > best2) best2 = F[i];
                fit.lipFront[k] = best2 > float.MinValue ? best2 : fit.lipsFrontF - 0.2f * (fit.lipsFrontF - fit.lipF) * (k / (float)Profile) * (k / (float)Profile);
            }

            fit.hingeU = fit.lipU + 0.06f * H;
            fit.hingeF = fit.lipF - 0.40f * H;
            return fit;
        }

        static float S(float a, float b, float x) => LipSignal.Smooth01(a, b, x);
        static float Bell(float x, float half) { float t = Math.Abs(x) / half; return t >= 1f ? 0f : 1f - t * t * (3f - 2f * t); }

        // The three shapes' vertex offsets for any mesh hung on the same bones (the body, or a beard), given in that mesh's own
        // space: the fit is in the head's frame, so pass a fit made for this mesh's frame (Refit) when its space differs.
        // lower: which vertices are the lower lip's front (Part), to part the lips where they touch; null: by height alone.
        public static V3[] Open(Fit fit, IReadOnlyList<V3> pos, IReadOnlyList<float> headWeight, IReadOnlyList<bool> lower = null)
        {
            float H = fit.size, th = OpenDegrees * (float)Math.PI / 180f, c = (float)Math.Cos(th), s = (float)Math.Sin(th);
            var d = new V3[pos.Count];
            for (int i = 0; i < pos.Count; i++)
            {
                float w = Clamp01(headWeight[i]);
                if (w <= 0f) continue;
                fit.ToFrame(pos[i], out float r, out float u, out float f);
                float below = fit.lipU - u;
                float soft = 0.005f * H + 0.11f * H * S(fit.halfWidth * 0.9f, fit.halfWidth * 2.2f, Math.Abs(r));          // the lips split sharply; past the corners the cheek only stretches
                float jaw = S(-soft, soft, below + 0.006f * H)                       // the pocket's deepest line and all under it go with the jaw, the upper lip stays
                          * S(fit.hingeF - 0.04f * H, fit.hingeF + 0.18f * H, f)       // in front of the hinge
                          * (1f - S(0.40f * H, 0.55f * H, Math.Abs(r)))                // inside the jaw's width
                          * (1f - S(0.50f * H, 0.80f * H, below)) * w;                // not down the neck
                if (lower != null && i < lower.Count && lower[i])          // the lower lip's front, up to its top row level with the upper lip's lowest: down with the jaw, less toward the corners where the lips join
                    jaw = Math.Max(jaw, (1f - S(0.8f * fit.halfWidth, 1.25f * fit.halfWidth, Math.Abs(r))) * S(fit.hingeF - 0.04f * H, fit.hingeF + 0.18f * H, f) * w);
                else if (lower != null && below < 0.006f * H && Front(fit, r, u, f))
                    jaw = 0f;                           // the upper lip's front stays
                float dr = 0f, du = 0f, df = 0f;
                if (jaw > 0f)
                {
                    float pf = f - fit.hingeF, pu = u - fit.hingeU;
                    float nf = pf * c + pu * s, nu = -pf * s + pu * c;
                    df += (nf - pf) * jaw; du += (nu - pu) * jaw;
                }
                // The upper lip lifts a little off the lower one.
                if (below < 0f && f > fit.lipF - 0.03f * H)
                    du += 0.012f * H * Bell(below + 0.03f * H, 0.045f * H) * Bell(r, fit.halfWidth * 1.25f) * w;
                if (dr != 0f || du != 0f || df != 0f) d[i] = fit.FromFrame(dr, du, df);
            }
            return d;
        }

        // How the lips come apart. Some of our heads have lips that meet on two rows of vertices in the same place, not joined (the
        // man's); others have lips joined by faces across the meeting line (the woman's). Part labels every vertex of the lips' front
        // upper or lower (LowerLip) and, where a face joins the two lips, gives that face copies of its upper-lip corners, so the face
        // goes down with the lower lip and the mesh opens along the upper lip's lowest row. Shut, the copies stand on their originals
        // and nothing shows. The caller appends a vertex for each entry of DupOf (a copy of that vertex: position, normal, UVs, bone
        // weights) and uses Triangles instead of its own; Lower covers the old vertices and the copies.
        public sealed class Lips { public bool[] Lower; public int[] Triangles; public List<int> DupOf = new List<int>(); }

        public static Lips Part(Fit fit, IReadOnlyList<V3> pos, IReadOnlyList<int> triangles)
        {
            var lips = new Lips { Triangles = triangles != null ? new int[triangles.Count] : new int[0] };
            for (int i = 0; i < lips.Triangles.Length; i++) lips.Triangles[i] = triangles[i];
            var low = LowerLip(fit, pos, triangles);
            int n = pos.Count;
            if (low == null) { lips.Lower = null; return lips; }
            var front = new bool[n];
            for (int i = 0; i < n; i++) { fit.ToFrame(pos[i], out float r, out float u, out float f); front[i] = Front(fit, r, u, f); }
            var dup = new Dictionary<int, int>();
            var t = lips.Triangles;
            for (int k = 0; k + 2 < t.Length; k += 3)
            {
                bool hasLow = false, hasUp = false;
                for (int e = 0; e < 3; e++) { int v = t[k + e]; if (v < 0 || v >= n || !front[v]) continue; if (low[v]) hasLow = true; else hasUp = true; }
                if (!hasLow || !hasUp) continue;
                for (int e = 0; e < 3; e++)
                {
                    int v = t[k + e];
                    if (v < 0 || v >= n || low[v]) continue;
                    if (!dup.TryGetValue(v, out int c)) { c = n + lips.DupOf.Count; dup[v] = c; lips.DupOf.Add(v); }
                    t[k + e] = c;
                }
            }
            lips.Lower = new bool[n + lips.DupOf.Count];
            for (int i = 0; i < n; i++) lips.Lower[i] = low[i];
            for (int i = n; i < lips.Lower.Length; i++) lips.Lower[i] = true;
            return lips;
        }

        // Which vertices of the lips' front belong to the lower lip. Our lips meet at the front on two rows of vertices in the same
        // place that are not joined (the upper lip's lowest row and the lower lip's top row), so height cannot tell them apart; the
        // faces can: each front vertex near the mouth goes with the lip it is nearer to along the skin (seeds: the upper lip well above
        // the lip line, the lower lip under it). Null: no triangles, or no front found (then the lips part by height alone).
        public static bool[] LowerLip(Fit fit, IReadOnlyList<V3> pos, IReadOnlyList<int> triangles)
        {
            if (triangles == null || triangles.Count < 3) return null;
            float H = fit.size; int n = pos.Count;
            var U = new float[n]; var inBand = new bool[n]; int count = 0;
            for (int i = 0; i < n; i++)
            {
                fit.ToFrame(pos[i], out float r, out float u, out float f);
                U[i] = u;
                inBand[i] = Front(fit, r, u, f);
                if (inBand[i]) count++;
            }
            if (count == 0) return null;
            var nb = new Dictionary<int, List<int>>();
            void Link(int a, int b) { if (!nb.TryGetValue(a, out var l)) nb[a] = l = new List<int>(); if (!l.Contains(b)) l.Add(b); }
            for (int t = 0; t + 2 < triangles.Count; t += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = triangles[t + e], b = triangles[t + (e + 1) % 3];
                    if (a < 0 || b < 0 || a >= n || b >= n || !inBand[a] || !inBand[b]) continue;
                    Link(a, b); Link(b, a);
                }
            // Distances along the skin from each lip's seeds (Dijkstra over the band; a few hundred vertices).
            float[] Reach(Func<int, bool> seed)
            {
                var d = new float[n]; var done = new bool[n];
                for (int i = 0; i < n; i++) d[i] = inBand[i] && seed(i) ? 0f : float.MaxValue;
                while (true)
                {
                    int best = -1; float bd = float.MaxValue;
                    for (int i = 0; i < n; i++) if (inBand[i] && !done[i] && d[i] < bd) { bd = d[i]; best = i; }
                    if (best < 0) break;
                    done[best] = true;
                    if (!nb.TryGetValue(best, out var l)) continue;
                    foreach (int j in l) { float nd = bd + (pos[j] - pos[best]).Length; if (nd < d[j]) d[j] = nd; }
                }
                return d;
            }
            var toUpper = Reach(i => U[i] >= fit.lipU + 0.035f * H);
            var toLower = Reach(i => U[i] <= fit.lipU - 0.015f * H);
            var low = new bool[n]; bool any = false;
            for (int i = 0; i < n; i++) if (inBand[i] && toLower[i] < toUpper[i]) { low[i] = true; any = true; }
            return any ? low : null;
        }

        static bool Front(Fit fit, float r, float u, float f) => Math.Abs(r) < fit.halfWidth * 1.5f && u > fit.lipU - 0.06f * fit.size && u < fit.lipU + 0.08f * fit.size && f > fit.lipF + 0.3f * (fit.lipsFrontF - fit.lipF);

        public static V3[] Wide(Fit fit, IReadOnlyList<V3> pos, IReadOnlyList<float> headWeight)
        {
            float H = fit.size, W = fit.halfWidth;
            var d = new V3[pos.Count];
            for (int i = 0; i < pos.Count; i++)
            {
                float w = Clamp01(headWeight[i]);
                if (w <= 0f) continue;
                fit.ToFrame(pos[i], out float r, out float u, out float f);
                float m = Mask(fit, r, u, f, 1.6f) * w;
                if (m <= 0f) continue;
                float side = Math.Min(1f, Math.Abs(r) / W);
                float dr = r * 0.20f * m;                                        // the corners go out most
                float df = -0.012f * H * side * m;                               // and back round the teeth
                float du = 0.006f * H * side * side * m - (u - fit.lipU) * 0.12f * m;          // a touch up at the corners, the lips a little thinner
                d[i] = fit.FromFrame(dr, du, df);
            }
            return d;
        }

        public static V3[] Round(Fit fit, IReadOnlyList<V3> pos, IReadOnlyList<float> headWeight)
        {
            float H = fit.size, W = fit.halfWidth;
            var d = new V3[pos.Count];
            for (int i = 0; i < pos.Count; i++)
            {
                float w = Clamp01(headWeight[i]);
                if (w <= 0f) continue;
                fit.ToFrame(pos[i], out float r, out float u, out float f);
                float m = Mask(fit, r, u, f, 1.5f) * w;
                if (m <= 0f) continue;
                float mid = Bell(r, W * 1.5f);
                float dr = -r * 0.30f * m;                                       // gathered toward the middle
                float df = 0.03f * H * mid * m;                                  // pushed forward
                float du = -(u - fit.lipU) * 0.10f * m;                          // and a little toward each other
                d[i] = fit.FromFrame(dr, du, df);
            }
            return d;
        }

        // The lips and the skin round them: within `reach` mouth half-widths of the middle, about a nose's length above and below the
        // lip line, in front of the pocket; full on the lips, fading to nothing at the edge.
        static float Mask(Fit fit, float r, float u, float f, float reach)
        {
            float H = fit.size;
            float side = Bell(r, fit.halfWidth * reach);
            float height = Bell(u - fit.lipU, 0.13f * H);
            float frontness = S(fit.lipF - 0.06f * H, fit.lipF + 0.01f * H, f);
            return side * height * frontness;
        }

        static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

        // The same lips in another mesh's space (a beard or moustache hung on the same bones): the measurements are in the head's
        // frame, so only the frame is made again from that mesh's own bone positions.
        public static Fit Refit(Fit body, Bones other)
        {
            if (body == null || !Frame(other, out var right, out var up, out var fwd)) return null;
            return new Fit
            {
                origin = other.head, right = right, up = up, fwd = fwd, size = body.size, noseU = body.noseU, noseF = body.noseF, lipU = body.lipU, lipF = body.lipF,
                lipsFrontF = body.lipsFrontF, halfWidth = body.halfWidth, hingeU = body.hingeU, hingeF = body.hingeF, pocket = body.pocket, lipFront = (float[])body.lipFront.Clone(), headVerts = 0, Note = "refit",
            };
        }

        // The dark of the open mouth: our heads have no mouth inside (the pocket behind the lips is skin that would stretch across
        // the gap), so a dark strip hangs behind the lips, from the upper lip down to where the lower lip has dropped,
        // narrowing to the corners and curving back with the face. Top: the strip's upper edge (u) in the head's frame; Drop: how far
        // down its middle reaches for the jaw opened by `open` (0..1; zero when shut).
        public static float InteriorTop(Fit fit) => fit.lipU + 0.006f * fit.size;

        public static float InteriorDrop(Fit fit, float open)
        {
            float th = OpenDegrees * (float)Math.PI / 180f * Clamp01(open);
            float pf = fit.lipsFrontF - fit.hingeF, pu = fit.lipU - fit.hingeU;
            float drop = pu - (-pf * (float)Math.Sin(th) + pu * (float)Math.Cos(th));          // how far the front of the lower lip has gone down
            return drop > 1e-5f ? drop + 0.006f * fit.size : 0f;
        }

        // The strip's points in the head's frame for a drop: 2 * (2 * Profile + 1) points, the top edge left to right then the bottom
        // edge; triangles: InteriorTriangles.
        public static void InteriorPoints(Fit fit, float drop, V3[] into)
        {
            int m = 2 * Profile + 1; float top = InteriorTop(fit);
            for (int j = 0; j < m; j++)
            {
                int k = Math.Abs(j - Profile); float t = k / (float)Profile;
                float r = fit.halfWidth * 0.95f * (j < Profile ? -t : t);
                float f = Math.Max(fit.lipF + 0.2f * (fit.lipFront[k] - fit.lipF), fit.lipFront[k] - 0.035f * fit.size);          // in front of the pocket's skin, behind the lower lip as it drops
                float e = (float)Math.Sqrt(Math.Max(0f, 1f - t * t));
                into[j] = new V3(r, top - drop * 0.2f * t * t, f);          // (the top edge bends down toward the corners, under the upper lip's curve)
                into[m + j] = new V3(r, top - drop * e, f);
            }
        }

        public static int[] InteriorTriangles()
        {
            int m = 2 * Profile + 1; var t = new List<int>();
            for (int j = 0; j < m - 1; j++) { t.Add(j); t.Add(m + j); t.Add(j + 1); t.Add(j + 1); t.Add(m + j); t.Add(m + j + 1); }
            return t.ToArray();
        }

        // The largest offset a shape gives (metres), for the tests and the log.
        public static float Largest(V3[] d) { float m = 0f; foreach (var v in d) { float l = v.Length; if (l > m) m = l; } return m; }
    }
}
