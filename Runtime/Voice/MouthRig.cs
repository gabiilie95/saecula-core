// A talking mouth on a skinned body that has no face rig (docs: Documentation~/VOICES.md). The first time it is driven it makes a copy
// of the body's mesh with three blend shapes (MouthShape: Open, Wide, Round), parting the lips where they touch, and puts the copy on
// the renderer; copies are shared by every body wearing the same mesh. A dark strip hung on the head bone stands behind the lips while
// the jaw is down (our heads have no mouth inside). Drive(open, wide, round) each frame while speaking (LipSync does), Rest() after.
// If the renderer's mesh is changed by someone else (another look, a first-person cut), the rig fits the new mesh the next time it is
// driven and never touches a mesh it did not make while that is on.
using System.Collections.Generic;
using UnityEngine;

namespace Saecula.Core.Voice
{
    public sealed class MouthRig : MonoBehaviour
    {
        public SkinnedMeshRenderer Skin;
        public Transform Head, Neck, ArmL, ArmR, Foot, Toe;
        public float Open, Wide, Round;                  // the weights last driven, 0..1
        public string Problem = "";                      // why the mouth cannot be made (empty when it can)
        public MouthShape.Fit Fit;
        public static Material InteriorMaterial;         // a game may give the dark strip its own material; else a copy of the skin's, blackened
        public static int Built, Reused;                 // (the tests and the log read them)

        sealed class Made { public Mesh mesh; public MouthShape.Fit fit; public string problem = ""; public int open = -1, wide = -1, round = -1; }
        static readonly Dictionary<Mesh, Made> bySource = new Dictionary<Mesh, Made>();
        static readonly HashSet<Mesh> ours = new HashSet<Mesh>();
        static readonly Dictionary<Mesh, Mesh> sourceOf = new Dictionary<Mesh, Mesh>();

        // The mesh a mouthed copy was made from (the mesh itself when it is not one of ours): a game that swaps a body's mesh itself
        // (Ancient Empires cuts the skin under clothes) reads through the copy, so the two never fight over the renderer.
        public static Mesh SourceOf(Mesh m) => m != null && sourceOf.TryGetValue(m, out var s) ? s : m;
        public static bool IsMouthed(Mesh m) => m != null && ours.Contains(m);

        Made made;
        Transform strip; Mesh stripMesh; V3[] stripPts; Vector3[] stripVerts; Matrix4x4 meshToHead;

        public static MouthRig Ensure(SkinnedMeshRenderer skin, Transform head, Transform neck, Transform armL, Transform armR, Transform foot, Transform toe)
        {
            if (skin == null) return null;
            var r = skin.GetComponent<MouthRig>();
            if (r == null) r = skin.gameObject.AddComponent<MouthRig>();
            r.Skin = skin; r.Head = head; r.Neck = neck; r.ArmL = armL; r.ArmR = armR; r.Foot = foot; r.Toe = toe;
            return r;
        }

        // The same for an Animator with a Humanoid avatar: the bones are found by their human names.
        public static MouthRig Ensure(SkinnedMeshRenderer skin, Animator anim)
        {
            if (anim == null || !anim.isHuman) return null;
            return Ensure(skin, anim.GetBoneTransform(HumanBodyBones.Head), anim.GetBoneTransform(HumanBodyBones.Neck), anim.GetBoneTransform(HumanBodyBones.LeftUpperArm),
                anim.GetBoneTransform(HumanBodyBones.RightUpperArm), anim.GetBoneTransform(HumanBodyBones.LeftFoot), anim.GetBoneTransform(HumanBodyBones.LeftToes));
        }

        public bool Ready => made != null && made.mesh != null && Skin != null && Skin.sharedMesh == made.mesh;

