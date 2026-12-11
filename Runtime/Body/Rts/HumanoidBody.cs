using Ancient.Core;
using System.Collections.Generic;
using Ancient.Combat;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A skinned human built from the free (CC0) Quaternius base characters and animated with the free Universal
    // Animation Library, both retargeted through Unity's Humanoid rig. Equipment is attached to its bones
    // (Bone(...)). Animation runs on a small playable graph: locomotion blended by real speed, with one-shot
    // actions (swings, hits, interactions) layered on top, so nothing needs an animator controller asset.
    public partial class HumanoidBody : MonoBehaviour
    {
        const string Dir = "Quaternius/";

        // ------------------------------------------------------------ shared assets

        static Dictionary<string, AnimationClip> clipsByName;
        static bool mixamoLoaded;
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();

        // Dev switch: draw people with the old procedural figure instead (for comparing speed).
        public static bool Disabled;

        public static bool Available => !Disabled && Prefab("Characters/Superhero_Male_FullBody") != null && Clip("Idle_Loop") != null;

        static GameObject Prefab(string path)
        {
            if (!prefabs.TryGetValue(path, out var p) || p == null) { using (CoreWatch.Watch("load body " + path, 60)) prefabs[path] = p = Resources.Load<GameObject>(Dir + path); }
            return p;
        }

        public static AnimationClip Clip(string name)
        {
            LoadClips();
            name = MocapSet.Resolve(name);          // (the MoCap Online samples' slots: Rts/HumanoidBody.MocapSet.cs)
            if (MeshyGapClips.Mapped(name, out var meshyClip)) { MeshyGapClips.Ensure(); if (clipsByName.ContainsKey(meshyClip)) name = meshyClip; }          // (the Meshy gap-fillers where they replace a mocap clip, only once imported: Rts/MeshyGapClips.cs)
            if (clipsByName.TryGetValue(name, out var clip)) return clip;
            if (ClipTableOn) { if (PackLoad(name)) clipsByName.TryGetValue(name, out clip); return clip; }          // (the packs as one table: Rts/HumanoidBody.ClipPacks.cs; below, the old chain of ANCIENT_CLIP_TABLE=0)
            if (MeshyGapClips.Has(name)) { MeshyGapClips.Ensure(); clipsByName.TryGetValue(name, out clip); }
            else if (GunClips.InGunFolder(name)) { GunClips.Ensure(); clipsByName.TryGetValue(name, out clip); }       // (the firearm clips are in a folder of their own, loaded the first time one is asked for)
            else if (Ual2Clips.Has(name)) { Ual2Clips.Ensure(); clipsByName.TryGetValue(name, out clip); }         // (so are the UAL2 clips: Rts/Ual2Clips.cs)
            else if (AnimSwaps.Has(name)) { AnimSwaps.EnsureMoves(); clipsByName.TryGetValue(name, out clip); }          // (and library 2's vault: Rts/AnimSwaps.cs)
            else if (TownsfolkClips.Has(name)) { TownsfolkClips.Ensure(); clipsByName.TryGetValue(name, out clip); }       // (and the Townsfolk strokes: Rts/TownsfolkClips.cs)
            else if (EverydayClips.Has(name)) { EverydayClips.Ensure(name); clipsByName.TryGetValue(name, out clip); }       // (and the owner's everyday packs, a folder each: Rts/EverydayClips.cs)
            else if (VillageLifeClips.Has(name)) { VillageLifeClips.Ensure(name); clipsByName.TryGetValue(name, out clip); }       // (MoCap Central's Village Life, a set at a time: Rts/VillageLifeClips.cs)
            else if (OwnMocapClips.Has(name)) { OwnMocapClips.Ensure(); clipsByName.TryGetValue(name, out clip); }         // (the owner's own capture: Rts/OwnMocapClips.cs)
            else if (MeleeMocap.Has(name)) { MeleeMocap.Ensure(name); clipsByName.TryGetValue(name, out clip); }         // (the melee mocap: Rts/MeleeMocap.cs)
            else if (CombatExtras.IsPackClip(name)) { CombatExtras.EnsurePack(); clipsByName.TryGetValue(name, out clip); }         // (the combat extras' polearm pair: Rts/CombatExtras.cs)
            else if (YummyPack.On && YummyPack.Has(name)) { YummyPack.Ensure(); clipsByName.TryGetValue(name, out clip); }         // (the bought sword-and-shield pack, a folder of its own: Rts/YummyPack.cs)
            else if (Ancient.Combat.LeaderMountClip.Has(name)) { RiderClips.Ensure(); clipsByName.TryGetValue(name, out clip); }         // (the horse pack's rider clips: Rts/RiderClips.cs)
            else if (CombatClips.Has(name)) { CombatClips.Ensure(name); clipsByName.TryGetValue(name, out clip); }         // (and the combat packs, a folder a family: Rts/CombatClips.cs)
            return clip;
        }

        static void LoadClips()
        {
            if (clipsByName == null)
            {
                clipsByName = new Dictionary<string, AnimationClip>();
                using var watch = CoreWatch.Watch("load the animation library", 60);
                foreach (var c in ClipLib.All(Dir + "Animations/AnimationLibrary_Unity_Standard"))
                {
                    if (c.name.StartsWith("__")) continue;
                    int bar = c.name.IndexOf('|');
                    clipsByName[bar >= 0 ? c.name.Substring(bar + 1) : c.name] = c;
                }
            }
            if (!mixamoLoaded)
            {
                // Optional Mixamo animations (never committed, see THIRD_PARTY.md): Assets/ThirdParty/Mixamo/Resources/Mixamo/<name>.fbx,
                // each named by its file (Work_Chop, Work_Mine, Work_Hammer ...) by the import settings. (The firearm clips are in the folder next to it, MixamoGuns:
                // Resources.LoadAll("Mixamo") does not reach them, GunClips.Ensure() loads them.)
                mixamoLoaded = true;
                using var watchMixamo = CoreWatch.Watch("load the Mixamo animations", 60);
                AddFolder("Mixamo");
            }
        }

        // The clips of one more Resources folder join the lookup (Rts/GunClips.cs asks for its own folder the first time a firearm clip is needed).
        internal static void AddClips(string folder)
        {
            LoadClips();
            AddFolder(folder);
        }

        static void AddFolder(string folder)
        {
            foreach (var c in ClipLib.All(folder))
            {
                if (c.name.StartsWith("__")) continue;
                int bar = c.name.IndexOf('|');                      // (the takes of a file of several, Life_Clips.fbx: "Armature|Life_Eat_Stand")
                clipsByName[bar >= 0 ? c.name.Substring(bar + 1) : c.name] = c;
            }
        }

#if UNITY_EDITOR
        // The lookup as the start-up preload left it, without asking for a lazy folder (the smoke section `gunclips`).
        internal static AnimationClip ClipLoaded(string name) { LoadClips(); return clipsByName.TryGetValue(name, out var clip) ? clip : null; }
        internal static void ForgetClips(IEnumerable<string> names) { LoadClips(); foreach (var n in names) clipsByName.Remove(n); }
#endif

        static Texture2D Tex(string name) => Resources.Load<Texture2D>(Dir + "Textures/" + name);

        static Material Lit(string key, System.Action<Material> make)
        {
            if (!materials.TryGetValue(key, out var m) || m == null)
            {
                m = Core.Prims.NewLit();
                make(m);
                materials[key] = m;
            }
            return m;
        }

        static Color Q(Color c) => new Color(Mathf.Round(c.r * 32f) / 32f, Mathf.Round(c.g * 32f) / 32f, Mathf.Round(c.b * 32f) / 32f, 1f);

        // ------------------------------------------------------------ the body

        public BodyBuild build;
        public Animator animator;
        public SkinnedMeshRenderer bodyRenderer, eyeRenderer, browRenderer;
        readonly Dictionary<string, Transform> boneByName = new Dictionary<string, Transform>();
        GameObject hair, beard;

        public Transform Bone(HumanBodyBones bone) => animator != null ? animator.GetBoneTransform(bone) : null;
        public bool GraphPlaying => graph.IsValid() && graph.IsPlaying();          // (the animation levels' census, Rts/PerfPlay.Anim.cs)

        public static HumanoidBody Create(Transform parent, BodyBuild build, Color skinTone, Color hairColor, HairStyle style, bool beard)
        {
            int band = ChildBodies.Take();                      // (a child's body: Rts/ChildBodies.cs; 0 an adult, and an adult's if the child's file is not there)
            var prefab = band > 0 ? Prefab(ChildBodies.PrefabPath(build, band)) : null;
            if (prefab == null) { band = 0; prefab = Prefab("Characters/" + (build == BodyBuild.Male ? "Superhero_Male_FullBody" : "Superhero_Female_FullBody")); }
            if (prefab == null || Clip("Idle_Loop") == null) return null;

            var go = Instantiate(prefab, parent);
            go.name = "Body";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var body = go.AddComponent<HumanoidBody>();
            body.childBand = band;
            body.Setup(build, skinTone, hairColor);
            body.SetHair(style, hairColor);
            body.SetBeard(beard, hairColor);
            body.CalibrateBack();                               // (standing as made: where a shield rides on the back, see HumanoidBody.Guard)
            using (CoreMarks.SpawnGraph.Auto()) body.BuildGraph();
            return body;
        }

        void Setup(BodyBuild b, Color skinTone, Color hairColor)
        {
            build = b;
            animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimLod.On ? AnimatorCullingMode.CullCompletely : AnimatorCullingMode.CullUpdateTransforms;          // (unseen: not evaluated at all; the old way kept the graph running when nobody looked, Rts/AnimLod.cs)

            foreach (var t in GetComponentsInChildren<Transform>(true)) boneByName[t.name] = t;
            foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = false;
                smr.quality = ShoulderFix.On ? SkinQuality.Bone4 : SkinQuality.Bone2;          // (four bones as the clothes over it are: ANCIENT_SHOULDER_FIX, Core/ShoulderFix.cs)
                if (smr.name == "Eyes") { eyeRenderer = smr; smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                else if (smr.name.StartsWith("Eyebrows")) { browRenderer = smr; smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                else { bodyRenderer = smr; ApplyElbowFix(smr); }          // (the elbow's weights spread over more rings: ANCIENT_ELBOW_FIX, HumanoidBody.ElbowFix.cs)
            }
            SetSkin(skinTone);
            if (eyeRenderer != null) eyeRenderer.sharedMaterial = Lit("eyes", m =>
            {
                m.mainTexture = Tex("T_Eye_Brown");
                SetSmooth(m, 0.85f);
            });
            SetBrows(hairColor);
        }

        static void SetSmooth(Material m, float v)
        {
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", v);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", v);          // (URP's Lit, Subura)
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        }

        // The skin texture, tinted a little toward the wanted tone (the textures are a warm tan).
        public void SetSkin(Color tone)
        {
            if (bodyRenderer == null || foreign) return;          // (a baked figure keeps its own surface: HumanoidBody.Foreign.cs)
            if (childBand > 0 && ChildSkin(tone)) return;          // (HumanoidBody.Child.cs)
            string sex = build == BodyBuild.Male ? "Male" : "Female";
            bool light = tone.grayscale > 0.62f;
            string tex = build == BodyBuild.Male ? $"T_Superhero_Male_{(light ? "Light" : "Dark")}_BaseColor" : $"T_Superhero_Female_{(light ? "Light" : "Dark")}_BaseColor";
            var tint = Q(Color.Lerp(Color.white, new Color(tone.r / 0.62f, tone.g / 0.45f, tone.b / 0.33f), 0.65f));
            tint = new Color(Mathf.Clamp01(tint.r), Mathf.Clamp01(tint.g), Mathf.Clamp01(tint.b), 1f);
            bool matte = PeopleMatte.On;
            bodyRenderer.sharedMaterial = Lit(PeopleMatte.Key($"skin|{sex}|{tex}|{tint}", matte), m =>
            {
                m.mainTexture = Tex(tex);
                m.color = tint;
                var n = Tex($"T_Superhero_{sex}_Normal");
                if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
                SetSmooth(m, PeopleMatte.Skin(matte));
                if (matte) { PeopleMatteMaterials.Dull(m, specular: true); PeopleMatteMaterials.Spec(m, PeopleDull.SkinSpec, PeopleDull.SkinSmooth); }          // (the sky's film off the skin, the sun's small glint kept; ANCIENT_PEOPLE_MATTE)
            });
        }

        void SetBrows(Color hairColor)
        {
            if (browRenderer == null) return;
            var c = Q(hairColor * 0.9f);
            { bool matte = PeopleMatte.On; browRenderer.sharedMaterial = Lit(PeopleMatte.Key("brow|" + c, matte), m => { m.color = c; SetSmooth(m, PeopleMatte.Brow(matte)); if (matte) { PeopleMatteMaterials.Dull(m); PeopleMatteMaterials.Spec(m, PeopleDull.HairSpec, PeopleDull.HairSmooth); } }); }
        }

        static string HairFile(HairStyle s) => s switch
        {
            HairStyle.Buzzed => "Hair_Buzzed",
            HairStyle.Parted => "Hair_SimpleParted",
            HairStyle.Long => "Hair_Long",
            HairStyle.Buns => "Hair_Buns",
            HairStyle.BuzzedFemale => "Hair_BuzzedFemale",
            HairStyle.Balding => "Hair_Balding",
            HairStyle.SlickBack => "Hair_SlickBack",
            HairStyle.Ponytail => "Hair_Ponytail",
            HairStyle.PonytailWoman => "Hair_Ponytail_2",
            HairStyle.Dreads => "Hair_Dreads",
            HairStyle.Mohawk => "Hair_Mohawk",
            HairStyle.Bob => "Hair_Bob",
            HairStyle.LongDreads => "Hair_LongDreads",
            _ => null,
        };

        // Hair and beards are skinned to the head bone in their own files; re-bind them to this body's skeleton.
        GameObject Attach(string file, Color color)
        {
            var prefab = Prefab("Hair/" + file);
            if (prefab == null) return null;
            var inst = Instantiate(prefab, transform);
            inst.name = file;
            var smr = inst.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (smr == null) { Destroy(inst); return null; }
            var bones = smr.bones;
            var mine = new Transform[bones.Length];
            for (int i = 0; i < bones.Length; i++) mine[i] = bones[i] != null && boneByName.TryGetValue(bones[i].name, out var t) ? t : null;
            smr.bones = mine;
            smr.rootBone = boneByName.TryGetValue("root", out var root) ? root : null;
            smr.transform.SetParent(transform, false);
            smr.updateWhenOffscreen = false;
            smr.quality = ShoulderFix.On ? SkinQuality.Bone4 : SkinQuality.Bone2;          // (four bones as the clothes over it are: ANCIENT_SHOULDER_FIX, Core/ShoulderFix.cs)
            if (childBand > 0) ChildHair(smr);          // (enlarged about the head joint to the child's head: HumanoidBody.Child.cs)
            var c = Q(color);
            string tex = file == "Hair_Long" || file == "Hair_Buns" || file == "Hair_Ponytail_2" || file == "Hair_Bob" ? "T_Hair_2_BaseColor" : "T_Hair_1_BaseColor";          // (each piece's own texture, as its FBX names it)
            bool matteHair = PeopleMatte.On;
            smr.sharedMaterial = Lit(PeopleMatte.Key($"hair|{tex}|{c}" + (Ancient.Data.HairTint.On ? "|w" : ""), matteHair), m =>
            {
                m.mainTexture = Tex(tex);
                m.color = Ancient.Data.HairTint.Tint(c, Ancient.Data.HairTint.On);          // (brightened for the grey texture; warm keeps a pale colour's hue: Data/HairTint.cs)
                SetSmooth(m, PeopleMatte.Hair(matteHair));
                if (matteHair) { PeopleMatteMaterials.Dull(m); PeopleMatteMaterials.Spec(m, PeopleDull.HairSpec, PeopleDull.HairSmooth); }
            });
            if (smr.sharedMaterials.Length > 1) { var all = smr.sharedMaterials; for (int i = 1; i < all.Length; i++) all[i] = all[0]; smr.sharedMaterials = all; }          // (a piece of two parts, Hair_LongDreads: one hair material on both)
            if (inst != smr.gameObject) Destroy(inst);   // the file's own (unused) armature
            return smr.gameObject;
        }

        public void SetHair(HairStyle style, Color color)
        {
            if (foreign) return;
            if (hair != null) Destroy(hair);
            hair = null;
            string file = HairFile(style);
            if (file != null) hair = Attach(file, color);
            SetBrows(color);
        }

        public void SetBeard(bool on, Color color)
        {
            if (foreign) return;
            if (beard != null) Destroy(beard);
            beard = on ? Attach("Hair_Beard", color) : null;
            beardStyle = on ? BeardStyle.Full : BeardStyle.None;
        }

        public void ShowHair(bool show) { if (hair != null) hair.SetActive(show); }
        public bool HasBeardObject => beard != null;
        public GameObject HairObject => hair;                  // the hair and the beard as drawn now (the modelled clothes put them away: Rts/EquipClothes.cs)
        public GameObject BeardObject => beard;
        public IEnumerable<Renderer> HairRenderers()
        {
            if (hair != null) foreach (var r in hair.GetComponentsInChildren<Renderer>(true)) yield return r;
            if (beard != null) foreach (var r in beard.GetComponentsInChildren<Renderer>(true)) yield return r;
        }
        public void ShowBeard(bool show) { if (beard != null) beard.SetActive(show); }

        // ------------------------------------------------------------ animation

        PlayableGraph graph;
        AnimationLayerMixerPlayable layers;
        AnimationMixerPlayable loco;
        float speedNow, smoothSpeed;
        bool mounted;

        // The one-shot actions available, upper body unless noted.
        static readonly string[] BaseActionClips = { "Sword_Attack", "Hit_Chest", "Hit_Head", "Interact", "Punch_Cross", "Punch_Jab", "Punch_Enter", "PickUp_Table", "Spell_Simple_Shoot", "Roll", "Death01", "Work_Chop", "Work_Mine", "Work_Hammer", "Work_Pick", "Work_Reap", "Work_Forage" };
        // Mixamo sword-and-shield moves, when added. The short attacks suit the swing times; the long, slow ones are left out.
        public static readonly string[] SwordAttacks = { "Sword_Attack2", "Sword_Attack3", "Sword_Attack4", "Sword_Slash1", "Sword_Slash3", "Sword_Slash5" };
        public static readonly string[] SwordHits = { "Sword_Impact1", "Sword_Impact2", "Sword_Impact3" };
        public static readonly string[] SwordDeaths = { "Sword_Death1", "Sword_Death2" };
        // Idle variants, played now and then by someone standing about (see TickIdles): for people at rest, and for fighters at the ready.
        public static readonly string[] CivilIdles = { "Idle_Breathing", "Idle_Neutral", "Idle_Calm2", "Idle_Happy", "Idle_Calm" };
        public static readonly string[] FighterIdles = { "Idle_Offensive" };
        // An archer's own: the bow held at rest, looking about and checking the bow; drawing and loosing; wounds; deaths. The spear's thrust.
        public static readonly string[] BowIdles = { "Bow_IdleLook", "Bow_IdleExamine" };
        public static readonly string[] BowShot = { "Bow_Draw", "Bow_Recoil" };
        public static readonly string[] BowHits = { "Bow_ReactFront", "Bow_ReactHead" };
        public static readonly string[] BowDeaths = { "Bow_Death1", "Bow_Death2" };
        public static readonly string[] SpearThrusts = { "Stab_Bayonet" };
        // The leader's own melee clips (tools/blender/make_melee_clips.py, docs/MELEE_FEEL.md): the axe, the falx, the spear's sweep and the gladius' stab, and a signature finisher for each people.
        public static readonly string[] MeleeClips = { "Melee_AxeDiag", "Melee_AxeSweep", "Melee_AxeOverhead", "Melee_FalxCleave", "Melee_FalxBack", "Melee_FalxOverhead", "Melee_SpearSweep", "Melee_Stab", "Melee_Thrust", "Melee_Punch", "Melee_RomeFinisher", "Melee_CeltsFinisher", "Melee_CarthageFinisher", "Melee_DacianFinisher" };
        // The poses of street life, from the Quaternius library the body already plays (HumanoidBody.Pose): talking, sitting, a hand raised, kneeling.
        public static readonly string[] TownClips = { "Idle_Talking_Loop", "Sitting_Enter", "Sitting_Idle_Loop", "Sitting_Exit", "Sitting_Talking_Loop", "Spell_Simple_Enter", "Spell_Simple_Idle_Loop", "Spell_Simple_Exit", "Fixing_Kneeling", "Crouch_Idle_Loop", "Crouch_Fwd_Loop", "Dance_Loop", "Idle_Torch_Loop",
                                                         "Life_Eat_Stand", "Life_Eat_Sit", "Life_Drink", "Life_Sit_Drink", "Life_Sit_Laugh", "Life_Dice", "Life_Haggle", "Life_Pray_Kneel", "Life_Cheer", "Life_Play_Lyre", "Life_Play_Flute", "Life_Wash_Face", "Life_Sit_Rest" };          // (the second line: the clips of the townspeople's day, tools/blender/make_life_clips.py, Rts/LifePoses.cs)
#if UNITY_EDITOR
        internal static void ForgetActionList() { actionClips = null; }          // (the smoke section workerstf switches the work set on after the list was made)
#endif
        static string[] actionClips;
        static string[] ActionClips
        {
            get
            {
                if (actionClips != null) return actionClips;
                var all = new List<string>(BaseActionClips);
                foreach (var set in new[] { SwordAttacks, SwordHits, SwordDeaths, new[] { "Sword_PowerUp", "Sword_Kick", "Loco_Jump", "Sword_Block", "Sword_BlockIdle", "Sword_Draw", "Sword_Sheath" }, CivilIdles, FighterIdles, BowIdles, BowShot, BowHits, BowDeaths, SpearThrusts, MeleeClips, TownClips, ChildrenGamesRules.Clips })
                    foreach (var n in set) if (Clip(n) != null) all.Add(n);
                HitSideList(all);          // (the wound's copies by the side of the blow: Rts/HumanoidBody.HitSide.cs)
                if (ClipTableOn) { PackActions(all); return actionClips = all.ToArray(); }          // (every pack's names from the one table: Rts/HumanoidBody.ClipPacks.cs; below, the old list of ANCIENT_CLIP_TABLE=0)
                all.AddRange(Ancient.Combat.LeaderMountClip.All);                  // (the horse pack's two mounts, listed without loading and whatever the switch says: Rts/RiderClips.cs)
                all.AddRange(OwnMocapClips.All);                  // (the owner's own jab and guard, listed without loading and whatever the switch says: a run that turns ANCIENT_OWN_JAB on after the bodies are made still plays them)
                if (Ual2Clips.On) all.AddRange(Ual2Clips.Wired);                  // (listed without loading: the file is read the first time one of them plays, Rts/Ual2Clips.cs)
                if (TownsfolkClips.On) all.AddRange(TownsfolkClips.ClipNames());
                if (TownsfolkClips.On && TownsfolkClips.WorkOn) all.AddRange(TownsfolkClips.WorkNames);                  // (the work set: 26 more, only when asked for, ANCIENT_TF_WORK)                  // (listed without loading, like the UAL2 clips)
                EverydayClips.AddActions(all);                  // (the owner's everyday packs, listed without loading: Rts/EverydayClips.cs)
                VillageLifeClips.AddActions(all);               // (Village Life, listed without loading: Rts/VillageLifeClips.cs)
                MocapSet.AddActions(all);                                                         // (the MoCap set's fidgets, talks and deaths: Rts/HumanoidBody.MocapSet.cs)
                MeleeMocap.AddActions(all);                                                       // (the melee mocap's deaths, wounds, parries and throws: Rts/MeleeMocap.cs)
                CombatExtras.AddActions(all);                                                     // (the polearm pair, the shield bash and charge: Rts/CombatExtras.cs)
                MeshyGapClips.AddActions(all);                                                    // (the Meshy gap clips that replace nothing: Rts/MeshyGapClips.cs)
                SkillCastClip.AddActions(all);                                                    // (Sword_Cast for the shield-wall skill: Rts/SkillCastClip.cs)
                AnimSwaps.AddActions(all);                                                        // (the swaps of clips from the owner's packs, listed without loading: Rts/AnimSwaps.cs)
                PackAttacks.AddActions(all);                                                      // (the bought pack's sword attacks, Combat/PackAttacks.cs)
                YummyEmotes.AddActions(all);                                                      // (the bought pack's heal loop, taunts and emote loop: Rts/YummyEmotes.cs)
                YummyPack.AddActions(all);                                                        // (the bought pack's wounds, block impacts and turns, listed without loading: Rts/YummyPack.cs)
                CombatClips.AddActions(all);                                                      // (the combat packs' blows, wounds, deaths and idle variants, listed without loading: Rts/CombatClips.cs)
                if (Ual2Clips.On && Ancient.Combat.Ual2Sword.On) all.AddRange(Ancient.Combat.Ual2Sword.AllClips());          // (the sword set's blows and recoveries, when the owner has switched it on: ANCIENT_UAL2_SWORDSET=1)
                return actionClips = all.ToArray();
            }
        }

        // Is the clip listed in the action layers of the bodies made (the UAL2 sword set's only when ANCIENT_UAL2_SWORDSET=1 was set at the start)?
        public static bool IsListed(string clip) => System.Array.IndexOf(ActionClips, clip) >= 0;

        // A random one of these, if any have been added.
        public static string Any(string[] names)
        {
            int have = 0;
            foreach (var n in names) if (Clip(n) != null) have++;
            if (have == 0) return null;
            int pick = Random.Range(0, have);
            foreach (var n in names) if (Clip(n) != null && pick-- == 0) return n;
            return null;
        }

        void BuildGraph()
        {
            graph = PlayableGraph.Create("Body " + name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "anim", animator);

            layers = AnimationLayerMixerPlayable.Create(graph, 4);          // (the loops, the whole-body actions, the upper-body actions, and the additive reactions: HumanoidBody.Additive)
            loco = BuildLoco();                                   // the legs: see HumanoidBody.Gait
            graph.Connect(loco, 0, layers, 0);
            layers.SetInputWeight(0, 1f);
            BuildActions();                                       // one-shots: see HumanoidBody.Actions

            output.SetSourcePlayable(layers);
            graph.Play();
            CaptureRideRest();
            NoteStandingHips();
        }

        void OnDestroy()
        {
            ParkGone();
            if (graph.IsValid()) graph.Destroy();
        }

        public void SetMounted(bool on) { mounted = on; }

        // ---- riding: the upper body keeps its idle animation while the legs are set astride the horse

        Transform[] rideBones;          // thigh L, thigh R, calf L, calf R
        static readonly Quaternion[] RideDeltas = { Quaternion.Euler(-72f, 0f, -16f), Quaternion.Euler(-72f, 0f, 16f), Quaternion.Euler(78f, 0f, 0f), Quaternion.Euler(78f, 0f, 0f) };
        Quaternion[] rideRest;          // their rest rotations relative to the body root

        void CaptureRideRest()
        {
            rideBones = new[] { Bone(HumanBodyBones.LeftUpperLeg), Bone(HumanBodyBones.RightUpperLeg), Bone(HumanBodyBones.LeftLowerLeg), Bone(HumanBodyBones.RightLowerLeg) };
            rideRest = new Quaternion[4];
            for (int i = 0; i < 4; i++) rideRest[i] = Quaternion.Inverse(transform.rotation) * rideBones[i].rotation;
        }

        // ---- tool work: chopping, mining and hammering swing the arms and lean the back over the walk or idle pose

        Ancient.Combat.WorkKind workKind;
        float workT, workLen;

        // `from` (0 to 1) starts the swing part of the way in: the founder's hand work lifts the tool during the wind-up (HoldWork) and the blow comes down from there.
        public void PlayWork(Ancient.Combat.WorkKind kind, float seconds, float from = 0f)
        {
            if (mounted) return;
            // A real animation if one has been dropped in (Mixamo), otherwise the built-in swing.
            string clip = kind == Ancient.Combat.WorkKind.Chop ? "Work_Chop" : kind == Ancient.Combat.WorkKind.Mine ? "Work_Mine" : "Work_Hammer";
            if (Clip(clip) != null && Play(clip, seconds)) { workLen = 0f; return; }
            workKind = kind; workFrom = Mathf.Clamp01(from); workT = workFrom * seconds; workLen = seconds;
            workEnv0 = from > 0f ? holdEnv : 0f;
            holdEnv = 0f;                                       // the swing is drawn from here; the wind-up pose picks up again when it is over
        }

        // The tool held up in the wind-up of the founder's hand work: `windup` 0 (tool low, ready) to 1 (overhead), set every frame by the rhythm;
        // `None` puts it down (the pose fades out). A swing that is playing is drawn instead, and the next one starts from where the arm is (WorkRaiseAt).
        Ancient.Combat.WorkKind holdKind;
        float holdWind, holdEnv, workFrom, workEnv0;
        bool holding;
        public void HoldWork(Ancient.Combat.WorkKind kind, float windup)
        {
            if (kind == Ancient.Combat.WorkKind.None || kind == Ancient.Combat.WorkKind.Forage) { holding = false; LowerKeyed(); return; }
            if (RaiseKeyed(kind, windup)) { holding = false; return; }       // a work with its own clip winds up through it (HumanoidBody.Work)
            holdKind = kind; holdWind = Mathf.Clamp01(windup); holding = true;
        }
        public bool HoldingWork => holding || holdEnv > 0.01f || raisingKeyed;

        // When in the swing the tool reaches the top of its lift (a fraction of it): where a blow struck at full wind-up begins.
        public static float WorkRaiseAt(Ancient.Combat.WorkKind kind) => KeyedAt(kind, true) ?? (kind == Ancient.Combat.WorkKind.Mine ? 0.5f : 0.42f);

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        public static float StrikeReach = 40f;     // degrees forward the arms are held at the moment of the blow

        // When in the swing the tool lands (a fraction of it): the end of the fast downstroke below.
        public static float WorkBlowAt(Ancient.Combat.WorkKind kind) => KeyedAt(kind, false) ?? (kind == Ancient.Combat.WorkKind.Mine ? 0.62f : 0.54f);

        void ApplyWork()
        {
            workT += Time.deltaTime;
            float u = workT / workLen;
            if (u >= 1f) { workLen = 0f; leftWorkGrip = 0f; return; }

            // Lift (0 = tool down, 1 = overhead): a slow raise, a fast strike, a short recovery.
            bool pick = workKind == Ancient.Combat.WorkKind.Mine;
            float raise = pick ? 0.5f : 0.42f, strike = pick ? 0.62f : 0.54f;
            float lift = u < raise ? Smooth(u / raise)
                       : u < strike ? 1f - 1.15f * Mathf.Pow((u - raise) / (strike - raise), 2f)
                       : Mathf.Lerp(-0.15f, 0f, Smooth((u - strike) / (1f - strike)));
            // (a swing that starts part of the way in, from a wind-up already under way, begins from the pose the wind-up had)
            float env = Mathf.Lerp(workEnv0, 1f, Smooth((u - workFrom) / 0.12f)) * Smooth((1f - u) / 0.12f);
            PoseWork(workKind, lift, env);
        }

        // The tool held up: the wind-up pose, drawn when no swing is. It comes in and goes out gently, so a swing's end and the next wind-up meet without a jump.
        void ApplyHold()
        {
            holdEnv = Mathf.MoveTowards(holdEnv, holding ? 1f : 0f, Time.deltaTime * 4f);
            if (holdEnv <= 0.001f) return;
            PoseWork(holdKind, Smooth(holdWind), holdEnv);
        }

        void PoseWork(Ancient.Combat.WorkKind kind, float lift, float env)
        {
            bool pick = kind == Ancient.Combat.WorkKind.Mine;
            Vector3 right = transform.right;
            if (kind == Ancient.Combat.WorkKind.Hammer)
            {
                // One hand drives the hammer from the elbow and wrist; the other reaches out to hold the work steady. The back bends a little
                // over the work and comes up with each blow.
                float up = Mathf.Max(lift, 0f);
                Rotate(HumanBodyBones.RightUpperArm, right, -(34f * up + 44f) * env);
                Rotate(HumanBodyBones.RightLowerArm, right, -(70f * up + 38f) * env);
                Rotate(HumanBodyBones.LeftUpperArm, right, -50f * env);
                Rotate(HumanBodyBones.LeftLowerArm, right, -42f * env);
                float bend = Mathf.Lerp(14f, 5f, up) * env;
                Rotate(HumanBodyBones.Spine, right, bend * 0.5f);
                Rotate(HumanBodyBones.Chest, right, bend * 0.5f);
                return;
            }
            float arm = (pick ? 140f : 150f) * lift + StrikeReach;       // the blow lands out in front, at working height, not at the feet
            // Lean into the blow: back and hips bend forward as the tool comes down, straighten as it rises.
            float lean = Mathf.Lerp(pick ? 26f : 20f, -8f, Mathf.Clamp01(lift)) * env;
            Rotate(HumanBodyBones.Spine, right, lean * 0.5f);
            Rotate(HumanBodyBones.Chest, right, lean * 0.5f);
            Rotate(HumanBodyBones.RightUpperArm, right, -arm * env);
            Rotate(HumanBodyBones.RightLowerArm, right, -(30f * lift + 12f) * env);
            Rotate(HumanBodyBones.LeftUpperArm, right, -arm * 0.85f * env);
            Rotate(HumanBodyBones.LeftLowerArm, right, -(30f * lift + 12f) * env);
            ReachSecondHand(env);                                           // both hands on the shaft (see HumanoidBody.Reach)
        }

        // A cinematic holds the neck and the head of its people to the clip (Rts/Story/Talk/CineStage.cs): no lean, glance, run feel or reaction spring turns them while it plays.
        public static bool CineCalmOn = Switches.Bool("ANCIENT_CINE_CALM", true, false);
        public bool CineCalm;

        void Rotate(HumanBodyBones id, Vector3 axis, float degrees)
        {
            if (CineCalm && CineCalmOn && (id == HumanBodyBones.Head || id == HumanBodyBones.Neck)) return;
            if (trunkDefer && TrunkAdd(id, axis, degrees)) return;          // (the trunk solver's ledger, HumanoidBody.Solvers)
            var b = Bone(id);
            if (b != null) b.rotation = Quaternion.AngleAxis(degrees, axis) * b.rotation;
        }

        // The dev tools' stand-in for a camera that renders (a batch run does not, and no renderer is then seen): the lab says which bodies its frustum holds.
        public static bool UseLabSeen;
        public bool seenByLab;

        public bool RagdollHold;

        void LateUpdate()
        {
            using var __perf = CoreMarks.BodyLateUpdate.Auto();
            if (RagdollHold) return;                            // (a body in physics: Combat/RagdollDeath.cs)
            LodHold();                                          // a held frame keeps the figure where its pose was worked out: Rts/HumanoidBody.Lod.cs
            if (!lodPose) return;                               // (the animator did not run this frame: nothing to fix up, and the fix-ups would pile up on the old pose; Rts/HumanoidBody.Lod.cs)
            FootTrace(0);
            LatePasses();                                       // the four passes of fix-ups: trunk, legs, arms and props, own eyes (Rts/HumanoidBody.Passes.cs)
            ForearmTwistSlew();                                 // a forearm's twist is paid out, not jumped (ANCIENT_FOREARM_TWIST): see HumanoidBody.ForearmTwist
            ShieldRollFinal();                                  // a round board turned to the hand that now holds it (ANCIENT_SHIELD_ROLL): see HumanoidBody.GripFloor
            RideArmsEase();                                     // the arms come over to the rider's (or back) in a moment, not a frame (ANCIENT_MOUNT_EASE, HumanoidBody.RideSeat.cs)
            if (RideSeatEase >= 0f) { RideSeatEased(); return; }   // getting on or off: the legs part of the way astride (ANCIENT_MOUNT_EASE, HumanoidBody.RideSeat.cs)
            if (!mounted || rideBones == null) return;
            ApplyRideFollow();                                  // the seat goes with the horse's back: see HumanoidBody.Ride
            var deltas = RideDeltas;
            // Thighs first (they carry the calves with them), then the calves in the thighs' new frame.
            for (int i = 0; i < 2; i++) rideBones[i].rotation = transform.rotation * deltas[i] * rideRest[i];
            for (int i = 2; i < 4; i++) rideBones[i].rotation = rideBones[i - 2].rotation * Quaternion.Inverse(rideRest[i - 2]) * deltas[i] * rideRest[i] ;
            ApplyRideLife();                                    // the trunk goes with the horse (ANCIENT_RIDER_LIFE): see HumanoidBody.RideLife
        }

        // ---- idle variants: someone standing about does something different now and then (shifts, breathes, looks round)

        float idleStill, nextIdleAt = -1f;
        string lastIdle;
        public static bool IdleVariants = true;
        public bool PlayingIdleVariant => idlePlaying;
        public string LastIdleVariant => lastIdle;

        // Called every frame. After a while of standing still (a different while for each body, so a crowd does not move as one) one of the
        // idle variants plays once; moving off, or being struck, cuts it short.
        void TickIdles(float metersPerSecond, float dt)
        {
            if (idlePlaying && metersPerSecond > 0.25f) EaseOutIdle(0.35f);       // off it goes: ease out
            if (idleHoldUntil > 0f) IdleHoldTick();
            bool still = IdleVariants && !mounted && metersPerSecond <= 0.15f && !AnyAction && workLen <= 0f && !holding;
            if (!still) { idleStill = 0f; nextIdleAt = -1f; return; }
            idleStill += dt;
            if (nextIdleAt < 0f) nextIdleAt = (IdleRoles.On ? IdleRoles.FirstGap(IdleSeed) : Random.Range(3f, 14f)) * FolkGap;          // (a restless townsman fidgets sooner: HumanoidBody.Folk)
            if (idleStill < nextIdleAt) return;
            idleStill = 0f;
            nextIdleAt = (IdleRoles.On ? IdleRoles.NextGap(IdleSeed, idleCount) : Random.Range(8f, 24f)) * FolkGap;
            string clip = null;
            if (IdleRoles.On) clip = IdleRoles.VariantFor(idleRole, stance, IdleSeed, idleCount++, lastIdle);          // (the role's own list, in an order from the unit's number: Rts/IdleRoles.cs)
            else
            {
                var set = stance == Stance.Sword ? FighterIdles : stance == Stance.Bow ? BowIdles : CivilIdles;
                for (int tries = 0; tries < 4 && (clip == null || clip == lastIdle); tries++) clip = Any(set);
            }
            clip = CombatIdle(clip);                              // (a body standing in a weapon's own stance plays that stance's variants: HumanoidBody.CombatLoco)
            if (clip == null) return;
            if (PlayIdle(clip)) { lastIdle = clip; IdleHold(clip); }          // (a short loop is kept up a while: HumanoidBody.Mood)
        }

        // Walks, jogs or sprints at `metersPerSecond`, standing when still. Call every frame.
        public void Move(float metersPerSecond, float dt)
        {
            if (!graph.IsValid()) return;
            drivenFrame = Time.frameCount;
            if ((AnimLod.On || lodSliced || lodEpoch != AnimLod.Epoch) && !LodGate(ref dt)) return;          // (a frame between two worked-out poses of a body at a lower level: Rts/HumanoidBody.Lod.cs)
            // Walking off from the work: out of its stance at once (but not for the step that brought him to it).
            movingFor = metersPerSecond > 0.3f ? movingFor + 1 : 0;
            if (movingFor >= 3 && InWork && fullCh.hold) EndWork(0.2f);
            TickUal2Work();                                       // (work by hand with a UAL2 clip, Rts/HumanoidBody.Ual2.cs)
            Advance(metersPerSecond, dt, true);
        }

        void Advance(float metersPerSecond, float dt, bool idles)
        {
            dt *= LocalTime;                                      // the body's own clock (HumanoidBody.Phased): held still or slowed for a moment at a blow
            if (idles) TickIdles(metersPerSecond, dt);
            speedNow = metersPerSecond;
            sinceMove = metersPerSecond > FeetMoveSpeed ? 0f : sinceMove + dt;
            L2TurnTick(metersPerSecond, dt);                      // a standing body turns at a man's rate behind the unit's facing: see HumanoidBody.Loco2
            Loco(metersPerSecond, dt);                            // the legs: see HumanoidBody.Gait
            NpcLeanTick(dt);                                      // soldiers and townsfolk lean into a start, a stop and a turn (ANCIENT_NPC_LEAN): see HumanoidBody.NpcLean

            TickActions(dt);                                      // one-shots: see HumanoidBody.Actions
        }

        public float CurrentSpeed => smoothSpeed;

        // Dev: stop evaluating this body's animation (for finding what costs frame time).
        public void Freeze(bool frozen) { if (!graph.IsValid()) return; if (frozen) graph.Stop(); else graph.Play(); }
    }
}
