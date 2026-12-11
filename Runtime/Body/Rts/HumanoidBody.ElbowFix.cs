using System.Collections.Generic;
using UnityEngine;
using Ancient.Core;

namespace Ancient.Rts
{
    // The elbow's skin weights, smoothed (ANCIENT_ELBOW_FIX; docs/plans/fit-armour-shoes.md, round 12). With the shield held on the left forearm the elbow's triangles stretch 2.5 to 4.3 times in the
    // grip pose, and from behind at a grazing angle they show as thin beige flaps by the shield (the runner's masking test: hiding the body's triangles near lowerarm_l removes them; GPU skinning,
    // sleeve end, step armour and bash arm do not change them). The body's weights go from the upper arm to the forearm over one ring of vertices; here the weights inside 7 cm of each elbow joint
    // are blended with their neighbours' a few times, so the turn is spread over about three rings. A copy of the mesh is made once and shared by every body. No engine state beyond the mesh.
    public partial class HumanoidBody
    {
        static readonly Dictionary<Mesh, Mesh> elbowMeshes = new Dictionary<Mesh, Mesh>();
        public const float ElbowRadius = 0.07f;
        public const int ElbowPasses = 6;

        void ApplyElbowFix(SkinnedMeshRenderer smr)
        {
            if (!ElbowFix.On || smr == null || smr.sharedMesh == null) return;
            var src = smr.sharedMesh;
            if (!elbowMeshes.TryGetValue(src, out var fixedMesh))
            {
                fixedMesh = BuildElbowMesh(src, smr.bones);
                elbowMeshes[src] = fixedMesh;
            }
            if (fixedMesh != null) smr.sharedMesh = fixedMesh;
        }

        static Mesh BuildElbowMesh(Mesh src, Transform[] bones)
        {
            if (!src.isReadable) { Debug.Log("ELBOWFIX the body mesh is not readable: no change"); return null; }
            var bw = src.boneWeights;
            var bind = src.bindposes;
            var pos = src.vertices;
            var tri = src.triangles;
            if (bw.Length != pos.Length || bind.Length != bones.Length) return null;
            var elbows = new List<Vector3>();
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null && (bones[i].name == "lowerarm_l" || bones[i].name == "lowerarm_r")) elbows.Add(bind[i].inverse.MultiplyPoint3x4(Vector3.zero));
            if (elbows.Count == 0) return null;
            int n = pos.Length;
            var zone = new bool[n];
            int zoneCount = 0;
            for (int v = 0; v < n; v++)
                foreach (var e in elbows) if ((pos[v] - e).sqrMagnitude < ElbowRadius * ElbowRadius) { zone[v] = true; zoneCount++; break; }
            if (zoneCount == 0) return null;
            var nb = new List<int>[n];
            for (int t = 0; t + 2 < tri.Length; t += 3)
                for (int k = 0; k < 3; k++)
                {
                    int a = tri[t + k], b = tri[t + (k + 1) % 3];
                    if (nb[a] == null) nb[a] = new List<int>(); if (nb[b] == null) nb[b] = new List<int>();
                    if (!nb[a].Contains(b)) nb[a].Add(b);
                    if (!nb[b].Contains(a)) nb[b].Add(a);
                }
            var cur = (BoneWeight[])bw.Clone();
            var next = new BoneWeight[n];
            var acc = new Dictionary<int, float>();
            for (int pass = 0; pass < ElbowPasses; pass++)
            {
                for (int v = 0; v < n; v++)
                {
                    next[v] = cur[v];
                    if (!zone[v] || nb[v] == null || nb[v].Count == 0) continue;
                    acc.Clear();
                    Add(acc, cur[v], 0.5f);
                    float each = 0.5f / nb[v].Count;
                    foreach (int u in nb[v]) Add(acc, cur[u], each);
                    next[v] = Top4(acc);
                }
                var swap = cur; cur = next; next = swap;
            }
            var copy = Object.Instantiate(src);
            copy.name = src.name + "_elbow";
            copy.boneWeights = cur;
            Debug.Log($"ELBOWFIX {src.name}: {zoneCount} of {n} vertices smoothed over {ElbowPasses} passes");
            return copy;
        }

        static void Add(Dictionary<int, float> acc, BoneWeight w, float k)
        {
            if (w.weight0 > 0f) acc[w.boneIndex0] = (acc.TryGetValue(w.boneIndex0, out var a) ? a : 0f) + w.weight0 * k;
            if (w.weight1 > 0f) acc[w.boneIndex1] = (acc.TryGetValue(w.boneIndex1, out var b) ? b : 0f) + w.weight1 * k;
            if (w.weight2 > 0f) acc[w.boneIndex2] = (acc.TryGetValue(w.boneIndex2, out var c) ? c : 0f) + w.weight2 * k;
            if (w.weight3 > 0f) acc[w.boneIndex3] = (acc.TryGetValue(w.boneIndex3, out var d) ? d : 0f) + w.weight3 * k;
        }

        static BoneWeight Top4(Dictionary<int, float> acc)
        {
            var list = new List<KeyValuePair<int, float>>(acc);
            list.Sort((x, y) => y.Value.CompareTo(x.Value));
            float sum = 0f;
            for (int i = 0; i < list.Count && i < 4; i++) sum += list[i].Value;
            var r = new BoneWeight();
            if (sum <= 0f) return r;
            if (list.Count > 0) { r.boneIndex0 = list[0].Key; r.weight0 = list[0].Value / sum; }
            if (list.Count > 1) { r.boneIndex1 = list[1].Key; r.weight1 = list[1].Value / sum; }
            if (list.Count > 2) { r.boneIndex2 = list[2].Key; r.weight2 = list[2].Value / sum; }
            if (list.Count > 3) { r.boneIndex3 = list[3].Key; r.weight3 = list[3].Value / sum; }
            return r;
        }
    }
}