        // Makes (or finds) the mouthed copy of the renderer's mesh and puts it on. False with Problem set when it cannot.
        public bool Prepare()
        {
            if (Skin == null) { Problem = "no renderer"; return false; }
            var cur = Skin.sharedMesh;
            if (cur == null) { Problem = "no mesh"; return false; }
            if (made != null && made.mesh == cur) return true;
            if (ours.Contains(cur)) { foreach (var kv in bySource) if (kv.Value.mesh == cur) { Adopt(kv.Value); return true; } }
            if (!bySource.TryGetValue(cur, out var m)) { m = Build(cur); bySource[cur] = m; if (m.mesh != null) { ours.Add(m.mesh); sourceOf[m.mesh] = cur; Built++; } }
            else Reused++;
            if (m.mesh == null) { Problem = m.problem; return false; }
            Skin.sharedMesh = m.mesh;
            Adopt(m);
            return true;
        }

        void Adopt(Made m)
        {
            made = m; Fit = m.fit; Problem = "";
            MakeStrip();
        }

        public void Drive(float open, float wide, float round)
        {
            if (!Prepare()) return;
            Open = Mathf.Clamp01(open); Wide = Mathf.Clamp01(wide); Round = Mathf.Clamp01(round);
            if (made.open >= 0) Skin.SetBlendShapeWeight(made.open, Open * 100f);
            if (made.wide >= 0) Skin.SetBlendShapeWeight(made.wide, Wide * 100f);
            if (made.round >= 0) Skin.SetBlendShapeWeight(made.round, Round * 100f);
            UpdateStrip();
        }

        // Shuts the mouth (the copy stays on: shut, it is the body as it was).
        public void Rest()
        {
            if (Open == 0f && Wide == 0f && Round == 0f) return;
            Open = Wide = Round = 0f;
            if (Ready) { if (made.open >= 0) Skin.SetBlendShapeWeight(made.open, 0f); if (made.wide >= 0) Skin.SetBlendShapeWeight(made.wide, 0f); if (made.round >= 0) Skin.SetBlendShapeWeight(made.round, 0f); }
            UpdateStrip();
        }

        void OnDisable() { Rest(); }
        void OnDestroy() { if (strip != null) Destroy(strip.gameObject); if (stripMesh != null) Destroy(stripMesh); }

        // ---- the copy with the three shapes

        int BoneIndex(Transform t) { if (t == null || Skin == null) return -1; var b = Skin.bones; for (int i = 0; i < b.Length; i++) if (b[i] == t) return i; return -1; }

        static V3 V(Vector3 v) => new V3(v.x, v.y, v.z);
        static Vector3 W(V3 v) => new Vector3(v.x, v.y, v.z);

