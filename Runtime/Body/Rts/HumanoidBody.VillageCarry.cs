using UnityEngine;

namespace Ancient.Rts
{
    // A load carried in the hands with Village Life's carry takes (Rts/VillageLifeClips.cs, docs/plans/village-life-audit.md): a basket on the arm, a bucket in the right hand, a sack on the back, a load on the
    // shoulder, an armful, a large plate held in front. Like the armful (HumanoidBody.ArmCarry) only the upper body is played, over the usual legs: the in-place walk (the `_NoRM` take) while he walks, the
    // carry's own idle while he stands, looped for as long as the style is set. Whoever shows the load calls CarryStyle (LifePoses for the shopper's basket, RtsUnit.Ambient.Village for the water
    // carrier, the dropped loads for whoever picks one up); None ends it. Switch ANCIENT_VL_CARRY (with ANCIENT_VILLAGE_LIFE). Local animation only: nothing is saved or sent.
    public enum CarryKind : byte { None, Basket, Bucket, Back, Shoulder, Arms, Plate, Rake, Scythe }

    public partial class HumanoidBody
    {
        CarryKind vlCarry;
        public CarryKind CarryingStyle => vlCarry;

        static string CarryWalk(CarryKind k)
        {
            switch (k)
            {
                case CarryKind.Basket: return "MCU_am_CarryBasket_Walk_01_Fwd_NoRM";
                case CarryKind.Bucket: return "MCU_am_CarryRHand_Walk_01_Fwd_NoRM";
                case CarryKind.Back: return "MCU_am_CarryOnBack_Walk_01_Fwd_NoRM";
                case CarryKind.Shoulder: return "MCU_am_CarryShoulderR_Walk_01_Fwd_NoRM";
                case CarryKind.Arms: return "MCU_am_CarryInArms_Walk_01_Fwd_NoRM";
                case CarryKind.Plate: return "MCU_am_CarryPlateLarge_Walk_01_Fwd_NoRM";
                case CarryKind.Rake: return "MCU_am_CarryRake_Walk_01_Fwd_Loop_NoRM";
                case CarryKind.Scythe: return "MCU_am_CarryScythe_Walk_01_Fwd_Loop_NoRM";
            }
            return null;
        }

        static string CarryIdle(CarryKind k)
        {
            switch (k)
            {
                case CarryKind.Basket: return "MCU_am_CarryBasket_Idle_01";
                case CarryKind.Bucket: return "MCU_am_CarryRHand_Idle_01";
                case CarryKind.Back: return "MCU_am_CarryOnBack_Idle_01";
                case CarryKind.Shoulder: return "MCU_am_CarryShoulderR_Idle_01";
                case CarryKind.Arms: return "MCU_am_CarryInArms_Idle_01";
                case CarryKind.Plate: return "MCU_am_CarryPlateLarge_Idle_01";
                case CarryKind.Rake: return "MCU_am_CarryRake_Idle_01";
                case CarryKind.Scythe: return "MCU_am_CarryScythe_Idle_01";
            }
            return null;
        }

        // The pick-up from the floor and the put-down for each load (whole body, played once: the dropped loads, Rts/GroundLoads.cs).
        public static string CarryPickUp(CarryKind k)
        {
            switch (k)
            {
                case CarryKind.Basket: return "MCU_am_Stand_Trans_CarryBasket_PickUpFloor";
                case CarryKind.Bucket: return "MCU_am_Stand_Trans_CarryRHand_PickUpFloor";
                case CarryKind.Back: return "MCU_am_Stand_Trans_CarryOnBack";
                case CarryKind.Shoulder: return "MCU_am_Stand_Trans_CarryShoulderR_PickUpFloor";
                case CarryKind.Arms: return "MCU_am_Stand_Trans_CarryInArms_PickUpFloor";
                case CarryKind.Plate: return "MCU_am_Stand_Trans_CarryPlateLarge_PickUpTable";
            }
            return null;
        }

        public static string CarryPutDown(CarryKind k)
        {
            switch (k)
            {
                case CarryKind.Basket: return "MCU_am_CarryBasket_Trans_Stand_PutDownFloor";
                case CarryKind.Bucket: return "MCU_am_CarryRHand_Trans_Stand_PutDownFloor";
                case CarryKind.Back: return "MCU_am_CarryOnBack_Trans_Stand";
                case CarryKind.Shoulder: return "MCU_am_CarryShoulderR_Trans_Stand_PutDownFloor";
                case CarryKind.Arms: return "MCU_am_CarryInArms_Trans_Stand_PutDownFloor";
                case CarryKind.Plate: return "MCU_am_CarryPlateLarge_Trans_Stand_PutDownTable";
            }
            return null;
        }

        // Sets the load's carry (None: lets it fade out). False when the pack's clips are off or missing: the caller keeps its old look.
        public bool CarryStyle(CarryKind k)
        {
            if (k == vlCarry) return k == CarryKind.None || VillageLifeClips.CarryOn;
            var was = vlCarry;
            vlCarry = VillageLifeClips.CarryOn && k != CarryKind.None && Clip(CarryWalk(k)) != null ? k : CarryKind.None;
            if (was != CarryKind.None && upperCh != null)
            {
                string now = ActionClip(false, out _);
                if (now != null && (now == CarryWalk(was) || now == CarryIdle(was))) upperCh.left = Mathf.Min(upperCh.left, FadeOut);
            }
            return vlCarry == k;
        }

        // From ArmCarryTick, each frame: the walk or the idle of the carry, asked for again as its cycle ends. True while a carry has the arms (the armful then stays off).
        bool VillageCarryTick()
        {
            if (vlCarry == CarryKind.None || !graph.IsValid() || upperCh == null) return false;
            if (!VillageLifeClips.CarryOn) { CarryStyle(CarryKind.None); return false; }
            string walk = CarryWalk(vlCarry), idle = CarryIdle(vlCarry);
            string want = smoothSpeed > 0.35f ? walk : idle;
            if (!upperCh.index.ContainsKey(want)) want = walk;
            if (!upperCh.index.ContainsKey(want)) return false;
            string now = ActionClip(false, out _);
            if (now != null && now != walk && now != idle) return true;                     // (a gesture, a drink, a stroke has the arms for now)
            if (now == want && ActionTimeLeft(false) > 0.12f) return true;
            var clip = Clip(want);
            if (clip != null) Play(want, clip.length, false, 0f, 1f, false, true);
            return true;
        }
    }
}
