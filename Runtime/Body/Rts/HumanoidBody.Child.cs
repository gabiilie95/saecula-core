using UnityEngine;

namespace Ancient.Rts
{
    // A child's body (Rts/ChildBodies.cs): which of the baked bodies this is, its skin, and the pack's hair set on its head.
    public partial class HumanoidBody
    {
        public int childBand;                                          // 0 an adult; 1 the five-year body, 2 the seven-and-a-half, 3 the ten
        public BodyBuild Shape => ChildBodies.Shape(build, childBand);          // the key of the meshes made once for a build (the build itself for an adult)
        public bool Barefoot => ChildBodies.Barefoot(childBand);       // the youngest go without sandals (BodyVisuals' look puts them away)
        public float Sole => Barefoot ? 0f : SoleThickness;                   // what is under the foot's skin for the ground contact and the foot IK: a sandal's sole, or nothing

        // The child's skin: the adult's painted texture softened (tools/blender/equipment/child_skin.py), tinted as the adult's is, and no normal map (the adult's is his muscles).
        bool ChildSkin(Color tone)
        {
            string sex = build == BodyBuild.Male ? "Male" : "Female";
            string name = $"T_Child_{sex}_{(tone.grayscale > 0.62f ? "Light" : "Dark")}_BaseColor";
            var tex = Tex(name);
            if (tex == null) return false;
            var tint = Q(Color.Lerp(Color.white, new Color(tone.r / 0.62f, tone.g / 0.45f, tone.b / 0.33f), 0.65f));
            tint = new Color(Mathf.Clamp01(tint.r), Mathf.Clamp01(tint.g), Mathf.Clamp01(tint.b), 1f);
            bodyRenderer.sharedMaterial = Lit($"skin|{name}|{tint}", m =>
            {
                m.mainTexture = tex;
                m.color = tint;
                SetSmooth(m, 0.2f);
            });
            return true;
        }

        // The pack's hair is cut for the adult's head and skinned to the head bone alone: on a child's body it is bound to a frame of its own on that bone, enlarged by the head's own scale, so it grows
        // about the head joint as the head did (no copy of the mesh: the vertices and bind poses are the pack's).
        void ChildHair(SkinnedMeshRenderer smr)
        {
            if (!boneByName.TryGetValue("Head", out var headBone) || headBone == null) return;
            var frame = headBone.Find("HairFrame");
            if (frame == null)
            {
                frame = new GameObject("HairFrame").transform;
                frame.SetParent(headBone, false);
                frame.localScale = Vector3.one * ChildBodies.HairScale(build, childBand);
            }
            var bones = smr.bones;
            for (int i = 0; i < bones.Length; i++) if (bones[i] == headBone) bones[i] = frame;
            smr.bones = bones;
            smr.rootBone = frame;
            smr.localBounds = new Bounds(new Vector3(0f, 0.04f, 0f), Vector3.one * 0.62f);          // (in the frame's own units: the head and hair to the shoulders, whichever way the head's axes lie)
        }
    }
}