        Made Build(Mesh src)
        {
            var m = new Made();
            if (!src.isReadable) { m.problem = "the mesh " + src.name + " is not readable"; return m; }
            var bind = src.bindposes;
            int ih = BoneIndex(Head), ine = BoneIndex(Neck), ial = BoneIndex(ArmL), iar = BoneIndex(ArmR), ifo = BoneIndex(Foot), ito = BoneIndex(Toe);
            if (ih < 0 || ine < 0 || ial < 0 || iar < 0 || ifo < 0 || ito < 0 || bind.Length <= Mathf.Max(ih, Mathf.Max(ine, Mathf.Max(ial, Mathf.Max(iar, Mathf.Max(ifo, ito))))))
            { m.problem = "the head, neck, arms, foot or toes are not bones of " + src.name; return m; }
            V3 B(int i) => V(bind[i].inverse.MultiplyPoint3x4(Vector3.zero));
            var bones = new MouthShape.Bones { head = B(ih), neck = B(ine), armL = B(ial), armR = B(iar), foot = B(ifo), toe = B(ito) };

            var verts = src.vertices; int n = verts.Length;
            var bw = src.boneWeights;
            if (bw.Length != n) { m.problem = "no bone weights on " + src.name; return m; }
            var headBone = new bool[Skin.bones.Length];
            for (int i = 0; i < headBone.Length; i++) { var t = Skin.bones[i]; headBone[i] = t != null && Head != null && (t == Head || t.IsChildOf(Head)); }
            float HW(BoneWeight b) => (HB(b.boneIndex0) ? b.weight0 : 0f) + (HB(b.boneIndex1) ? b.weight1 : 0f) + (HB(b.boneIndex2) ? b.weight2 : 0f) + (HB(b.boneIndex3) ? b.weight3 : 0f);
            bool HB(int i) => i >= 0 && i < headBone.Length && headBone[i];
            var pos = new List<V3>(n); var w = new List<float>(n);
            for (int i = 0; i < n; i++) { pos.Add(V(verts[i])); w.Add(HW(bw[i])); }

            var fit = MouthShape.Measure(pos, w, bones);
            if (fit == null) { m.problem = "no mouth found on " + src.name; return m; }

            var subs = new int[src.subMeshCount][]; var all = new List<int>();
            for (int s = 0; s < subs.Length; s++) { subs[s] = src.GetTriangles(s); all.AddRange(subs[s]); }
            var lips = MouthShape.Part(fit, pos, all);
            var dup = lips.DupOf; int n2 = n + dup.Count;
            foreach (int o in dup) { pos.Add(pos[o]); w.Add(w[o]); }

            // A fresh mesh with the copies appended (every vertex stream the source has, copied for the copies).
            var mesh = new Mesh { name = src.name + " (mouth)", indexFormat = n2 > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : src.indexFormat };
            mesh.vertices = Grow(verts, dup);
            var nor = src.normals; if (nor.Length == n) mesh.normals = Grow(nor, dup);
            var tan = src.tangents; if (tan.Length == n) mesh.tangents = Grow(tan, dup);
            var col = src.colors32; if (col.Length == n) mesh.colors32 = Grow(col, dup);
            var uv = new List<Vector4>();
            for (int c = 0; c < 8; c++) { uv.Clear(); src.GetUVs(c, uv); if (uv.Count == n) { foreach (int o in dup) uv.Add(uv[o]); mesh.SetUVs(c, uv); } }
            mesh.boneWeights = Grow(bw, dup);
            mesh.bindposes = bind;
            mesh.subMeshCount = subs.Length;
            int at = 0;
            for (int s = 0; s < subs.Length; s++) { var t = new int[subs[s].Length]; System.Array.Copy(lips.Triangles, at, t, 0, t.Length); at += t.Length; mesh.SetTriangles(t, s, false); }
            mesh.bounds = src.bounds;

            var open = MouthShape.Open(fit, pos, w, lips.Lower); var wide = MouthShape.Wide(fit, pos, w); var round = MouthShape.Round(fit, pos, w);
            mesh.AddBlendShapeFrame(MouthShape.OpenName, 100f, Vs(open), null, null);
            mesh.AddBlendShapeFrame(MouthShape.WideName, 100f, Vs(wide), null, null);
            mesh.AddBlendShapeFrame(MouthShape.RoundName, 100f, Vs(round), null, null);
            m.open = mesh.GetBlendShapeIndex(MouthShape.OpenName); m.wide = mesh.GetBlendShapeIndex(MouthShape.WideName); m.round = mesh.GetBlendShapeIndex(MouthShape.RoundName);
            m.mesh = mesh; m.fit = fit;
            if (!fit.pocket) m.problem = fit.Note;
            Debug.Log($"MOUTH {src.name}: lips at {fit.lipU:0.000}/{fit.lipF:0.000} m in the head's frame, mouth {fit.halfWidth * 200f:0.0} cm wide, pocket {fit.pocket}, {dup.Count} vertices copied to part the lips");
            return m;
        }

        static T[] Grow<T>(T[] a, List<int> dup) { var r = new T[a.Length + dup.Count]; System.Array.Copy(a, r, a.Length); for (int i = 0; i < dup.Count; i++) r[a.Length + i] = a[dup[i]]; return r; }
        static Vector3[] Vs(V3[] d) { var r = new Vector3[d.Length]; for (int i = 0; i < d.Length; i++) r[i] = W(d[i]); return r; }

        // ---- the dark strip behind the lips

