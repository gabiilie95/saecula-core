using System.Collections.Generic;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A figure that is not one of our own bodies, on the SAME on-foot system (docs/plans/meshy-humanoid.md): any prefab with a Humanoid avatar (a rigged Meshy character after Editor/MeshyHumanoidImport.cs) gets this component,
    // the same playable graph, the same mocap clips and the same driving calls (Move, the actions) as a body made by Create. Nothing is done per character: the graph asks for bones by their Humanoid names only.
    // What a baked figure does not take: our skin, hair, beard and brows (its surface is its own: SetSkin, SetHair and SetBeard leave it alone), the elbow fix (made for our body's weights) and the child bodies.
    public partial class HumanoidBody
    {
        // True for a figure made by CreateFrom: its mesh and clothes are baked, not ours to dress.
        public bool foreign;

        // The loops of a foreign figure play WITH Unity's foot IK, as our own bodies' do: it puts the feet where the clip had them (scaled by the Humanoid scale), which is what brings a differently built figure's legs to the
        // clip's step. Measured on the Meshy legionary (2026-11-29, second run): with it his worst limb stands 8 to 13 degrees off ours through walk and run; without it 14 to 23, and a planted foot skates four times as fast.
        // ANCIENT_FOREIGN_FOOTIK=0: without (the joints' own turns only, the step by the legs' length), to compare.
        public static bool ForeignFootIK = Switches.Raw("ANCIENT_FOREIGN_FOOTIK") != "0";
        bool LoopIk => LoopFootIK && (!foreign || ForeignFootIK);

        // A foreign figure's step against our body's at the same size on the page (1 for our own bodies): set once by CreateFrom.
        float strideOwn = 1f;
        // The stride the loops' paces are multiplied by: the body's size, the women's shorter step, a foreign figure's own legs.
        public float StrideScale => Mathf.Max(0.1f, transform.lossyScale.y) * (build == BodyBuild.Female ? FemaleStride : 1f) * strideOwn;

        // Hip to knee to ankle, in the figure's own frame (its root's scale taken out). 0 when the avatar has no legs to give.
        public static float LegLength(Animator a)
        {
            if (a == null) return 0f;
            Transform u = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg), k = a.GetBoneTransform(HumanBodyBones.LeftLowerLeg), f = a.GetBoneTransform(HumanBodyBones.LeftFoot);
            if (u == null || k == null || f == null) return 0f;
            return (Vector3.Distance(u.position, k.position) + Vector3.Distance(k.position, f.position)) / Mathf.Max(0.0001f, a.transform.lossyScale.y);
        }

        static float ourLegs = -1f, ourHumanScale = 1f;
        // Where our own body's toe joint stands from its ankle (ahead and down, in units of its Humanoid scale), as the prefab stands. A foreign figure's stand-in toe point is put the same way from ITS ankle: the
        // game reads a foot's heading and how level it is from the line ankle to toes (ApplyFeet, ApplyRunFeet), so a point that stood steeper under the ankle than our joint does made the same foot count as
        // pointing further down, and a lifted foot in the run was turned by other amounts than ours (ninth run: his roll -41 against our -25 at a run, 1 degree apart at a walk where the feet are level).
        static float ourToeAhead = -1f, ourToeDown = 0f;
        // A character put ONTO OUR SKELETON (tools/meshy/rig_fit.py --mode=character: its skin carried to our bones, docs/plans/meshy-humanoid.md "Onto our skeleton"): the same joints by name, and then the same
        // lengths, so our mocap plays on it as on our own body and nothing of the foreign legs' corrections applies. It is sized by its head joint (which IS ours here), so a crest or a hat does not shrink him.
        static float ourHeadShare = -1f; static string ourHipsName, ourThighName, ourHeadName;
        public static bool OnOurSkeleton(Animator a)
        {
            OurLegLength(out _);
            if (a == null || ourHipsName == null) return false;
            Transform hp = a.GetBoneTransform(HumanBodyBones.Hips), th = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg), hd = a.GetBoneTransform(HumanBodyBones.Head);
            return hp != null && th != null && hd != null && string.Equals(hp.name, ourHipsName, System.StringComparison.OrdinalIgnoreCase) && string.Equals(th.name, ourThighName, System.StringComparison.OrdinalIgnoreCase) && string.Equals(hd.name, ourHeadName, System.StringComparison.OrdinalIgnoreCase);
        }
        bool onOurs;
        public bool OnOurs => onOurs;
        // Its leg and foot joints are also TURNED as ours as it is made (each within 2 degrees of our prefab's, in its parent's frame): then our own feet's rest on the shin (HumanoidBody.FootRest) means the same on it,
        // and the game's foot work treats it as one of ours: the swing hold with our rest, no rest of its own, no foreign legs' step. Measured in Blender on the six of 2026-11-30: the frames come back from
        // rig_fit's export exactly. Without this the swing hold was skipped for them and the run's lifted foot stood 28 to 43 degrees from ours (the PC run of the re-made six).
        static Quaternion[] ourLegLocal;
        static readonly HumanBodyBones[] legFrameBones = { HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot };
        public static float OurLegFramesOff(Animator a)
        {
            OurLegLength(out _);
            if (a == null || ourLegLocal == null) return 180f;
            float worst = 0f;
            for (int i = 0; i < legFrameBones.Length; i++) { var t = a.GetBoneTransform(legFrameBones[i]); if (t == null) return 180f; worst = Mathf.Max(worst, Quaternion.Angle(t.localRotation, ourLegLocal[i])); }
            return worst;
        }
        // And its SOLES are ours: the foot work reads a foot's underside from the skin (HumanoidBody.Soles: the six lowest points the foot bone holds and the six the toe bone holds), and on a generated skin those
        // twelve points fall where they like (the Punic sailor's "sole" came out 4 cm long and 40 degrees askew in Blender). Third PC run of 2026-11-30, the foot work on for both the whole step: standing, his
        // ankle read 1/-7/16 from its rest against our -2/-2/3; at a walk his left knee was bent 35 to 49 where ours was 5 to 31; at a run his right foot was pitched -41 for our 18. His skeleton is ours and
        // rig_fit sets his sole on our ground, so he takes our body's sole points, carried into his own foot and toe bones' frames as he is made (the same place from the root on both).
        static SoleSet ourSoleSet; static bool ourSoleTried; static Matrix4x4[] ourSoleBoneToRoot;
        static readonly HumanBodyBones[] soleBones = { HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightFoot, HumanBodyBones.RightToes };
        static SoleSet OurSoleSet()
        {
            if (ourSoleTried) return ourSoleSet;
            ourSoleTried = true;
            var root = new GameObject("OurSolesProbe") { hideFlags = HideFlags.HideAndDontSave };
            root.transform.position = new Vector3(0f, -5000f, 0f);
            try { var probe = Create(root.transform, BodyBuild.Male, Color.gray, Color.black, HairStyle.None, false); if (probe != null && !probe.foreign) ourSoleSet = probe.Soles(); }
            finally { DestroyImmediate(root); }
            return ourSoleSet;
        }
        // Our sole points in THIS figure's foot and toe bones' frames; null when anything is missing (the figure then reads its own skin, as before).
        SoleSet SolesAsOurs()
        {
            OurLegLength(out _); var o = OurSoleSet();
            if (o == null || ourSoleBoneToRoot == null || animator == null) return null;
            // (each point as it stands from its bone's joint, seen from the root; sized by the ankles' heights in case the two files count their lengths differently)
            var root = animator.transform; var ours = new[] { o.footL, o.toesL, o.footR, o.toesR }; var mine = new Vector3[4];
            var ankle = animator.GetBoneTransform(HumanBodyBones.LeftFoot); float oursUp = ourSoleBoneToRoot[0].MultiplyPoint3x4(Vector3.zero).y; if (ankle == null || oursUp < 1e-4f) return null;
            float r = root.InverseTransformPoint(ankle.position).y / oursUp; if (r < 0.01f || r > 100f) return null;
            for (int i = 0; i < 4; i++)
            {
                var t = animator.GetBoneTransform(soleBones[i]); if (t == null) return null;
                Vector3 off = (ourSoleBoneToRoot[i].MultiplyPoint3x4(ours[i]) - ourSoleBoneToRoot[i].MultiplyPoint3x4(Vector3.zero)) * r;
                mine[i] = t.InverseTransformPoint(t.position + root.TransformVector(off));
            }
            return new SoleSet { footL = mine[0], toesL = mine[1], footR = mine[2], toesR = mine[3] };
        }
        bool solesOurs;
        public bool SolesOurs => solesOurs;
        bool asOurs; float legFramesOff = -1f;
        public bool AsOurs => asOurs;
        public float LegFramesOff => legFramesOff;
        // A figure on a rig of its own (or on ours with the joints turned otherwise): what the foreign feet's code is for.
        bool otherRig => foreign && !asOurs;
        // (Sizing by the head joint instead of the skin's top was tried and dropped for rigs of their own, tenth run: his rig's head joint sits lower in the head than ours, so it made him 2.09 m for 1.82. He is sized by his skin, crest and all.)
        public static bool ForeignToesAsOurs = Switches.Raw("ANCIENT_FOREIGN_TOEPOINT") != "0";          // (0: the point of the eighth and ninth runs, 15 cm ahead on the ground, to compare)
        // Our own adult body's legs and Humanoid scale, measured once on a copy of the prefab.
        public static float OurLegLength(out float humanScale)
        {
            if (ourLegs < 0f)
            {
                ourLegs = 0f; var p = Prefab("Characters/Superhero_Male_FullBody");
                if (p != null)
                {
                    var tmp = Instantiate(p); var a = tmp.GetComponentInChildren<Animator>(true);
                    if (a != null)
                    {
                        ourLegs = LegLength(a); if (a.humanScale > 0.01f) ourHumanScale = a.humanScale;
                        Transform hd = a.GetBoneTransform(HumanBodyBones.Head), hp = a.GetBoneTransform(HumanBodyBones.Hips), th = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); float tall = RestHeight(tmp);
                        if (hd != null && hp != null && th != null && tall > 0.2f) { ourHeadShare = tmp.transform.InverseTransformPoint(hd.position).y / tall; ourHipsName = hp.name; ourThighName = th.name; ourHeadName = hd.name; }
                        var lf = new Quaternion[legFrameBones.Length]; bool all = true;
                        for (int i = 0; i < lf.Length; i++) { var lt = a.GetBoneTransform(legFrameBones[i]); if (lt == null) { all = false; break; } lf[i] = lt.localRotation; }
                        if (all) ourLegLocal = lf;
                        var sb = new Matrix4x4[4]; all = true;
                        for (int i = 0; i < 4; i++) { var st = a.GetBoneTransform(soleBones[i]); if (st == null) { all = false; break; } sb[i] = a.transform.worldToLocalMatrix * st.localToWorldMatrix; }
                        if (all) ourSoleBoneToRoot = sb;
                        Transform f = a.GetBoneTransform(HumanBodyBones.LeftFoot), t = a.GetBoneTransform(HumanBodyBones.LeftToes);
                        if (f != null && t != null)
                        {
                            Vector3 v = a.transform.InverseTransformVector(t.position - f.position) / ourHumanScale;
                            float ahead = new Vector2(v.x, v.z).magnitude;
                            if (ahead > 0.02f && -v.y >= 0f) { ourToeAhead = ahead; ourToeDown = -v.y; }
                        }
                    }
                    if (Application.isPlaying) Destroy(tmp); else DestroyImmediate(tmp);
                }
            }
            humanScale = ourHumanScale; return ourLegs;
        }

        // The step a foreign figure takes against ours at the same root scale: with the foot IK by the Humanoid scale (the feet go where the clip had them, times that scale) and then by what its legs can take of that
        // reach (legWarp); without the foot IK by its legs' length (the joints turn as ours do).
        public static float ForeignStride(Animator a)
        {
            float ours = OurLegLength(out float oursScale);
            if (a == null) return 1f;
            return ForeignFootIK ? HumanoidRigRules.StrideShare(a.humanScale, oursScale) * ForeignLegWarp(a) : HumanoidRigRules.StrideShare(LegLength(a), ours);
        }

        // The legs' reach along the way he goes, after the clip and its foot IK, is brought to what the figure's own legs can take (HumanoidRigRules.LegWarp): measured on the Meshy legionary, the foot IK alone moved his
        // left shin 10.6 degrees at the heel strike where it moved ours 6.1, because the place asked of the foot was further than his leg went. ANCIENT_FOREIGN_LEGWARP=0: off, to compare.
        public static bool ForeignLegWarpOn = Switches.Raw("ANCIENT_FOREIGN_LEGWARP") != "0";
        public static float ForeignLegWarp(Animator a)
        {
            float ours = OurLegLength(out float oursScale);
            return a != null && ForeignLegWarpOn && ForeignFootIK ? HumanoidRigRules.LegWarp(LegLength(a), a.humanScale, ours, oursScale) : 1f;
        }
        float legWarp = 1f;
        public float LegWarpNow => legWarp;
        Transform fHipL, fKneeL, fAnkleL, fHipR, fKneeR, fAnkleR;

        // How high a figure's body stands, in Unity's own measure (the Humanoid pose's body height, which is the centre of mass over the root in units of the Humanoid scale), as the figure stands when it is made:
        // legs straight, feet flat. A clip gives the body's height in those units, so a figure for which this number is SMALLER than our body's is carried too high by every clip: its legs are pulled straight to
        // reach the ground (seventh run: his knee at 0 degrees through the stance where ours bends 5 to 29) and the foot IK has nothing left to work with.
        public static float StandingBodyHeight(Animator a)
        {
            if (a == null || a.avatar == null || !a.avatar.isHuman) return 0f;
            var h = new HumanPoseHandler(a.avatar, a.transform); var pose = new HumanPose();
            h.GetHumanPose(ref pose); h.Dispose();
            return pose.bodyPosition.y;
        }
        static float ourStanding = -1f;
        public static float OurStandingBodyHeight()
        {
            if (ourStanding < 0f)
            {
                ourStanding = 0f; var p = Prefab("Characters/Superhero_Male_FullBody");
                if (p != null)
                {
                    var tmp = Instantiate(p); var a = tmp.GetComponentInChildren<Animator>(true);
                    if (a != null) ourStanding = StandingBodyHeight(a);
                    if (Application.isPlaying) Destroy(tmp); else DestroyImmediate(tmp);
                }
            }
            return ourStanding;
        }
        // How far a foreign figure's body is set down under the clip's height (its own metres, before its root's scale): what the clip carries it too high by, never negative, never over a tenth of its scale.
        public static float ForeignBodyDrop(Animator a)
        {
            float ours = OurStandingBodyHeight(), his = StandingBodyHeight(a);
            if (ours <= 0.01f || his <= 0.01f || a == null) return 0f;
            return Mathf.Clamp((ours - his) * a.humanScale, 0f, 0.1f * a.humanScale);
        }
        float bodyDrop;          // metres at its size
        public float BodyDropNow => bodyDrop;
        Transform fHips;

        // After the clip, before the feet are put on the ground (HumanoidBody.FootIk). ANCIENT_FOREIGN_LEGWARP_PARTS: 1 the reach is cut, 2 the lift is cut, 8 the body is set down (default 3: the body set down is unproven and off).
        //   * The body is set down by bodyDrop. A leg the foot IK had pulled straight keeps its foot where the ground is (down with the body, not under where the foot rests); a leg that had its place
        //     (a knee already bent: the swing) keeps its foot where it was, so the knee bends that much more, as ours does.
        //   * Then each ankle's reach along the way he goes and its lift over where it rests are scaled by legWarp (shorter legs take a shorter and lower step).
        // The foot's own angles are kept throughout.
        public static int ForeignLegParts = Switches.Int("ANCIENT_FOREIGN_LEGWARP_PARTS", 3);
        // How much of the cut a leg the foot IK left straight takes (0 none, 1 all of it); it rises to all of it as the knee bends (0.99 to 0.93 of the leg's length). Measured on the PC, eighth run: with 0 the walk
        // passes (9.7) and the run fails (16.8, his knee straight where ours bends 17 to 25); with 1 the run passes and the walk fails (15.3, his knee bent where ours is nearly straight). A straight leg cannot say
        // which of the two the clip meant, so it takes half (a straight leg's knee bends by the square root of the cut, so half the cut is about 0.7 of the bend).
        public static float ForeignStraightCut = Switches.Float("ANCIENT_FOREIGN_LEGWARP_STRAIGHT", 0.5f);
        float fAnkleRest = -1f;          // the ankle's height over the root as the figure stood when it was made (metres at its size)
        void ForeignLegs()
        {
            if (!otherRig || animator == null) return;
            if (fHipL == null)
            {
                fHipL = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg); fKneeL = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg); fAnkleL = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                fHipR = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg); fKneeR = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg); fAnkleR = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                fHips = animator.GetBoneTransform(HumanBodyBones.Hips);
                if (fHipL == null || fKneeL == null || fAnkleL == null || fHipR == null || fKneeR == null || fAnkleR == null) { legWarp = 1f; bodyDrop = 0f; return; }
            }
            ForeignSwingHold();
            if (foreignJobOn) { ForeignIkJobTick(); return; }          // (the legs were made like ours inside the graph: HumanoidBody.ForeignIk; nothing to correct after it)
            if (legWarp > 0.995f && bodyDrop < 0.0005f) return;
            Vector3 fwd = LegsForward; fwd.y = 0f;
            if (fwd.sqrMagnitude < 1e-4f) return;
            fwd.Normalize(); float s = Mathf.Max(0.1f, transform.lossyScale.y);
            if ((ForeignLegParts & 8) != 0 && bodyDrop > 0.0005f && fHips != null && fAnkleRest >= 0f && !mounted)
            {
                Vector3 aL = fAnkleL.position, aR = fAnkleR.position; Quaternion rL = fAnkleL.rotation, rR = fAnkleR.rotation;
                float tL = ForeignTaut(fHipL, fKneeL, fAnkleL), tR = ForeignTaut(fHipR, fKneeR, fAnkleR);
                fHips.position += Vector3.down * bodyDrop;
                ForeignSetDown(fHipL, fKneeL, fAnkleL, aL, rL, tL, fwd, s); ForeignSetDown(fHipR, fKneeR, fAnkleR, aR, rR, tR, fwd, s);
            }
            if (legWarp <= 0.995f && (ForeignLegParts & 3) != 0) { ForeignLeg(fHipL, fKneeL, fAnkleL, fwd, s); ForeignLeg(fHipR, fKneeR, fAnkleR, fwd, s); }
        }
        // How far a leg is pulled straight: 0 with the knee bent (the ankle under 0.97 of the leg's length from the hip), 1 at 0.995 and over.
        static float ForeignTaut(Transform hip, Transform knee, Transform ankle)
        {
            float len = Vector3.Distance(hip.position, knee.position) + Vector3.Distance(knee.position, ankle.position);
            return len < 1e-4f ? 0f : Mathf.Clamp01((Vector3.Distance(hip.position, ankle.position) / len - 0.97f) / 0.025f);
        }
        void ForeignSetDown(Transform hip, Transform knee, Transform ankle, Vector3 was, Quaternion wasRot, float taut, Vector3 fwd, float s)
        {
            float restY = transform.position.y + fAnkleRest;
            Vector3 target = was; target.y = Mathf.Lerp(was.y, Mathf.Max(was.y - bodyDrop, Mathf.Min(was.y, restY)), taut);
            SolveTwoBone(hip, knee, ankle, target, knee.position + fwd * (0.3f * s), 1f);
            ankle.rotation = wasRot;
        }
        void ForeignLeg(Transform hip, Transform knee, Transform ankle, Vector3 fwd, float s)
        {
            float reach = Vector3.Dot(ankle.position - hip.position, fwd), lift = fAnkleRest >= 0f ? ankle.position.y - transform.position.y - fAnkleRest : 0f;
            float len = Vector3.Distance(hip.position, knee.position) + Vector3.Distance(knee.position, ankle.position);
            float bent = len < 1e-4f ? 1f : Mathf.Max(Mathf.Clamp01(ForeignStraightCut), Mathf.Clamp01((0.99f - Vector3.Distance(hip.position, ankle.position) / len) / 0.06f));
            if (bent <= 0f) return;
            Vector3 move = Vector3.zero;
            if ((ForeignLegParts & 1) != 0) move += fwd * (reach * (legWarp - 1f) * bent);
            if ((ForeignLegParts & 2) != 0 && lift > 0f) move += Vector3.down * (lift * (1f - legWarp) * bent);
            if (move.sqrMagnitude < 1e-8f * s * s) return;
            var keep = ankle.rotation;
            SolveTwoBone(hip, knee, ankle, ankle.position + move, knee.position + fwd * (0.3f * s), 1f);
            ankle.rotation = keep;
        }

        // A figure whose toes the import step left unmapped (the toe joint in the arch) has no toes for the on-foot system, and that system reads the foot's heading from ankle to toes everywhere: the feet are
        // straightened by it (HumanoidBody.Feet: ours point along the way he goes, his stayed turned out and looked twisted in the run), and the foot IK, the foot lock and the blow step do not start without
        // them (FindLegs). So each foot gets a point where the ball of the foot is: ahead of the ankle along the SOLE, at the ground, as the foot stands in the avatar's T-pose (where the import step has set
        // the sole straight ahead). It is a child of the foot and nothing skins to it.
        void ForeignToes()
        {
            if (!foreign || animator == null || animator.avatar == null) return;
            if (toesL == null) toesL = ForeignToePoint(footL);
            if (toesR == null) toesR = ForeignToePoint(footR);
        }
        Transform ForeignToePoint(Transform foot)
        {
            if (foot == null) return null;
            var had = foot.Find("BallPoint"); if (had != null) return had;
            var rest = new Dictionary<string, Quaternion>();
            foreach (var sb in animator.avatar.humanDescription.skeleton) rest[sb.name] = sb.rotation;
            Quaternion q = Quaternion.identity;          // the foot's turn in the figure's own frame, standing in the T-pose
            for (var t = foot; t != null && t != animator.transform; t = t.parent) q = (rest.TryGetValue(t.name, out var r) ? r : t.localRotation) * q;
            var go = new GameObject("BallPoint"); go.transform.SetParent(foot, false);
            float rootS0 = Mathf.Max(0.0001f, animator.transform.lossyScale.y), hs = Mathf.Max(0.5f, animator.humanScale), ankleUp = fAnkleRest >= 0f ? fAnkleRest / rootS0 : 0.08f * hs;
            float ahead = 0.15f * hs, down = Mathf.Max(0f, ankleUp - 0.01f);
            OurLegLength(out _);
            if (ForeignToesAsOurs && ourToeAhead > 0f) { ahead = ourToeAhead * hs; down = ourToeDown * hs; }
            ballOver = ankleUp - down;
            go.transform.localPosition = ForeignFootLocal(foot, q, ahead, down);
            go.transform.localRotation = Quaternion.Inverse(q);
            return go.transform;
        }
        // A point of the standing foot in the foot bone's frame: so far ahead of the ankle (the figure's own metres), so far over the ground.
        // A test's look inside the frame: each foot's turn (in the figure's frame) after each stage of the frame's work, so a difference between two figures can be laid at one stage's door.
        // 0 the animator's pose, 1 before the legs' pass, 2 after the knees are steadied, 3 after the feet are straightened, 4 after the ground, the lock and the capture's feet, 5 after ForeignLegs, 6 after the game's foot IK, 7 after the run's feet.
        public static bool FootTraceOn;
        // The game's foot IK holds a swinging foot's angles against its shin inside a runner's limits (FootIkSwingPose: the clips kick the trailing foot up with the toes hard down and rolled). It measures them
        // against the foot's REST on the shin. For our bodies that rest comes from a probe body of ours (FixedFootRest), in our lower leg's own frame; on another rig that is no rest at all, so the hold did
        // nothing sensible for a foreign figure while it turned OUR foot back: measured on the PC (twelfth run) his feet are within 2 degrees of ours up to this stage and 28 and 23 off after it, the same with
        // the hold off for him (his roll -45, the clip's own; ours -20, held). So his rest is taken from himself as he is made, standing (ForeignFootRest), and the hold then works on him as on ours.
        // OFF by default: with his own rest the hold turned his foot further from ours on the PC (run FEET 53 held after the legs' step, 61 held before it, 28 with no hold), so the limits or the rest do not carry
        // over to his rig as they stand. ANCIENT_FOREIGN_SWINGPOSE=1: the hold, before the legs' step, to work on it.
        public static bool ForeignSolesOurs = Switches.Raw("ANCIENT_FOREIGN_SOLESOURS") != "0";          // (0: a figure on our skeleton reads its soles from its own skin, to compare)
        public static bool ForeignAsOurs = Switches.Raw("ANCIENT_FOREIGN_ASOURS") != "0";          // (0: a figure on our skeleton keeps the foreign feet's code, to compare)
        public static bool ForeignSwingPose = Switches.Raw("ANCIENT_FOREIGN_SWINGPOSE") == "1";
        void ForeignFootRest()
        {
            if (!otherRig || !FindLegs() || Soles() == null) return;
            ikNL = Neutral(true); ikNR = Neutral(false);
        }
        public bool ForeignFootRestKnown => ikNL.set && ikNR.set;
        bool fRestIdle;
        // The swing hold for a foreign figure, BEFORE its legs are brought in (thirteenth run: held after them, against a shin that is no longer the clip's, his roll came out the other way, 53 degrees from
        // ours). Here his leg is still as the clip and Unity's foot IK left it, within 2 degrees of ours, so the same hold gives the same foot; ForeignLegs then keeps that foot as it is turned in the world.
        // The rest it is measured from is taken again the first time he stands in the idle (as ours is the idle's stance, not the figure as made: 4 to 7 degrees apart on the legionary).
        void ForeignSwingHold()
        {
            if (!ForeignSwingPose || !ikOn || !IkSwingPoseOn) return;
            if (!fRestIdle && speedNow <= 0.05f && sinceMove > 0.4f && !Acting)
            {
                var l = Neutral(true); var r = Neutral(false);
                if (l.set && r.set) { ikNL = l; ikNR = r; fRestIdle = true; }
            }
            ForeignSwingHold(true, fAnkleL, ref ikL); ForeignSwingHold(false, fAnkleR, ref ikR);
        }
        void ForeignSwingHold(bool left, Transform ankle, ref IkLeg f)
        {
            FootIkSwingPose(left, ankle, Mathf.Max(1f - f.w * f.fade, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.02f * ScaleY, 0.05f * ScaleY, f.c0)) * f.fade) * ikK);          // (the same share as FootIkLeg gives ours)
        }
        public static readonly string[] FootTraceStages = { "animator", "before legs", "knees steadied", "feet straightened", "ground and lock", "foreign legs", "game foot IK", "run feet" };
        readonly Quaternion[] footTrace = new Quaternion[16];
        void FootTrace(int stage)
        {
            LegTraceMark(stage);          // (the measuring tool's legs: HumanoidBody.LegTrace; nothing unless a tool asks)
            if (!FootTraceOn || animator == null) return;
            if (footL == null) FindFeet();
            if (footL == null || footR == null) return;
            var inv = Quaternion.Inverse(animator.transform.rotation); footTrace[stage * 2] = inv * footL.rotation; footTrace[stage * 2 + 1] = inv * footR.rotation;
        }
        public Quaternion[] FootTraceCopy() => (Quaternion[])footTrace.Clone();
        float ballOver = 0.01f;          // how far the stand-in toe point stands over the ground when he stands (the figure's own metres; under it when negative)
        Vector3 ForeignFootLocal(Transform foot, Quaternion restTurn, float ahead, float down)
        {
            float rootS = Mathf.Max(0.0001f, animator.transform.lossyScale.y), footS = Mathf.Max(0.0001f, foot.lossyScale.y);
            return Quaternion.Inverse(restTurn) * (Vector3.forward * ahead + Vector3.down * down) * (rootS / footS);
        }
        // The sole points of a foreign figure whose skin cannot be read (a model imported without Read/Write: mesh.vertices throws): the heel under the ankle and the ball point, from the skeleton alone.
        SoleSet ForeignSoles()
        {
            if (!foreign || animator == null || animator.avatar == null) return null;
            if (footL == null) FindFeet();
            if (footL == null || footR == null) return null;
            var rest = new Dictionary<string, Quaternion>();
            foreach (var sb in animator.avatar.humanDescription.skeleton) rest[sb.name] = sb.rotation;
            Vector3 Heel(Transform foot)
            {
                Quaternion q = Quaternion.identity;
                for (var t = foot; t != null && t != animator.transform; t = t.parent) q = (rest.TryGetValue(t.name, out var r) ? r : t.localRotation) * q;
                float hs = Mathf.Max(0.5f, animator.humanScale), ankleUp = fAnkleRest >= 0f ? fAnkleRest / Mathf.Max(0.0001f, animator.transform.lossyScale.y) : 0.08f * hs;
                return ForeignFootLocal(foot, q, -0.03f * hs, ankleUp);
            }
            // (the sole under the ball point: as far under it as it stands over the ground, along its own down, which is the figure's)
            float under = ballOver * Mathf.Max(0.0001f, animator.transform.lossyScale.y) / Mathf.Max(0.0001f, footL.lossyScale.y);
            return new SoleSet { footL = Heel(footL), footR = Heel(footR), toesL = Vector3.down * under, toesR = Vector3.down * under };
        }

        static float standardHeight = -1f;
        // How tall our own adult body stands (its skin's box at rest), the height a foreign figure is brought to unless told otherwise.
        public static float StandardHeight
        {
            get
            {
                if (standardHeight < 0f) { var p = Prefab("Characters/Superhero_Male_FullBody"); standardHeight = p != null ? RestHeight(p) * p.transform.localScale.y : 0f; }
                return standardHeight;
            }
        }

        // The height of a figure's skin as it was bound (the meshes' own boxes, in the figure's frame): good for prefabs and instances alike, and no baking.
        public static float RestHeight(GameObject figure)
        {
            float lo = float.MaxValue, hi = float.MinValue; var rootInv = figure.transform.worldToLocalMatrix;
            foreach (var smr in figure.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null || smr.name == "Eyes" || smr.name.StartsWith("Eyebrows")) continue;
                var b = smr.sharedMesh.bounds; var m = rootInv * smr.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    float y = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))).y;
                    lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                }
            }
            return hi > lo ? hi - lo : 0f;
        }

        // `heightM` 0: brought to our own body's height; above 0: to that height; below 0: left at the size it was made.
        public static HumanoidBody CreateFrom(GameObject humanoidPrefab, Transform parent, float heightM = 0f)
        {
            if (humanoidPrefab == null || Clip("Idle_Loop") == null) return null;
            var srcAnim = humanoidPrefab.GetComponent<Animator>();
            if (srcAnim == null || srcAnim.avatar == null || !srcAnim.avatar.isValid || !srcAnim.avatar.isHuman) return null;          // (not a Humanoid: the import step has not run, or refused it)

            var go = Instantiate(humanoidPrefab, parent);
            go.name = "Body";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            if (heightM == 0f) heightM = StandardHeight;
            float own = RestHeight(go) * go.transform.localScale.y;          // (RestHeight is in the figure's own frame: its root's scale comes on top)
            bool ours = OnOurSkeleton(go.GetComponent<Animator>());
            float framesOff = ours ? OurLegFramesOff(go.GetComponent<Animator>()) : -1f;          // (as made: standing, before any clip)
            if (heightM > 0f && own > 0.2f)
            {
                float k = heightM / own;
                if (ours && ourHeadShare > 0.5f)
                {
                    var head = go.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head); float headUp = go.transform.InverseTransformPoint(head.position).y * go.transform.localScale.y;
                    if (headUp > 0.2f) k = Mathf.Clamp(heightM * ourHeadShare / headUp, k * 0.8f, k * 1.35f);
                }
                go.transform.localScale *= k;
            }

            var body = go.AddComponent<HumanoidBody>();
            body.foreign = true;
            body.build = BodyBuild.Male;
            body.animator = go.GetComponent<Animator>();
            body.animator.runtimeAnimatorController = null;
            body.animator.applyRootMotion = false;
            body.onOurs = ours; body.legFramesOff = framesOff; body.asOurs = ours && framesOff >= 0f && framesOff < 2f && ForeignAsOurs;
            if (body.asOurs && ForeignSolesOurs) { var so = body.SolesAsOurs(); if (so != null) { body.soleSet = so; body.solesOurs = true; } }          // (as made: standing, before any clip and before the root is sized)
            body.strideOwn = ours ? 1f : ForeignStride(body.animator); body.legWarp = ours ? 1f : ForeignLegWarp(body.animator);
            body.bodyDrop = ForeignFootIK ? ForeignBodyDrop(body.animator) * Mathf.Max(0.1f, go.transform.lossyScale.y) : 0f;          // (as made: standing, before any clip)
            var restAnkle = body.animator.GetBoneTransform(HumanBodyBones.LeftFoot); if (restAnkle != null) body.fAnkleRest = Mathf.Max(0f, restAnkle.position.y - go.transform.position.y);          // (as made: standing, before any clip)
            body.animator.cullingMode = AnimLod.On ? AnimatorCullingMode.CullCompletely : AnimatorCullingMode.CullUpdateTransforms;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) body.boneByName[t.name] = t;
            int most = -1;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = false;
                smr.quality = SkinQuality.Bone4;
                int n = smr.sharedMesh != null ? smr.sharedMesh.vertexCount : 0;
                if (n > most) { most = n; body.bodyRenderer = smr; }          // (the largest skin stands for "the body" where the system asks whether it is seen)
            }
            body.CalibrateBack();
            body.ForeignFootRest();          // (as made: standing, before any clip)
            using (CoreMarks.SpawnGraph.Auto()) body.BuildGraph();
            body.ForeignIkJobBegin();
            return body;
        }
    }
}
