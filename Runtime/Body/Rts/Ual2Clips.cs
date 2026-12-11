using System.Collections.Generic;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The Universal Animation Library 2 clips (Quaternius, CC0; the owner bought the Source, 2026-11-08): the trimmed export `AnimationLibrary2_Unity_Trimmed.fbx` of 66 clips with root motion off
    // (docs/plans/ual2-clips-findings.md has the clip table, the measurements and the wiring list). The bodies and the library share a skeleton and the Humanoid avatar does the rest.
    // The file is 35 MB in the repository and a few MB in a player, so it is NOT read with the first library when the first body is made: `HumanoidBody.Clip(name)` calls `Ensure()` the first
    // time it is asked for one of these names (as GunClips does for its folder), and a body's action layers list the wired clips from the start (their playables are made at the first play).
    // `ANCIENT_UAL2=0` switches all of it off: `Has` is false, so every wired place falls back to the clips it played before. Animation is local to a machine: nothing here touches the wire or a save.
    public static class Ual2Clips
    {
        public static bool On = Switches.Raw("ANCIENT_UAL2") != "0";
        public const string Folder = "Quaternius/Animations/AnimationLibrary2_Unity_Trimmed";

        // The 66 clips of the file (Sword_Block is Sword_Block2 here: the Mixamo clip of that name was there first).
        public static readonly string[] All =
        {
            "Bandage_Loop", "Chest_Open", "Consume", "Farm_Harvest", "Farm_PickingTree", "Farm_PlantSeed", "Farm_ScatteringSeeds", "Farm_Watering", "Mining_Loop", "TreeChopping_Loop",
            "Fish_Cast", "Fish_Cast_Idle_Loop", "Fish_Reel", "Fish_Reel_Failed", "Bow_Aim_Down", "Bow_Aim_Neutral", "Bow_Aim_Up", "Bow_Notch", "Bow_RapidShoot_Loop", "Bow_Shoot",
            "Idle_Shield_Loop", "Idle_Shield_Break", "Shield_Dash", "Shield_OneShot", "Sprint_Shield_Loop", "Sword_Block2", "Sword_Dash",
            "Sword_Regular_A", "Sword_Regular_A_Rec", "Sword_Regular_B", "Sword_Regular_B_Rec", "Sword_Regular_C",
            "Sword_Light_A", "Sword_Light_A_Rec", "Sword_Light_B", "Sword_Light_B_Rec", "Sword_Light_C", "Sword_Light_C_Rec", "Sword_Light_D",
            "Sword_Heavy_A", "Sword_Heavy_A_Rec", "Sword_Heavy_B", "Sword_Heavy_B_Rec", "Sword_Heavy_C", "Sword_Heavy_C_Rec", "Sword_Heavy_D",
            "OverhandThrow", "Hit_Knockback", "LayToIdle", "ClimbUp_1m", "ClimbUp_2m", "GetOffWall_2m", "StepUp",
            "Walk_Fwd_Loop", "Walk_Fwd_L_Loop", "Walk_Fwd_R_Loop", "Walk_Bwd_Loop", "Walk_Bwd_L_Loop", "Walk_Bwd_R_Loop", "Walk_L_Loop", "Walk_R_Loop", "Walk_Carry_Loop",
            "Turn180_L", "Turn180_R", "Yes", "Idle_No_Loop",
        };

        // The ones a body can play as actions (HumanoidBody.Play): the wired set. They join every body's action layers when the switch is on; the clips themselves load on the first play.
        // What is left out is left out on purpose (docs/plans/ual2-wiring-findings.md has the pictures and the reasons): the sword chains, the shield clips and the walks (the two climbs are wired for the leader's traversal).
        public static readonly string[] Wired =
        {
            "Farm_Harvest", "Farm_PlantSeed", "Farm_ScatteringSeeds", "Farm_Watering", "Fish_Cast", "Fish_Cast_Idle_Loop", "Fish_Reel", "Fish_Reel_Failed",
            "TreeChopping_Loop", "Mining_Loop",
            "Bow_Notch", "Bow_Shoot", "Bow_Aim_Neutral", "Bow_Aim_Up", "Bow_Aim_Down", "OverhandThrow",
            "Idle_Shield_Break", "Hit_Knockback", "LayToIdle", "Bandage_Loop",
            "ClimbUp_1m", "ClimbUp_2m",   // (the leader's climb and vault over a body the code carries, CommanderController.Traversal)
            "Chest_Open",          // (the hero stooping to a find or a drop: Rts/LootPickupClip.cs)
            "Walk_Carry_Loop",          // (its upper body only, over the legs: HumanoidBody.ArmCarry)
        };

        // The wired clips that stand on their own feet (the whole-body layer); the others are upper-body actions over the legs (HumanoidBody.FullBody asks).
        public static readonly string[] WholeBody =
        {
            "Farm_Harvest", "Farm_PlantSeed", "Farm_ScatteringSeeds", "Farm_Watering", "Fish_Cast", "Fish_Cast_Idle_Loop", "Fish_Reel", "Fish_Reel_Failed",
            "TreeChopping_Loop", "Mining_Loop", "Idle_Shield_Break", "Hit_Knockback", "LayToIdle", "ClimbUp_1m", "ClimbUp_2m",
        };

        // Chopping and mining with the library's two loops in place of the keyed strokes, for a villager's plain stroke (HumanoidBody.FreeLoops; the founder keeps the keyed ones): the loops are one-handed, so the
        // tool is held as the clip turns it and the second hand is brought onto the shaft each frame (HumanoidBody.HoldShaft). ANCIENT_UAL2_STROKES=0 is the keyed strokes; see docs/plans/ual2-round2-findings.md.
        public static bool Strokes = On && Switches.Raw("ANCIENT_UAL2_STROKES") != "0";
        // Where the loops strike (fractions of the clip): the instant the axe's bit and the pick's point meet the work, measured on the clips (lab ual2grip; the smoke section ual2b compares them with the clips).
        public const float ChopBlow = 0.19f, MineBlow = 0.167f;

        static HashSet<string> inFile;

        // Is this a clip of the file (and is the switch on)? The clip lookup asks when a name is not found.
        public static bool Has(string clipName)
        {
            if (!On) return false;
            if (inFile == null) inFile = new HashSet<string>(All);
            return inFile.Contains(clipName);
        }

        public static bool Loaded { get; private set; }
        public static int Loads { get; private set; }               // how many times the file was read (once; the smoke section checks)

        // Reads the file into the lookup of HumanoidBody.Clip once (the first time one of its clips is asked for; later calls return at once).
        public static void Ensure()
        {
            if (Loaded) return;
            Loaded = true;
            Loads++;
            using (CoreWatch.Watch("load the UAL2 animations", 80)) HumanoidBody.AddClips(Folder);
        }

        // The clip, loading the file if need be (null when the switch is off).
        public static AnimationClip Get(string clipName) => Has(clipName) ? HumanoidBody.Clip(clipName) : null;

        // The clips of the file the project does not have.
        public static List<string> Missing()
        {
            var missing = new List<string>();
            var was = On; On = true;
            foreach (var n in All) if (HumanoidBody.Clip(n) == null) missing.Add(n);
            On = was;
            return missing;
        }

#if UNITY_EDITOR
        // Back to the state before the first clip of the file was asked for (the smoke section `ual2` checks the lazy load from there).
        internal static void ForgetForTests()
        {
            HumanoidBody.ForgetClips(All);
            Loaded = false;
            Loads = 0;
        }
#endif
    }
}