        void MakeStrip()
        {
            if (Head == null || made == null || made.fit == null) return;
            int ih = BoneIndex(Head); var bind = made.mesh.bindposes;
            if (ih < 0 || ih >= bind.Length) return;
            meshToHead = bind[ih];
            int count = 2 * (2 * MouthShape.Profile + 1);
            stripPts = new V3[count]; stripVerts = new Vector3[count];
            if (strip == null)
            {
                var go = new GameObject("Mouth inside") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(Head, false);
                strip = go.transform;
                stripMesh = new Mesh { name = "Mouth inside" };
                stripMesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = stripMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = DarkMaterial(Skin != null ? Skin.sharedMaterial : null);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            }
            stripMesh.Clear();
            MouthShape.InteriorPoints(made.fit, 0f, stripPts);
            Place();
            stripMesh.vertices = stripVerts;
            var tris = MouthShape.InteriorTriangles(); var both = new int[tris.Length * 2];
            for (int i = 0; i < tris.Length; i += 3) { both[i] = tris[i]; both[i + 1] = tris[i + 1]; both[i + 2] = tris[i + 2]; both[tris.Length + i] = tris[i]; both[tris.Length + i + 1] = tris[i + 2]; both[tris.Length + i + 2] = tris[i + 1]; }          // both sides
            stripMesh.triangles = both;
            stripMesh.RecalculateNormals(); stripMesh.RecalculateBounds();
            strip.gameObject.SetActive(false);
        }

        void Place()
        {
            var f = made.fit;
            for (int i = 0; i < stripPts.Length; i++) { var p = stripPts[i]; stripVerts[i] = meshToHead.MultiplyPoint3x4(W(f.origin + f.FromFrame(p.x, p.y, p.z))); }
        }

        void UpdateStrip()
        {
            if (strip == null || made == null) return;
            float drop = MouthShape.InteriorDrop(made.fit, Open);
            bool show = drop > 0f && Ready;
            if (strip.gameObject.activeSelf != show) strip.gameObject.SetActive(show);
            if (!show) return;
            MouthShape.InteriorPoints(made.fit, drop, stripPts);
            Place();
            stripMesh.vertices = stripVerts;
            stripMesh.RecalculateBounds();
        }

        static Material dark;
        static Material DarkMaterial(Material skin)
        {
            if (InteriorMaterial != null) return InteriorMaterial;
            if (dark != null) return dark;
            if (skin == null) return null;
            dark = new Material(skin) { name = "Mouth inside" };
            foreach (var p in new[] { "_MainTex", "_BaseMap", "_BaseColorMap", "_BumpMap", "_EmissionMap" }) if (dark.HasProperty(p)) dark.SetTexture(p, p == "_BumpMap" ? null : Texture2D.blackTexture);
            foreach (var p in new[] { "_Color", "_BaseColor" }) if (dark.HasProperty(p)) dark.SetColor(p, new Color(0.05f, 0.02f, 0.02f, 1f));
            if (dark.HasProperty("_EmissionColor")) dark.SetColor("_EmissionColor", Color.black);
            return dark;
        }

        // For the tests: how far the mouth's middle has gone down at the shapes now set, against the same pose shut (two BakeMesh).
        public float MeasureDrop()
        {
            if (!Ready || made.fit == null) return 0f;
            var a = new Mesh(); var b = new Mesh();
            Skin.BakeMesh(a);
            float o = Open, wi = Wide, ro = Round; Rest(); Skin.BakeMesh(b); Drive(o, wi, ro);
            var now = a.vertices; var shut = b.vertices; var rest = made.mesh.vertices;
            Destroy(a); Destroy(b);
            var f = made.fit; float best = 0f;
            for (int i = 0; i < rest.Length && i < now.Length && i < shut.Length; i++)
            {
                f.ToFrame(V(rest[i]), out float r, out float u, out float fw);
                if (Mathf.Abs(r) > 0.01f * f.size / 0.22f || u > f.lipU - 0.01f * f.size || u < f.lipU - 0.12f * f.size || fw < f.lipF) continue;
                float d = Vector3.Distance(now[i], shut[i]);
                if (d > best) best = d;
            }
            return best;
        }
    }
}
