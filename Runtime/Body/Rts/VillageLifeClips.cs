using System.Collections.Generic;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // MoCap Central's "MC Village Life" (bought by the owner 2026-12-08, Unity Asset Store EULA; audit and wiring: docs/plans/village-life-audit.md). The pack's FBX takes are extracted to .anim files under
    // Assets/ThirdParty/MoCapCentral/Resources/VillageLife/<Set>/ (the pack's own folder names: Sit, Sweep, CookPot, ...), named as the files (MCU_am_<take>), Humanoid, the pack's loop settings kept.
    // Like EverydayClips, each set is a folder read lazily the first time one of its clips is asked for by name (HumanoidBody.Clip); a set whose folder is not there (an older checkout) falls back to reading
    // the whole VillageLife folder once, and a clip that is still not found is simply null: every caller keeps its old clip then. Animation is local to a machine: nothing here is saved or sent.
    // Switches (Core/DebugRegistry.cs, docs/DEBUG_MENU.md), all on in play and off in a batch run unless a test sets them (so recorded counts do not move):
    //   ANCIENT_VILLAGE_LIFE  the pack at all (off: no clip of it is listed or loaded)
    //   ANCIENT_VL_POSES      the townsfolk's poses and chores (LifePoses, RtsUnit.Ambient.Village.cs)
    //   ANCIENT_VL_FIELD      the field hands' hoe, rake, pitchfork, scythe and watering bucket (BodyVisuals.VillageLife.cs)
    //   ANCIENT_VL_CARRY      loads carried in the hands with the pack's carry walks (HumanoidBody.VillageCarry.cs)
    // Left out on purpose (the audit says why): the pillory (a medieval device; Rome's stocks were a different thing), the toilet takes, the turn-on-the-spot clips (the stepped turn measured better,
    // EverydayClips), the walks' start and stop takes and the root-motion twins of the in-place loops (the legs' layer places the feet), the demo props' own animations.
    public static class VillageLifeClips
    {
        public static bool On = Switches.Bool("ANCIENT_VILLAGE_LIFE", true, false);
        public static bool PosesSwitch = Switches.Bool("ANCIENT_VL_POSES", true, false);
        public static bool FieldSwitch = Switches.Bool("ANCIENT_VL_FIELD", true, false);
        public static bool CarrySwitch = Switches.Bool("ANCIENT_VL_CARRY", true, false);
        public static bool PosesOn => On && PosesSwitch;
        public static bool FieldOn => On && FieldSwitch;
        public static bool CarryOn => On && CarrySwitch;

        public const string Root = "VillageLife";
        public enum Set { Bath, Bed, Beg, BigGuy, Busy, CarryBack, CarryBasket, CarryInArms, CarryLargePlate, CarryRHand, CarryShoulder, CookPot, Embroid, HoldBucket, Idles, PeasantWalk, Pillory, Pray, Rake, Scythe, Sit, Sweep, Walks, Water, WoodChop }
        public enum Use { Whole, Upper, Walk }          // a pose or action of the whole body; an upper body played over the legs (a carry, a tool on the shoulder); an in-place walk loop

        public struct Info
        {
            public string name; public Set set; public Use use; public bool loop;
            public Info(string name, Set set, Use use, bool loop = false) { this.name = name; this.set = set; this.use = use; this.loop = loop; }
        }

        // Every clip wired (the smoke section `vlclips` checks the import against this table and measures them).
        public static readonly Info[] All =
        {
            new Info("MCU_am_BathWood_Idle_01", Set.Bath, Use.Whole, true),
            new Info("MCU_am_BathWood_Idle_02_WashBody", Set.Bath, Use.Whole, true),
            new Info("MCU_am_BathWood_Idle_03_WashFace", Set.Bath, Use.Whole, true),
            new Info("MCU_am_BathWood_Idle_04_Relax", Set.Bath, Use.Whole, true),
            new Info("MCU_am_BathWood_Idle_04_Relax_Headback", Set.Bath, Use.Whole, true),
            new Info("MCU_am_BathWood_Idle_04_Relax_LookAround", Set.Bath, Use.Whole, true),
            new Info("MCU_am_BathWood_Idle_04_Relax_Start", Set.Bath, Use.Whole),
            new Info("MCU_am_BathWood_Idle_04_Relax_Stop", Set.Bath, Use.Whole),
            new Info("MCU_am_BathWood_Trans_GetOut_Stand", Set.Bath, Use.Whole),
            new Info("MCU_am_Stand_Trans_GetIn_BathWood", Set.Bath, Use.Whole),
            new Info("MCU_am_BedSingleB_Idle_01_Sleep", Set.Bed, Use.Whole, true),
            new Info("MCU_am_BedSingleB_Trans_GetOutLeft_Stand", Set.Bed, Use.Whole),
            new Info("MCU_am_BedSingleB_Trans_GetOutRight_Stand", Set.Bed, Use.Whole),
            new Info("MCU_am_Stand_Trans_GetInLeft_BedSingleB", Set.Bed, Use.Whole),
            new Info("MCU_am_Stand_Trans_GetInRight_BedSingleB", Set.Bed, Use.Whole),
            new Info("MCU_am_KneesBeg_Idle_01", Set.Beg, Use.Whole, true),
            new Info("MCU_am_KneesBeg_Idle_02_LookAround", Set.Beg, Use.Whole, true),
            new Info("MCU_am_KneesBeg_Idle_03_Cough", Set.Beg, Use.Whole, true),
            new Info("MCU_am_KneesBeg_Idle_04_Talk", Set.Beg, Use.Whole, true),
            new Info("MCU_am_KneesBeg_Idle_05_ReceiveMoney", Set.Beg, Use.Whole),
            new Info("MCU_am_KneesBeg_Trans_StandBeg", Set.Beg, Use.Whole),
            new Info("MCU_am_StandBeg_Idle_01", Set.Beg, Use.Whole, true),
            new Info("MCU_am_StandBeg_Idle_02_LookAround", Set.Beg, Use.Whole, true),
            new Info("MCU_am_StandBeg_Idle_03_Cough", Set.Beg, Use.Whole, true),
            new Info("MCU_am_StandBeg_Idle_04_ReceiveMoney", Set.Beg, Use.Whole),
            new Info("MCU_am_StandBeg_Idle_05_Talk", Set.Beg, Use.Whole, true),
            new Info("MCU_am_StandBeg_Trans_KneesBeg", Set.Beg, Use.Whole),
            new Info("MCU_am_StandBeg_Trans_Stand", Set.Beg, Use.Whole),
            new Info("MCU_am_Stand_Trans_StandBeg", Set.Beg, Use.Whole),
            new Info("MCU_am_StandBig_Idle_01", Set.BigGuy, Use.Whole, true),
            new Info("MCU_am_StandBig_Idle_02_LooAround", Set.BigGuy, Use.Whole, true),
            new Info("MCU_am_StandBig_Walk_Fwd_NoRM", Set.BigGuy, Use.Walk, true),
            new Info("MCU_am_BusyLow_01_LookAt", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyLow_02_UseHandR", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyLow_03_UseHandL", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyLow_04_UseHands", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyLow_05_LookAt", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyLow_06_LookAround", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyLow_Trans_Stand", Set.Busy, Use.Whole),
            new Info("MCU_am_BusyTable_01_UseHands", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyTable_02_UseHands", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyTable_03_UseHands", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyTable_04_LookAround", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyTable_05_LookAt", Set.Busy, Use.Whole, true),
            new Info("MCU_am_BusyTable_Trans_Stand", Set.Busy, Use.Whole),
            new Info("MCU_am_Stand_Trans_BusyLow", Set.Busy, Use.Whole),
            new Info("MCU_am_Stand_Trans_BusyTable", Set.Busy, Use.Whole),
            new Info("MCU_am_CarryOnBack_Idle_01", Set.CarryBack, Use.Upper, true),
            new Info("MCU_am_CarryOnBack_Idle_02_LookAround", Set.CarryBack, Use.Upper, true),
            new Info("MCU_am_CarryOnBack_Idle_03_Adjust", Set.CarryBack, Use.Upper, true),
            new Info("MCU_am_CarryOnBack_Idle_04_Talk", Set.CarryBack, Use.Upper, true),
            new Info("MCU_am_CarryOnBack_Idle_05_TalkNo", Set.CarryBack, Use.Upper, true),
            new Info("MCU_am_CarryOnBack_Idle_06_TalkYes", Set.CarryBack, Use.Upper, true),
            new Info("MCU_am_CarryOnBack_Idle_07", Set.CarryBack, Use.Upper, true),
            new Info("MCU_am_CarryOnBack_Trans_Stand", Set.CarryBack, Use.Whole),
            new Info("MCU_am_CarryOnBack_Walk_01_Fwd_NoRM", Set.CarryBack, Use.Upper, true),
            new Info("MCU_am_Stand_Trans_CarryOnBack", Set.CarryBack, Use.Whole),
            new Info("MCU_am_CarryBasket_Idle_01", Set.CarryBasket, Use.Upper, true),
            new Info("MCU_am_CarryBasket_Idle_02_LookAround", Set.CarryBasket, Use.Upper, true),
            new Info("MCU_am_CarryBasket_Idle_03_LookInBasket", Set.CarryBasket, Use.Upper, true),
            new Info("MCU_am_CarryBasket_Idle_04_Talk", Set.CarryBasket, Use.Upper, true),
            new Info("MCU_am_CarryBasket_Idle_05_Talk", Set.CarryBasket, Use.Upper, true),
            new Info("MCU_am_CarryBasket_Idle_06_TalkNo", Set.CarryBasket, Use.Upper, true),
            new Info("MCU_am_CarryBasket_Idle_07_TalkYes", Set.CarryBasket, Use.Upper, true),
            new Info("MCU_am_CarryBasket_Trans_Stand_PutDownFloor", Set.CarryBasket, Use.Whole),
            new Info("MCU_am_CarryBasket_Walk_01_Fwd_NoRM", Set.CarryBasket, Use.Upper, true),
            new Info("MCU_am_Stand_Trans_CarryBasket_PickUpFloor", Set.CarryBasket, Use.Whole),
            new Info("MCU_am_CarryInArms_Idle_01", Set.CarryInArms, Use.Upper, true),
            new Info("MCU_am_CarryInArms_Idle_02_LookAround", Set.CarryInArms, Use.Upper, true),
            new Info("MCU_am_CarryInArms_Idle_03_Talk", Set.CarryInArms, Use.Upper, true),
            new Info("MCU_am_CarryInArms_Idle_04_Talk", Set.CarryInArms, Use.Upper, true),
            new Info("MCU_am_CarryInArms_Idle_05_TalkNo", Set.CarryInArms, Use.Upper, true),
            new Info("MCU_am_CarryInArms_Idle_06_TalkYes", Set.CarryInArms, Use.Upper, true),
            new Info("MCU_am_CarryInArms_Trans_Stand_PutDownFloor", Set.CarryInArms, Use.Whole),
            new Info("MCU_am_CarryInArms_Walk_01_Fwd_NoRM", Set.CarryInArms, Use.Upper, true),
            new Info("MCU_am_Stand_Trans_CarryInArms_PickUpFloor", Set.CarryInArms, Use.Whole),
            new Info("MCU_am_CarryPlateLarge_Idle_01", Set.CarryLargePlate, Use.Upper, true),
            new Info("MCU_am_CarryPlateLarge_Idle_02_LookAtPlate", Set.CarryLargePlate, Use.Upper, true),
            new Info("MCU_am_CarryPlateLarge_Idle_03_LookAround", Set.CarryLargePlate, Use.Upper, true),
            new Info("MCU_am_CarryPlateLarge_Trans_Stand_PutDownTable", Set.CarryLargePlate, Use.Whole),
            new Info("MCU_am_CarryPlateLarge_Walk_01_Fwd_NoRM", Set.CarryLargePlate, Use.Upper, true),
            new Info("MCU_am_Stand_Trans_CarryPlateLarge_PickUpTable", Set.CarryLargePlate, Use.Whole),
            new Info("MCU_am_CarryRHand_Idle_01", Set.CarryRHand, Use.Upper, true),
            new Info("MCU_am_CarryRHand_Idle_02_LookAtBucket", Set.CarryRHand, Use.Upper, true),
            new Info("MCU_am_CarryRHand_Idle_03_LookAround", Set.CarryRHand, Use.Upper, true),
            new Info("MCU_am_CarryRHand_Idle_04_Talk", Set.CarryRHand, Use.Upper, true),
            new Info("MCU_am_CarryRHand_Idle_05_TalkNo", Set.CarryRHand, Use.Upper, true),
            new Info("MCU_am_CarryRHand_Idle_06_TalkYes", Set.CarryRHand, Use.Upper, true),
            new Info("MCU_am_CarryRHand_Trans_Stand_PutDownFloor", Set.CarryRHand, Use.Whole),
            new Info("MCU_am_CarryRHand_Walk_01_Fwd_NoRM", Set.CarryRHand, Use.Upper, true),
            new Info("MCU_am_Stand_Trans_CarryRHand_PickUpFloor", Set.CarryRHand, Use.Whole),
            new Info("MCU_am_CarryShoulderR_Idle_01", Set.CarryShoulder, Use.Upper, true),
            new Info("MCU_am_CarryShoulderR_Idle_02_LookAround", Set.CarryShoulder, Use.Upper, true),
            new Info("MCU_am_CarryShoulderR_Idle_03_Talk", Set.CarryShoulder, Use.Upper, true),
            new Info("MCU_am_CarryShoulderR_Idle_04_TalkYes", Set.CarryShoulder, Use.Upper, true),
            new Info("MCU_am_CarryShoulderR_Idle_05_TalkNo", Set.CarryShoulder, Use.Upper, true),
            new Info("MCU_am_CarryShoulderR_Trans_Stand_PutDownFloor", Set.CarryShoulder, Use.Whole),
            new Info("MCU_am_CarryShoulderR_Walk_01_Fwd_NoRM", Set.CarryShoulder, Use.Upper, true),
            new Info("MCU_am_Stand_Trans_CarryShoulderR_PickUpFloor", Set.CarryShoulder, Use.Whole),
            new Info("MCU_am_CookPot_Spoon_AddHerbs", Set.CookPot, Use.Whole),
            new Info("MCU_am_CookPot_Spoon_LookAt", Set.CookPot, Use.Whole, true),
            new Info("MCU_am_CookPot_Spoon_Stir_01", Set.CookPot, Use.Whole, true),
            new Info("MCU_am_CookPot_Spoon_Stir_02", Set.CookPot, Use.Whole, true),
            new Info("MCU_am_CookPot_Spoon_Taste", Set.CookPot, Use.Whole),
            new Info("MCU_am_CookPot_Spoon_Trans_Stand", Set.CookPot, Use.Whole),
            new Info("MCU_am_Stand_CookPot_LookAt", Set.CookPot, Use.Whole, true),
            new Info("MCU_am_Stand_CookPot_Smell", Set.CookPot, Use.Whole, true),
            new Info("MCU_am_Stand_Trans_CookPot_Spoon", Set.CookPot, Use.Whole),
            new Info("MCU_am_SitChairBEmbroid_01_Embroid", Set.Embroid, Use.Whole, true),
            new Info("MCU_am_SitChairBEmbroid_02_Embroid", Set.Embroid, Use.Whole, true),
            new Info("MCU_am_SitChairBEmbroid_03_LookAround", Set.Embroid, Use.Whole, true),
            new Info("MCU_am_SitChairBEmbroid_04_Embroid", Set.Embroid, Use.Whole, true),
            new Info("MCU_am_SitChairBEmbroid_05_Talk", Set.Embroid, Use.Whole, true),
            new Info("MCU_am_SitChairBEmbroid_05_TalkNo", Set.Embroid, Use.Whole, true),
            new Info("MCU_am_SitChairBEmbroid_05_Talk_Start", Set.Embroid, Use.Whole),
            new Info("MCU_am_SitChairBEmbroid_05_Talk_Stop", Set.Embroid, Use.Whole),
            new Info("MCU_am_SitChairBEmbroid_05_TalkYes", Set.Embroid, Use.Whole, true),
            new Info("MCU_am_SitChairBEmbroid_06_LookAt", Set.Embroid, Use.Whole, true),
            new Info("MCU_am_SitChairBEmbroid_Trans_SitChairB", Set.Embroid, Use.Whole),
            new Info("MCU_am_SitChairB_Trans_SitChairBEmbroid", Set.Embroid, Use.Whole),
            new Info("MCU_am_HoldBucket_Idle_01", Set.HoldBucket, Use.Whole, true),
            new Info("MCU_am_HoldBucket_Idle_02_LookAround", Set.HoldBucket, Use.Whole, true),
            new Info("MCU_am_HoldBucket_Idle_03_Sprinkle", Set.HoldBucket, Use.Whole, true),
            new Info("MCU_am_HoldBucket_Idle_04_Sprinkle", Set.HoldBucket, Use.Whole, true),
            new Info("MCU_am_HoldBucket_Idle_05_SprinkleStepFwd", Set.HoldBucket, Use.Whole, true),
            new Info("MCU_am_HoldBucket_Idle_06_SprinkleStepFwd", Set.HoldBucket, Use.Whole, true),
            new Info("MCU_am_HoldBucket_Trans_Stand_PutDownFloor", Set.HoldBucket, Use.Whole),
            new Info("MCU_am_Stand_Trans_HoldBucket_PickUpFloor", Set.HoldBucket, Use.Whole),
            new Info("MCU_am_ReadyLyra_Trans_Stand", Set.Idles, Use.Whole),
            new Info("MCU_am_Stand_Idle_01", Set.Idles, Use.Whole, true),
            new Info("MCU_am_Stand_Idle_02", Set.Idles, Use.Whole, true),
            new Info("MCU_am_Stand_Idle_03_LookAround", Set.Idles, Use.Whole, true),
            new Info("MCU_am_Stand_Trans_ReadyLyra", Set.Idles, Use.Whole),
            new Info("MCU_am_StandStoop_Idle_01", Set.PeasantWalk, Use.Whole, true),
            new Info("MCU_am_StandStoop_Idle_02_LookAround", Set.PeasantWalk, Use.Whole, true),
            new Info("MCU_am_StandStoop_Idle_03_Cough", Set.PeasantWalk, Use.Whole, true),
            new Info("MCU_am_StandStoop_Trans_Stand", Set.PeasantWalk, Use.Whole),
            new Info("MCU_am_StandStoop_Walk_01_Fwd_NoRM", Set.PeasantWalk, Use.Walk, true),
            new Info("MCU_am_Stand_Trans_StandStoop", Set.PeasantWalk, Use.Whole),
            new Info("MCU_am_Stand_WatchPillory_PointAt_01", Set.Pillory, Use.Whole),
            new Info("MCU_am_Stand_WatchPillory_PointAt_02", Set.Pillory, Use.Whole),
            new Info("MCU_am_Stand_WatchPillory_PointAt_03", Set.Pillory, Use.Whole),
            new Info("MCU_am_Stand_WatchPillory_ThrowObject_01", Set.Pillory, Use.Whole),
            new Info("MCU_am_Stand_WatchPillory_ThrowObject_02", Set.Pillory, Use.Whole),
            new Info("MCU_am_Stand_WatchPillory_ThrowObject_03", Set.Pillory, Use.Whole),
            new Info("MCU_am_StandPray_Idle_01", Set.Pray, Use.Whole, true),
            new Info("MCU_am_StandPray_Idle_02_Talk", Set.Pray, Use.Whole, true),
            new Info("MCU_am_StandPray_Idle_03_OpenHands", Set.Pray, Use.Whole, true),
            new Info("MCU_am_StandPray_Idle_04", Set.Pray, Use.Whole, true),
            new Info("MCU_am_StandPray_Idle_05_LeanOver", Set.Pray, Use.Whole, true),
            new Info("MCU_am_StandPray_Trans_Stand", Set.Pray, Use.Whole),
            new Info("MCU_am_Stand_Trans_StandPray", Set.Pray, Use.Whole),
            new Info("MCU_am_CarryRake_Idle_01", Set.Rake, Use.Upper, true),
            new Info("MCU_am_CarryRake_Idle_02_LookAround", Set.Rake, Use.Upper, true),
            new Info("MCU_am_CarryRake_Trans_Rake", Set.Rake, Use.Whole),
            new Info("MCU_am_CarryRake_Trans_Stand", Set.Rake, Use.Whole),
            new Info("MCU_am_CarryRake_Walk_01_Fwd_Loop_NoRM", Set.Rake, Use.Upper, true),
            new Info("MCU_am_Rake_Hoe_01", Set.Rake, Use.Whole, true),
            new Info("MCU_am_Rake_Idle_01", Set.Rake, Use.Whole, true),
            new Info("MCU_am_Rake_Idle_02_LookAround", Set.Rake, Use.Whole, true),
            new Info("MCU_am_Rake_PitchFork_01", Set.Rake, Use.Whole, true),
            new Info("MCU_am_Rake_PitchFork_02", Set.Rake, Use.Whole, true),
            new Info("MCU_am_Rake_RakeGround_01", Set.Rake, Use.Whole, true),
            new Info("MCU_am_Rake_RakeGround_02", Set.Rake, Use.Whole, true),
            new Info("MCU_am_Rake_Step_Bwd", Set.Rake, Use.Whole),
            new Info("MCU_am_Rake_Step_Fwd", Set.Rake, Use.Whole),
            new Info("MCU_am_Rake_Step_Left", Set.Rake, Use.Whole),
            new Info("MCU_am_Rake_Step_Right", Set.Rake, Use.Whole),
            new Info("MCU_am_Rake_Trans_CarryRake", Set.Rake, Use.Whole),
            new Info("MCU_am_Stand_Trans_CarryRake", Set.Rake, Use.Whole),
            new Info("MCU_am_CarryScythe_Idle_01", Set.Scythe, Use.Upper, true),
            new Info("MCU_am_CarryScythe_Idle_02_LookAround", Set.Scythe, Use.Upper, true),
            new Info("MCU_am_CarryScythe_Trans_Scythe", Set.Scythe, Use.Whole),
            new Info("MCU_am_CarryScythe_Trans_Stand", Set.Scythe, Use.Whole),
            new Info("MCU_am_CarryScythe_Walk_01_Fwd_Loop_NoRM", Set.Scythe, Use.Upper, true),
            new Info("MCU_am_Scythe_Cut", Set.Scythe, Use.Whole),
            new Info("MCU_am_Scythe_Idle_01", Set.Scythe, Use.Whole, true),
            new Info("MCU_am_Scythe_Idle_02_WipeBrow", Set.Scythe, Use.Whole, true),
            new Info("MCU_am_Scythe_Trans_CarryScythe", Set.Scythe, Use.Whole),
            new Info("MCU_am_Stand_Trans_CarryScythe", Set.Scythe, Use.Whole),
            new Info("MCU_am_SitChairB_Idle_01", Set.Sit, Use.Whole, true),
            new Info("MCU_am_SitChairB_Idle_02_LookAround", Set.Sit, Use.Whole, true),
            new Info("MCU_am_SitChairB_Idle_03_ScratchCheek", Set.Sit, Use.Whole, true),
            new Info("MCU_am_SitChairB_Idle_04_Talk", Set.Sit, Use.Whole, true),
            new Info("MCU_am_SitChairB_Idle_05_Talk", Set.Sit, Use.Whole, true),
            new Info("MCU_am_SitChairB_Idle_06", Set.Sit, Use.Whole, true),
            new Info("MCU_am_SitChairB_Idle_07_TalkHandGesture", Set.Sit, Use.Whole, true),
            new Info("MCU_am_SitChairB_Idle_08_ScratchCheek", Set.Sit, Use.Whole, true),
            new Info("MCU_am_SitChairB_Trans_Stand_F01", Set.Sit, Use.Whole),
            new Info("MCU_am_Stand_Trans_SitChairB_F01", Set.Sit, Use.Whole),
            new Info("MCU_am_HoldBroom_Idle_01", Set.Sweep, Use.Whole, true),
            new Info("MCU_am_HoldBroom_Idle_02_Sweep", Set.Sweep, Use.Whole, true),
            new Info("MCU_am_HoldBroom_Idle_03_Sweep", Set.Sweep, Use.Whole, true),
            new Info("MCU_am_HoldBroom_Idle_04_WipeBrow", Set.Sweep, Use.Whole, true),
            new Info("MCU_am_HoldBroom_Idle_05_Sweep", Set.Sweep, Use.Whole, true),
            new Info("MCU_am_HoldBroom_Trans_Stand", Set.Sweep, Use.Whole),
            new Info("MCU_am_Stand_Trans_HoldBroom", Set.Sweep, Use.Whole),
            new Info("MCU_am_Loco_WalkA_Fwd_Loop_NoRM", Set.Walks, Use.Walk, true),
            new Info("MCU_am_Loco_WalkB_Fwd_Loop_NoRM", Set.Walks, Use.Walk, true),
            new Info("MCU_am_Stand_Trans_StandWater", Set.Water, Use.Whole),
            new Info("MCU_am_Stand_Walk_Water_Fwd_NoRM", Set.Water, Use.Walk, true),
            new Info("MCU_am_StandWater_Idle_01_WashArms", Set.Water, Use.Whole, true),
            new Info("MCU_am_StandWater_Idle_02_WashBody", Set.Water, Use.Whole, true),
            new Info("MCU_am_StandWater_Idle_03_WashFace", Set.Water, Use.Whole, true),
            new Info("MCU_am_StandWater_Idle_04_StirWater", Set.Water, Use.Whole, true),
            new Info("MCU_am_Swim_BreastStroke_Bwd", Set.Water, Use.Whole, true),
            new Info("MCU_am_Swim_BreastStroke_Fwd", Set.Water, Use.Whole, true),
            new Info("MCU_am_Swim_BreastStroke_Left", Set.Water, Use.Whole, true),
            new Info("MCU_am_Swim_BreastStroke_Right", Set.Water, Use.Whole, true),
            new Info("MCU_am_Swim_Float_Idle_01", Set.Water, Use.Whole, true),
            new Info("MCU_am_Stand_Trans_WoodChopAxe", Set.WoodChop, Use.Whole),
            new Info("MCU_am_WoodChopAxe_Conv_Agree_01", Set.WoodChop, Use.Whole, true),
            new Info("MCU_am_WoodChopAxe_Conv_Disagree_01", Set.WoodChop, Use.Whole, true),
            new Info("MCU_am_WoodChopAxe_Conv_Listen_01", Set.WoodChop, Use.Whole, true),
            new Info("MCU_am_WoodChopAxe_Conv_Start", Set.WoodChop, Use.Whole),
            new Info("MCU_am_WoodChopAxe_Conv_Stop", Set.WoodChop, Use.Whole),
            new Info("MCU_am_WoodChopAxe_Conv_Talk_01", Set.WoodChop, Use.Whole, true),
            new Info("MCU_am_WoodChopAxe_Idle_01", Set.WoodChop, Use.Whole, true),
            new Info("MCU_am_WoodChopAxe_Idle_02_Stretch", Set.WoodChop, Use.Whole, true),
            new Info("MCU_am_WoodChopAxe_Idle_03_LookAround", Set.WoodChop, Use.Whole, true),
            new Info("MCU_am_WoodChopAxe_PickUpChopWood_01", Set.WoodChop, Use.Whole),
            new Info("MCU_am_WoodChopAxe_Trans_Stand", Set.WoodChop, Use.Whole),
        };

        static Dictionary<string, Info> byName;
        static readonly bool[] loaded = new bool[System.Enum.GetValues(typeof(Set)).Length];
        static bool wholeRead;
        public static int Loads { get; private set; }

        static void Index() { if (byName == null) { byName = new Dictionary<string, Info>(); foreach (var i in All) byName[i.name] = i; } }

        public static bool Has(string clipName) { if (!On || clipName == null) return false; Index(); return byName.ContainsKey(clipName); }
        public static bool Known(string clipName) { Index(); return clipName != null && byName.ContainsKey(clipName); }          // (whatever the switch says: the tests)
        public static bool IsLoop(string clipName) { Index(); return byName.TryGetValue(clipName, out var i) && i.loop; }
        public static bool WholeBody(string clipName) { if (clipName == null) return false; Index(); return byName.TryGetValue(clipName, out var i) && (i.use == Use.Whole || i.use == Use.Walk); }
        public static bool UpperBody(string clipName) { if (clipName == null) return false; Index(); return byName.TryGetValue(clipName, out var i) && i.use == Use.Upper; }
        public static string FolderOf(Set s) => Root + "/" + s;

        // Reads the clip's set into the lookup of HumanoidBody.Clip (once a set; the whole pack once if the set's folder is not there).
        public static void Ensure(string clipName)
        {
            Index();
            if (!byName.TryGetValue(clipName, out var i) || loaded[(int)i.set]) return;
            loaded[(int)i.set] = true;
            Loads++;
            using (CoreWatch.Watch("load the Village Life " + i.set + " animations", 60))
            {
                bool found = ClipLib.All(FolderOf(i.set)).Length > 0;
                if (found) HumanoidBody.AddClips(FolderOf(i.set));
                else if (!wholeRead) { wholeRead = true; HumanoidBody.AddClips(Root); }
            }
        }
        public static bool Loaded(Set s) => loaded[(int)s];

        // The clips a body can play as actions (listed without loading).
        // Listed without loading whatever the switch says (as OwnMocapClips and LeaderMountClip are): a run that turns the pack on after the bodies are made (the smoke sections) still plays it. Nothing is
        // read until a clip is asked for, and Has keeps them unasked-for while the switch is off.
        public static void AddActions(List<string> to)
        {
            foreach (var i in All) to.Add(i.name);
        }

        public static AnimationClip Get(string clipName) => Has(clipName) ? HumanoidBody.Clip(clipName) : null;

        // The clip if this machine has it, else the fallback (a caller's old clip).
        public static string Or(string clipName, string fallback) => Get(clipName) != null ? clipName : fallback;

        // ---- names the game asks for by meaning (one place to change a choice)
        public const string Pray = "MCU_am_StandPray_Idle_01", PrayOpen = "MCU_am_StandPray_Idle_03_OpenHands", PrayBow = "MCU_am_StandPray_Idle_05_LeanOver", PrayIn = "MCU_am_Stand_Trans_StandPray", PrayOut = "MCU_am_StandPray_Trans_Stand";
        public static readonly string[] PrayLoops = { "MCU_am_StandPray_Idle_01", "MCU_am_StandPray_Idle_04", "MCU_am_StandPray_Idle_03_OpenHands", "MCU_am_StandPray_Idle_02_Talk", "MCU_am_StandPray_Idle_05_LeanOver" };
        public static readonly string[] SweepLoops = { "MCU_am_HoldBroom_Idle_02_Sweep", "MCU_am_HoldBroom_Idle_03_Sweep", "MCU_am_HoldBroom_Idle_05_Sweep", "MCU_am_HoldBroom_Idle_04_WipeBrow", "MCU_am_HoldBroom_Idle_01" };
        public static readonly string[] CookLoops = { "MCU_am_CookPot_Spoon_Stir_01", "MCU_am_CookPot_Spoon_Stir_02", "MCU_am_CookPot_Spoon_Taste", "MCU_am_CookPot_Spoon_AddHerbs", "MCU_am_CookPot_Spoon_LookAt" };
        public static readonly string[] SplitLoops = { "MCU_am_WoodChopAxe_PickUpChopWood_01", "MCU_am_WoodChopAxe_Idle_01", "MCU_am_WoodChopAxe_PickUpChopWood_01", "MCU_am_WoodChopAxe_Idle_02_Stretch", "MCU_am_WoodChopAxe_Idle_03_LookAround" };
        public static readonly string[] SprinkleLoops = { "MCU_am_HoldBucket_Idle_03_Sprinkle", "MCU_am_HoldBucket_Idle_04_Sprinkle", "MCU_am_HoldBucket_Idle_01", "MCU_am_HoldBucket_Idle_05_SprinkleStepFwd", "MCU_am_HoldBucket_Idle_02_LookAround" };
        public static readonly string[] GardenLoops = { "MCU_am_BusyLow_04_UseHands", "MCU_am_BusyLow_02_UseHandR", "MCU_am_BusyLow_03_UseHandL", "MCU_am_BusyLow_01_LookAt", "MCU_am_BusyLow_06_LookAround" };
        public static readonly string[] HoeLoops = { "MCU_am_Rake_Hoe_01", "MCU_am_Rake_Hoe_01", "MCU_am_Rake_Idle_01", "MCU_am_Rake_Hoe_01", "MCU_am_Rake_Idle_02_LookAround" };
        public static readonly string[] RakeLoops = { "MCU_am_Rake_RakeGround_01", "MCU_am_Rake_RakeGround_02", "MCU_am_Rake_Idle_01", "MCU_am_Rake_RakeGround_01", "MCU_am_Rake_Idle_02_LookAround" };
        public static readonly string[] EmbroidLoops = { "MCU_am_SitChairBEmbroid_01_Embroid", "MCU_am_SitChairBEmbroid_02_Embroid", "MCU_am_SitChairBEmbroid_04_Embroid", "MCU_am_SitChairBEmbroid_03_LookAround", "MCU_am_SitChairBEmbroid_06_LookAt" };
        public static readonly string[] TableLoops = { "MCU_am_BusyTable_01_UseHands", "MCU_am_BusyTable_02_UseHands", "MCU_am_BusyTable_03_UseHands", "MCU_am_BusyTable_04_LookAround", "MCU_am_BusyTable_05_LookAt" };
        public static readonly string[] WashFaceLoops = { "MCU_am_StandWater_Idle_03_WashFace", "MCU_am_StandWater_Idle_01_WashArms", "MCU_am_StandWater_Idle_03_WashFace" };
        public static readonly string[] WashBodyLoops = { "MCU_am_StandWater_Idle_02_WashBody", "MCU_am_StandWater_Idle_01_WashArms", "MCU_am_StandWater_Idle_04_StirWater" };
        public static readonly string[] BegKneelLoops = { "MCU_am_KneesBeg_Idle_01", "MCU_am_KneesBeg_Idle_02_LookAround", "MCU_am_KneesBeg_Idle_04_Talk", "MCU_am_KneesBeg_Idle_03_Cough", "MCU_am_KneesBeg_Idle_05_ReceiveMoney" };
        public static readonly string[] BegStandLoops = { "MCU_am_StandBeg_Idle_01", "MCU_am_StandBeg_Idle_02_LookAround", "MCU_am_StandBeg_Idle_05_Talk", "MCU_am_StandBeg_Idle_03_Cough", "MCU_am_StandBeg_Idle_04_ReceiveMoney" };
        public static readonly string[] SitLoops = { "MCU_am_SitChairB_Idle_01", "MCU_am_SitChairB_Idle_06", "MCU_am_SitChairB_Idle_02_LookAround", "MCU_am_SitChairB_Idle_03_ScratchCheek", "MCU_am_SitChairB_Idle_08_ScratchCheek" };
        public static readonly string[] SitTalkLoops = { "MCU_am_SitChairB_Idle_04_Talk", "MCU_am_SitChairB_Idle_05_Talk", "MCU_am_SitChairB_Idle_07_TalkHandGesture" };
        public static readonly string[] CheerPoints = { "MCU_am_Stand_WatchPillory_PointAt_01", "MCU_am_Stand_WatchPillory_PointAt_02", "MCU_am_Stand_WatchPillory_PointAt_03" };
        public static readonly string[] StandIdles = { "MCU_am_Stand_Idle_01", "MCU_am_Stand_Idle_02", "MCU_am_Stand_Idle_03_LookAround" };
        public const string SitDown = "MCU_am_Stand_Trans_SitChairB_F01", SitUp = "MCU_am_SitChairB_Trans_Stand_F01";
        public const string BucketPickUp = "MCU_am_Stand_Trans_HoldBucket_PickUpFloor", BucketPutDown = "MCU_am_HoldBucket_Trans_Stand_PutDownFloor";
        public const string ScytheCut = "MCU_am_Scythe_Cut", PitchFork1 = "MCU_am_Rake_PitchFork_01", PitchFork2 = "MCU_am_Rake_PitchFork_02";
        public const string StoopWalk = "MCU_am_StandStoop_Walk_01_Fwd_NoRM", StoopIdle = "MCU_am_StandStoop_Idle_01";

#if UNITY_EDITOR
        internal static void ForgetForTests()
        {
            var names = new List<string>();
            foreach (var i in All) names.Add(i.name);
            HumanoidBody.ForgetClips(names);
            for (int k = 0; k < loaded.Length; k++) loaded[k] = false;
            wholeRead = false;
            Loads = 0;
        }
#endif
    }
}
