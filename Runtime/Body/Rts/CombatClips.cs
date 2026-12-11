using System.Collections.Generic;
using Ancient.Core;
using Ancient.Data;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    public enum CombatFamily { None = 0, Bow = 1, Shield = 2, Axe = 3, GreatSword = 4, Spear = 5, SwordSide = 6 }

    // The combat clips of the owner's Mixamo packs (2026-11-11: Pro Longbow, Longbow Aiming, Longbow Locomotion, Pro Sword and Shield, Pro Melee Axe, Great Sword; private repository only, see THIRD_PARTY.md
    // and docs/plans/anim-combat-findings.md). Each family is a Resources folder of its own beside the older Mixamo clips (Assets/ThirdParty/Mixamo/Resources/MixamoBow, MixamoShield, MixamoAxe, MixamoGreatSword),
    // read the first time one of its clips is asked for (as GunClips and Ual2Clips are: nothing is loaded at the start of a game, and a game without an axeman never reads the axe folder). The family
    // switches (ANCIENT_ANIM_BOW, _SHIELD, _AXE, _GREATSWORD, _SPEAR, _SWORDSIDE) were retired on 2026-11-24, all on. A fifth folder, MixamoSwordSide (the sword-and-shield pack again, in its own facing), has its tables in CombatClips.SwordSide.cs.
    // The bow and shield folders are imported as the older Mixamo clips are (each clip turned to where its own first pose faces, which is what the older clips they play beside were given); the axe and great
    // sword folders keep the facing the pack was made with (Editor/ThirdPartyImport.AuthoredFacing): the fighter stands side-on to the foe ahead of him, 40 degrees with the axe and 10 with the great sword, a
    // walk to the left goes to the left and every blow is struck ahead.
    // Every number below was measured on the game's own body by Editor/CombatClipReport.cs (the way a loop travels and its pace from the root's travel, checked against the planted foot; the heel from the
    // ankle's height; a blow's contact where the weapon's tip is nearest a chest 1.4 m ahead). Animation is local to a machine: nothing here touches the wire, a save or the hit resolution's numbers; a blow
    // still lands `strikeDelay` after the swing begins, and that delay is the played clip's own contact (Combat/BodyVisuals.Combat.cs).
    public static partial class CombatClips
    {
        // (spearmen walk and run on the rifle pack's two-handed carry (no shield) or the sword pack's guarded walk (with one); Rts/HumanoidBody.SpearCarry.cs)
        public static bool SpearTwoOn = Switches.Bool("ANCIENT_ANIM_SPEAR_2H", false, false);    // two-handed spearmen take the rifle pack's carry too (default off: they keep their old walk and hold; spear-and-shield men are not affected)

        public static string Folder(CombatFamily f) => f == CombatFamily.Bow ? "MixamoBow" : f == CombatFamily.Shield ? "MixamoShield" : f == CombatFamily.Axe ? "MixamoAxe" : f == CombatFamily.GreatSword ? "MixamoGreatSword" : f == CombatFamily.SwordSide ? "MixamoSwordSide" : null;

        public static float SpearReadySeconds = 2f;                                    // after a blow or a wound a spearman is in his fight again, on the old legs, this long
        public static float ShareRate = 5f, RingRate = 8f, HeadingRate = 10f;          // per second: a set coming in and going out, its loops changing, the way he goes followed
        public static float BraceRate = 3.5f;                                          // per second: a set's second standing loop (the crouch behind the shield) coming in and going out
        public static float ReadySeconds = 8f;                                         // how long after his last blow or wound an axeman keeps his fighting stance (a falxman: HumanoidBody.FalxFightSeconds, after which the falx goes back across his shoulder)
        // The falx in the great sword's hold: the right fist this far along the haft from its butt (it is carried at 0.7, the middle of the haft, which the pack's blows would swing by its middle), the left a
        // hand's breadth and a half under it, where the leader's own falx clips have it.
        public const float FalxPackSlide = 0.56f;

        // A loop: the way it travels in the body's own frame (degrees, positive to the right), its pace (m/s at body scale 1), where its left heel comes down (0..1), and how far the body is turned
        // against its unit for it to travel the way the unit goes (the bow's back-steps: the archer backs away side-on).
        public sealed class Dir
        {
            public readonly string name; public readonly float heading, pace, down, yaw;
            public Dir(string name, float heading, float pace, float down, float yaw = 0f) { this.name = name; this.heading = heading; this.pace = pace; this.down = down; this.yaw = yaw; }
        }

        // A set of loops for the legs (HumanoidBody.CombatLoco).
        public sealed class LocoSet
        {
            public CombatFamily family;
            public string idle;                 // the standing loop, or null: the stance's own
            public Dir[] walk = new Dir[0], run = new Dir[0];
            public float walkPace, runPace;     // the paces between which the walks give way to the runs
            public float maxSpeed;              // above this pace (m/s at scale 1) the stance's own loops take over; 0: never
            public bool directional;            // its loops step the way he goes: the legs are not turned by hand under them (HumanoidBody.Strafe)
            public string[] variants;           // the idle variants of a body that stands in it (whole-body clips of the family), or null
            public float turn;                  // the whole set turned by this against its unit (degrees, positive to the right): one number for a pack whose stance is more side-on than wanted (CombatClips.SwordSide.cs)
            public float maxCadence = 1.7f;     // how many times its own cadence a loop may be turned over for the pace asked of it (the leader behind his guard steps at 2 m/s on strafes made for 1.1 to 1.3)
            public float turnMoving = 1f;       // how much of that turn is kept while he steps (0: the turn is the standing stance's alone, his steps are in the pack's own facing)
            public string brace;                // a second standing loop, taken while the body asks for it (HumanoidBody.SetCombatBrace: the crouch behind the shield), or null
            public Dir[] guard = new Dir[0];    // a second walking ring taken in place of `walk` while his shield is up (the pack's `_defense` strafes), or empty
            public bool lurch;                  // its loops are given their uneven travel back where one was measured (CombatClips.Lurch.cs); false: carried evenly
        }

        // ---- the bow (the clips' own frame: the bow arm points 83 degrees to the left of the body, which BowRig turns to the mark)
        // The leader walking with the bow drawn: the four aim walks, picked by the way he goes under the turned body. No run: over a walk his own legs take over.
        public static readonly LocoSet BowAim = new LocoSet
        {
            family = CombatFamily.Bow, directional = true, walkPace = 1.2f, maxSpeed = 2.6f,
            walk = new[] { new Dir("Bow_AimWalkFwd", -73f, 1.11f, 0.29f), new Dir("Bow_AimWalkRight", 23f, 1.43f, 0.18f), new Dir("Bow_AimWalkBack", 107f, 0.90f, 0.19f), new Dir("Bow_AimWalkLeft", -165f, 1.46f, 0.28f) },
        };
        // An archer stepping back from a foe he faces: the pack's walk and run backwards, the body turned side-on (the bow side to the foe) as far as each clip is.
        public static readonly LocoSet BowBack = new LocoSet
        {
            family = CombatFamily.Bow, walkPace = 0.92f, runPace = 2.9f, maxSpeed = 4.6f,
            walk = new[] { new Dir("Bow_WalkBack", 116f, 0.92f, 0.22f, 64f) },
            run = new[] { new Dir("Bow_RunBack", 146f, 2.9f, 0.40f, 34f) },
        };

        // ---- sword and shield: the pack's walk backwards for a man who backs away behind his sword (it was the forward walk played in reverse), and for a soldier its guarded walk forward. That walk
        // (Sword_Walk, in the project since the first pack) was left out as "a shuffle whose foot drags" with a pace of 0.90 m/s in the table; its pace is 1.48 (the root's travel and the planted feet agree),
        // and at that pace its feet slide less than the plain walk's (0.08 m per m of the clip's own against 0.14).
        public static readonly LocoSet ShieldBack = new LocoSet
        {
            family = CombatFamily.Shield, walkPace = 1.12f, maxSpeed = 2.3f,
            walk = new[] { new Dir("Sword_Walk2", 178f, 1.12f, 0.29f) },
        };
        public static readonly LocoSet ShieldWalk = new LocoSet
        {
            family = CombatFamily.Shield, walkPace = 1.48f, maxSpeed = 2.0f,
            walk = new[] { new Dir("Sword_Walk", 3f, 1.48f, 0.24f), new Dir("Sword_Walk2", 178f, 1.12f, 0.29f) },
        };
        public static readonly string[] ShieldIdles = { "Sword_Idle2", "Sword_Idle3" };

        // ---- the spear. A man with two hands on his spear walks and runs on the rifle pack's eight-way carry (Mixamo Pro Rifle, in MixamoGuns for the Gunpowder age): both hands in front of the body, no
        // arm swing, the shaft laid on them by HumanoidBody.SpearCarry. The pack's clips travel 35 degrees left of the body's forward at a walk and 24 to 41 at a run (the shooter's stance: Editor/CombatClipReport,
        // `ANCIENT_CCR_ONLY=Rifle_Walk,Rifle_Run`), so the body is turned `SpearYaw` to the right against its unit and the loop that goes the way the unit goes is picked from the ring, as the bow's aim walks are.
        // (Rifle_WalkForwardRight's feet read badly in the report, 0.60 m/s; its root's 1.87 m/s at +9 degrees is used.)
        public const float SpearYaw = 32f;
        public static readonly LocoSet SpearTwo = new LocoSet
        {
            family = CombatFamily.Spear, walkPace = 1.9f, runPace = 3.6f, maxSpeed = 0f,
            walk = new[]
            {
                new Dir("Rifle_WalkForward", -35f, 1.97f, 0.28f, SpearYaw), new Dir("Rifle_WalkForwardRight", 9f, 1.87f, 0.30f, SpearYaw), new Dir("Rifle_WalkRight", 40f, 1.90f, 0.18f, SpearYaw),
                new Dir("Rifle_WalkBackwardRight", 134f, 1.96f, 0.20f, SpearYaw), new Dir("Rifle_WalkBackward", 137f, 2.02f, 0.21f, SpearYaw), new Dir("Rifle_WalkBackwardLeft", 175f, 1.95f, 0.25f, SpearYaw),
                new Dir("Rifle_WalkLeft", -135f, 1.92f, 0.35f, SpearYaw), new Dir("Rifle_WalkForwardLeft", -49f, 1.95f, 0.28f, SpearYaw),
            },
            run = new[]
            {
                new Dir("Rifle_RunForward", -24f, 4.35f, 0.37f, SpearYaw), new Dir("Rifle_RunForwardRight", 2f, 5.12f, 0.37f, SpearYaw), new Dir("Rifle_RunRight", 29f, 4.96f, 0.37f, SpearYaw),
                new Dir("Rifle_RunBackwardRight", 134f, 3.86f, 0.37f, SpearYaw), new Dir("Rifle_RunBackward", 153f, 4.75f, 0.40f, SpearYaw), new Dir("Rifle_RunBackwardLeft", -178f, 4.75f, 0.40f, SpearYaw),
                new Dir("Rifle_RunLeft", -136f, 3.90f, 0.47f, SpearYaw), new Dir("Rifle_RunForwardLeft", -41f, 4.43f, 0.40f, SpearYaw),
            },
        };
        // A man with a shield on the left arm: the sword pack's guarded walk (and its walk backwards), the spear upright by his right hip. Above its pace his own run takes over (the spear still held upright).
        public static readonly LocoSet SpearShield = new LocoSet
        {
            family = CombatFamily.Spear, walkPace = 1.48f, maxSpeed = 2.0f,
            walk = new[] { new Dir("Sword_Walk", 3f, 1.48f, 0.24f), new Dir("Sword_Walk2", 178f, 1.12f, 0.29f) },
        };

        // ---- the axe: side-on behind the left shoulder, the axe low in the right hand
        public static readonly LocoSet Axe = new LocoSet
        {
            family = CombatFamily.Axe, idle = "Axe_Idle", walkPace = 1.0f, maxSpeed = 1.8f, lurch = true,          // (no run: the pack's runs slid twice what the stance's own do under a soldier, 0.41 m per m against 0.20; he runs as he did)
            walk = new[] { new Dir("Axe_WalkFwd", 0f, 0.99f, 0.25f), new Dir("Axe_WalkBack", 180f, 0.93f, 0.23f) },
            variants = new[] { "Axe_IdleLook1", "Axe_IdleLook2" },
        };
        public static readonly string[] AxeAttacks = { "Axe_Horizontal", "Axe_Downward", "Axe_Combo3" };
        public static readonly string[] AxeHits = { "Axe_ReactLeft", "Axe_ReactRight", "Axe_ReactGut" };

        // ---- the great sword (the falx): both hands on the grip, the blade up before the right shoulder
        public static readonly LocoSet GreatSword = new LocoSet
        {
            family = CombatFamily.GreatSword, idle = "GSword_Idle1", walkPace = 1.07f, maxSpeed = 1.9f, lurch = true,          // (no run, as the axe: 0.48 m per m against 0.13)
            walk = new[] { new Dir("GSword_Walk1", 0f, 1.07f, 0.23f), new Dir("GSword_Walk2", 180f, 0.95f, 0.22f) },
            variants = new[] { "GSword_Idle2", "GSword_Idle3" },
        };
        public static readonly string[] GreatSwordAttacks = { "GSword_Slash1", "GSword_Slash3", "GSword_Slash4" };
        public static readonly string[] GreatSwordHits = { "GSword_Impact2", "GSword_Impact3" };
        public static readonly string[] GreatSwordDeaths = { "GSword_Death1", "GSword_Death2" };

        public const string Battlecry = "Axe_Battlecry", AxeStow = "Axe_Disarm", AxeTake = "Axe_Equip";

        // from, contact, to (fractions of the clip), as BodyVisuals.Windows has them for the older clips: the part worth playing in a soldier's swing, and where the weapon meets the foe.
        static readonly Dictionary<string, Vector3> Windows = new Dictionary<string, Vector3>
        {
            ["Axe_Horizontal"] = new Vector3(0.22f, 0.42f, 0.50f),          // 2.40 s: a wide cut from the right at chest height (the whole clip's tip is 0.17 m from the chest at 0.39; over a soldier's standing legs it is furthest ahead at 0.42)
            ["Axe_Downward"] = new Vector3(0.20f, 0.38f, 0.47f),            // 2.27 s: overhead and down
            ["Axe_Combo3"] = new Vector3(0.20f, 0.38f, 0.46f),              // 2.73 s: the first of its two blows, a cut down from the left shoulder
            ["GSword_Slash1"] = new Vector3(0.24f, 0.55f, 0.68f),           // 1.27 s: down from the right shoulder
            ["GSword_Slash3"] = new Vector3(0.28f, 0.52f, 0.64f),           // 1.83 s: a low cut from the left
            ["GSword_Slash4"] = new Vector3(0.18f, 0.42f, 0.54f),           // 1.80 s: a rising cut
            ["Axe_ReactLeft"] = new Vector3(0f, 0f, 0.75f), ["Axe_ReactRight"] = new Vector3(0f, 0f, 0.50f), ["Axe_ReactGut"] = new Vector3(0f, 0f, 0.55f),
            ["GSword_Impact2"] = new Vector3(0f, 0f, 0.62f), ["GSword_Impact3"] = new Vector3(0f, 0f, 0.60f),
            ["Axe_Battlecry"] = new Vector3(0.04f, 0.17f, 0.62f),
            ["SwordSide_Slash1"] = SwordSideSlash1, ["SwordSide_Slash3"] = SwordSideSlash3,          // (CombatClips.SwordSide.cs)
            ["GSword_Impact1"] = new Vector3(0f, 0f, 0.80f), ["Axe_BlockReact"] = new Vector3(0f, 0f, 0.70f),          // (a blow taken on the two-handed guard: CombatClips.TwoHand.cs)
        };
        public static bool Window(string clip, out Vector3 w) => Windows.TryGetValue(clip, out w);

        // ---- the files
        static readonly (CombatFamily family, string[] names)[] Files =
        {
            (CombatFamily.Bow, new[] { "Bow_AimWalkFwd", "Bow_AimWalkBack", "Bow_AimWalkLeft", "Bow_AimWalkRight", "Bow_WalkBack", "Bow_RunBack" }),
            (CombatFamily.Shield, new[] { "Sword_Walk2", "Sword_Idle2", "Sword_Idle3" }),
            (CombatFamily.Axe, new[] { "Axe_Idle", "Axe_IdleLook1", "Axe_IdleLook2", "Axe_WalkFwd", "Axe_WalkBack", "Axe_Horizontal", "Axe_Downward", "Axe_Combo3",
                                       "Axe_ReactLeft", "Axe_ReactRight", "Axe_ReactGut", "Axe_Battlecry", "Axe_Disarm", "Axe_Equip" }),
            (CombatFamily.GreatSword, new[] { "GSword_Idle1", "GSword_Idle2", "GSword_Idle3", "GSword_Walk1", "GSword_Walk2", "GSword_Slash1", "GSword_Slash3", "GSword_Slash4",
                                              "GSword_Impact2", "GSword_Impact3", "GSword_Death1", "GSword_Death2" }),
            (CombatFamily.SwordSide, SwordSideFiles),
            (CombatFamily.GreatSword, TwoHandFalxFiles), (CombatFamily.Axe, TwoHandAxeFiles),          // (the leader's two-handed style: CombatClips.TwoHand.cs)
        };
        // The clips a body plays as actions over its legs, and the ones that stand on their own feet (the whole-body layer); the loops are neither (they are inputs of the legs' mixer).
        static readonly string[] UpperActions = { "Axe_Horizontal", "Axe_Downward", "Axe_Combo3", "Axe_ReactLeft", "Axe_ReactRight", "Axe_ReactGut", "Axe_Battlecry", "Axe_Disarm", "Axe_Equip",
                                                  "GSword_Slash1", "GSword_Slash3", "GSword_Slash4", "GSword_Impact2", "GSword_Impact3" };
        static readonly string[] WholeActions = { "Sword_Idle2", "Sword_Idle3", "Axe_IdleLook1", "Axe_IdleLook2", "GSword_Idle2", "GSword_Idle3", "GSword_Death1", "GSword_Death2" };

        static Dictionary<string, CombatFamily> familyOf;
        static HashSet<string> whole;
        static readonly bool[] loaded = new bool[7];
        public static int Loads { get; private set; }                 // how many folders were read (each once; the smoke section checks)

        public static CombatFamily FamilyOf(string clipName)
        {
            if (familyOf == null)
            {
                familyOf = new Dictionary<string, CombatFamily>();
                foreach (var f in Files) foreach (var n in f.names) familyOf[n] = f.family;
            }
            return familyOf.TryGetValue(clipName, out var fam) ? fam : CombatFamily.None;
        }

        // Is this a clip of one of the folders, and is its family switched on? The clip lookup asks when a name is not found.
        public static bool Has(string clipName) { var f = FamilyOf(clipName); return f != CombatFamily.None; }

        // Reads the clip's folder into the lookup of HumanoidBody.Clip, once.
        public static void Ensure(string clipName)
        {
            var family = FamilyOf(clipName);
            if (family == CombatFamily.None || loaded[(int)family]) return;
            loaded[(int)family] = true;
            Loads++;
            using (CoreWatch.Watch("load the " + Folder(family) + " animations", 40)) HumanoidBody.AddClips(Folder(family));
        }
        public static bool Loaded(CombatFamily family) => loaded[(int)family];

        // The action clips of the families that are on join every body's action layers (listed without loading: a folder is read when one of its clips first plays).
        public static void AddActions(List<string> all)
        {
            foreach (var n in UpperActions) if (Has(n)) all.Add(n);
            foreach (var n in WholeActions) if (Has(n)) all.Add(n);
            foreach (var n in SwordSideWhole) if (Has(n)) all.Add(n);
            foreach (var n in TwoHandUpper) if (Has(n)) all.Add(n);
        }
        public static bool WholeBody(string clipName) { if (whole == null) { whole = new HashSet<string>(WholeActions); whole.UnionWith(SwordSideWhole); } return whole.Contains(clipName); }

        // The family a weapon in the hand fights in (None: the old clips).
        public static CombatFamily FamilyFor(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Bow: return CombatFamily.Bow;
                case WeaponKind.Axe: return CombatFamily.Axe;
                case WeaponKind.Spear: return CombatFamily.Spear;
                case WeaponKind.Falx: return CombatFamily.GreatSword;
                case WeaponKind.Gladius: case WeaponKind.LongSword: case WeaponKind.CelticSword: case WeaponKind.Falcata: return CombatFamily.Shield;
                default: return CombatFamily.None;
            }
        }

        // One of these by a number of the caller's own (the unit's count of swings: no random stream is drawn on).
        public static string Pick(string[] names, uint n) => names == null || names.Length == 0 ? null : names[n % (uint)names.Length];

        // Every clip of the tables, for the checks (the smoke section `animcombat`: none missing, lengths, loops).
        public static IEnumerable<string> AllNames() { foreach (var f in Files) foreach (var n in f.names) yield return n; }
        public static IEnumerable<LocoSet> AllSets() { yield return BowAim; yield return BowBack; yield return ShieldBack; yield return ShieldWalk; yield return SpearTwo; yield return SpearShield; yield return Axe; yield return GreatSword; yield return SwordSide; yield return SwordSideGuard; yield return TwoHandFalx; yield return TwoHandAxe; yield return Axe1H; }

#if UNITY_EDITOR
        // Back to the state before any folder was read (the smoke section checks the lazy load from there).
        internal static void ForgetForTests()
        {
            var names = new List<string>(AllNames());
            HumanoidBody.ForgetClips(names);
            for (int i = 0; i < loaded.Length; i++) loaded[i] = false;
            Loads = 0;
        }
#endif
    }
}
