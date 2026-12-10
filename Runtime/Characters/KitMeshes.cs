// Turns a KitPack part into Unity meshes and wears a skinned part on a body (a SkinnedMeshRenderer on the same skeleton
// the pack was baked for: the Quaternius base characters). Mirrors Ancient Empires' EquipLib.SkinnedMesh and
// HumanoidFit.CreateRenderer. Materials are the game's own business (render pipelines differ): pass one in.
using System.Collections.Generic;
using UnityEngine;

namespace Saecula.Core.Characters
{
    public static class KitMeshes
    {
        static readonly Dictionary<KitPart, Mesh> plain = new Dictionary<KitPart, Mesh>();
        static readonly Dictionary<(KitPart, Mesh), Mesh> skinned = new Dictionary<(KitPart, Mesh), Mesh>();

        public static Mesh ToMesh(KitPart p)
        {
            if (plain.TryGetValue(p, out var m) && m != null) return m;
            int n = p.Verts;
            var pos = new Vector3[n]; var nrm = new Vector3[n]; var uv = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                pos[i] = new Vector3(p.Positions[i * 3], p.Positions[i * 3 + 1], p.Positions[i * 3 + 2]);
                nrm[i] = new Vector3(p.Normals[i * 3], p.Normals[i * 3 + 1], p.Normals[i * 3 + 2]);
                uv[i] = new Vector2(p.Uvs[i * 2], p.Uvs[i * 2 + 1]);
            }
            m = new Mesh { name = "kit_" + p.Name };
            m.vertices = pos; m.normals = nrm; m.uv = uv; m.triangles = p.Triangles;
            m.RecalculateBounds();
            m.RecalculateTangents();
            return plain[p] = m;
        }

        // The part's mesh weighted to this body's bones (by name; a bone the body lacks falls to its first bone), shared per body mesh.
        public static Mesh SkinnedFor(KitPart p, SkinnedMeshRenderer body)
        {
            if (!p.Skinned || body == null || body.sharedMesh == null) return null;
            var key = (p, body.sharedMesh);
            if (skinned.TryGetValue(key, out var m) && m != null) return m;
            var bones = body.bones;
            var index = new Dictionary<string, int>();
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null && !index.ContainsKey(bones[i].name)) index[bones[i].name] = i;
            var groups = new BoneWeight[p.GroupBones.Length];
            for (int g = 0; g < groups.Length; g++)
            {
                var bw = new BoneWeight();
                for (int k = 0; k < p.GroupBones[g].Length && k < 4; k++)
                {
                    int bi = index.TryGetValue(p.GroupBones[g][k], out var at) ? at : 0;
                    float w = p.GroupWeights[g][k];
                    switch (k)
                    {
                        case 0: bw.boneIndex0 = bi; bw.weight0 = w; break;
                        case 1: bw.boneIndex1 = bi; bw.weight1 = w; break;
                        case 2: bw.boneIndex2 = bi; bw.weight2 = w; break;
                        default: bw.boneIndex3 = bi; bw.weight3 = w; break;
                    }
                }
                groups[g] = bw;
            }
            m = Object.Instantiate(ToMesh(p));
            m.name = "kit_" + p.Name + "_" + body.sharedMesh.name;
            var all = new BoneWeight[m.vertexCount];
            for (int i = 0; i < all.Length; i++) all[i] = groups[p.VertexGroup[i]];
            m.boneWeights = all;
            m.bindposes = body.sharedMesh.bindposes;
            return skinned[key] = m;
        }

        // A renderer for the part under `parent`, driven by the body's skeleton. Null if the part is not skinned.
        public static SkinnedMeshRenderer Wear(KitPart p, SkinnedMeshRenderer body, Transform parent, Material material)
        {
            var mesh = SkinnedFor(p, body);
            if (mesh == null) return null;
            var go = new GameObject(p.Name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = mesh;
            r.bones = body.bones;
            r.rootBone = body.rootBone;
            r.sharedMaterial = material;
            r.updateWhenOffscreen = false;
            r.quality = SkinQuality.Bone4;
            r.localBounds = body.localBounds;
            return r;
        }
    }
}
