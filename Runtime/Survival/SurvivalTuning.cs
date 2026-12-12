namespace Ancient.Survival
{
    // Every number of the rules (docs/SURVIVAL.md). Times are seconds of play, shares are 0 to 1, the needs run 0 to 100.
    public static class SurvivalTuning
    {
        // ---- fed
        public const float HungerMinutes = 24f;                 // fed 100 to 0 with nothing eaten (winter: x Seasons.UpkeepMult, 1.8)
        public const float EatBelow = 40f;                      // he eats a ration under this
        public const float RationFood = 2f;                     // food in a ration
        public const float RationFed = 40f;                     // what a ration gives
        public const float EatReach = 12f;                      // a store, a home or the town centre this near has the food (the backpack has it anywhere)
        public const float HungryBelow = 25f, WellFedAbove = 60f;
        public const float HungryMax = 0.85f, StarvingMax = 0.70f;          // the share of his stamina bar that is left
        public const float HungryRegen = 0.80f, StarvingRegen = 0.60f, WellFedRegen = 1.10f;

        // ---- rested
        public const float RestMinutes = 40f;                   // rested 100 to 0 awake
        public const float BedPerSecond = 4f;                   // standing still indoors: at home, in the barracks, in his own house
        public const float HearthPerSecond = 1f;                // standing still in any other hall of his
        public const float StillSpeed = 0.35f;                  // m/s: slower than this is standing still
        public const float QuietSeconds = 6f;                   // not struck this long to rest
        public const float TiredBelow = 25f, RestedAbove = 60f;
        public const float TiredRegen = 0.85f, RestedRegen = 1.06f, TiredSprint = 0.95f;

        // ---- wounds
        public const int MaxWounds = 3;
        public const float WoundBlowShare = 0.25f;              // a blow that takes this share of his health...
        public const float WoundLowShare = 0.30f;               // ...or that brings him down under this share (the blow that crosses it)
        public const float WoundGap = 10f;                      // a second wound needs this long after the last
        public const float WoundSeconds = 240f;                 // a wound closes by itself in four minutes (light)
        public const float WoundHp = 0.08f, WoundRegen = 0.05f; // each wound: this much of his health and of his stamina regeneration
        public const float MedicSeconds = 20f;                  // a medic or a mending building by him this long closes one wound
        public const float HomeRestSeconds = 60f;               // so does this long at rest at home

        // ---- gear
        public const float WeaponPerBlow = 0.0012f;             // a landed light blow wears the weapon this much (of its condition 0 to 1)...
        public const float HeavyBlowMult = 2.5f;                // ...a heavy one this many times as much
        public const float ArmourPerMaxHealth = 0.08f;          // armour, helmet and shield wear this much for every maximum-health's worth of damage taken (blocked blows count in full for the shield)
        public const float BootsPerMetre = 0.00005f;            // boots wear by the distance walked: 20 km takes a pair to nothing (about five hours of walking)
        public const float WornBelow = 0.5f, WornFactor = 0.85f, BrokenFactor = 0.6f;   // under half the piece gives x0.85 of its bonus, at nothing x0.6; it is never lost
        public const float RepairChunk = 0.40f;                 // one Good.Tools mends this much of a piece
        public const float RepairGold = 10f;                    // and the smith's fee, once for the visit
        public const float SmithReach = 14f;                    // the counter is offered this near an armory, a blacksmith or a toolsmith
        public const float AutoSmithReach = 8f;                 // a smith at work mends it by himself this near, once under AutoMendBelow
        public const float AutoMendBelow = 0.5f;

        // ---- the screen
        public const float ShowBelow = 0.70f, AmberBelow = 0.40f, RedBelow = 0.15f;      // a pip shows under 70%, amber under 40%, red under 15%
        public const float ToastGap = 180f;                     // at most one of the system's own toasts in three minutes
        public const float RecoverAt = 40f;                     // a warning is given again only after the need has been mended past this
    }
}
