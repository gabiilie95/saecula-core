using UnityEngine;

namespace Ancient.Combat
{
    // THE attack-timing table (job ce1, 2026-11-25): every number that says WHEN a blow happens and WHAT it costs, in one engine-free file. Before it the same facts sat in BlowTempoTable, MoveSet, PackAttacks,
    // ImpactLockRules, OwnJabTable, BashKick, CombatTuning, MeleeFeel and AttackTokens; those classes now READ this table (their old names stay as aliases, so no caller changed and the game plays exactly as before:
    // Dev/AttackPin.cs pins every value against Editor/Golden/attacks.golden.txt, pure-logic area `attacktable` and editor section `attackpin`).
    //
    //   WHERE TO TUNE "slower, a clear wind-up":  section 10 (the deliberate wind-up's multipliers on every body, ANCIENT_COMBAT_WINDUP), section 2 (the leader's tell of each move, `tell` / `tellMax`, seconds, before CombatTempo and the blow tempo), section 1 (the tempo presets' x on every tell, recovery,
    //   the impact lock and the soldiers' tells and swings) and section 7 (a soldier's own tell, WindupMelee and the rest). The hold before a heavy blow is section 6; the contact's pause is section 5.
    //
    // The sections:  1 the blow-tempo presets (ANCIENT_BLOW_TEMPO)   2 the leader's moves: tell, tell cap, recovery, pose   3 bash, kick and the owner's own jab   4 the pack's takes: the hit window of each clip, which
    // take plays which blow   5 the impact lock (hold, shove)   6 heavy and charged blows: the hold, the profile of each weapon, the stamina costs   7 the soldiers' wind-up, tiredness and cost   8 the attack tokens
    // and the ring   9 the leader's melee curve (MeleeFeel's timing numbers)   10 the deliberate wind-up (x on top of the preset).
    public static class AttackTable
    {
        // ---------------------------------------------------------------- 1. the blow-tempo presets (Combat/BlowTempo.cs says what each column does; owner 2026-11-23)
        public const BlowPreset PlayDefault = BlowPreset.Weighty;
        public const float JabMethodicalTell = 0.30f, JabMethodicalRecovery = 0.50f;       // the owner's jab at Methodical (owner 2026-11-21: "in between, about 0.8 s")
        // (the row maker lives here, not in BlowTempoTable: BlowTempoTable.Rows is this array, and a static of each reading the other would leave Rows empty when this class is touched first)
        static BlowTempoTable.Row MakeRow(string name, float tell, float recovery, float settle, float lock_, float easeIn, float easeOut, float jabTell, float jabRecovery, float soldierTell, float soldierRecovery) =>
            new BlowTempoTable.Row { name = name, tell = tell, recovery = recovery, settle = settle, lock_ = lock_, easeIn = easeIn, easeOut = easeOut, jabTell = jabTell, jabRecovery = jabRecovery, soldierTell = soldierTell, soldierRecovery = soldierRecovery };

        public static readonly BlowTempoTable.Row[] Tempo =
        {
            // name         tell  recov  settle lock  easeIn easeOut jabTell jabRec soldTell soldRec
            MakeRow("Methodical", 1.00f, 1.00f, 0.00f, 1.00f, 1.5f, 1.6f, JabMethodicalTell, JabMethodicalRecovery, 1.00f, 1.00f),   // today's play default, exactly
            MakeRow("Weighty",    1.12f, 1.10f, 0.04f, 1.30f, 1.8f, 1.2f, 0.34f, 0.58f, 1.10f, 1.08f),                                // the recommended one: the play default
            MakeRow("Heavy",      1.25f, 1.22f, 0.08f, 1.50f, 2.1f, 0.9f, 0.40f, 0.68f, 1.22f, 1.18f),
        };

        // ---------------------------------------------------------------- 2. the leader's moves (Combat/MoveSet.cs builds the Moves from these)
        // tell: seconds from the click to the blade's contact (the wind-up); tellMax: never longer than this whatever the tempo; recovery: seconds from contact until he is free, for the Consul's 0.54 s swing;
        // poseFrom: where in the clip's raise the pose begins at the click (0 the start of the raise, 1 contact). The strike is the contact, `tell` after the click.
        public readonly struct Leader
        {
            public readonly float tell, tellMax, recovery, poseFrom;
            public Leader(float tell, float tellMax, float recovery, float poseFrom) { this.tell = tell; this.tellMax = tellMax; this.recovery = recovery; this.poseFrom = poseFrom; }
        }
        public static readonly Leader Sword1 = new Leader(0.15f, 0.16f, 0.35f, 0.35f), Sword2 = new Leader(0.13f, 0.16f, 0.33f, 0.35f), Sword3 = new Leader(0.26f, 0.30f, 0.52f, 0.00f);
        public static readonly Leader Stab = new Leader(0.13f, 0.16f, 0.33f, 0.20f), Thrust1 = new Leader(0.15f, 0.16f, 0.35f, 0.35f);
        public static readonly Leader Spear1 = new Leader(0.14f, 0.16f, 0.38f, 0f), Spear2 = new Leader(0.12f, 0.16f, 0.36f, 0f), Spear3 = new Leader(0.24f, 0.28f, 0.52f, 0.20f);
        public static readonly Leader Axe1 = new Leader(0.16f, 0.16f, 0.33f, 0.45f), Axe2 = new Leader(0.22f, 0.28f, 0.31f, 0.35f), Axe3 = new Leader(0.30f, 0.34f, 0.48f, 0.00f);
        public static readonly Leader Falx1 = new Leader(0.16f, 0.16f, 0.33f, 0.40f), Falx2 = new Leader(0.20f, 0.28f, 0.31f, 0.35f), Falx3 = new Leader(0.30f, 0.34f, 0.48f, 0.00f);
        public static readonly Leader Tool1 = new Leader(0.16f, 0.16f, 0.33f, 0.35f), Tool2 = new Leader(0.22f, 0.28f, 0.31f, 0.25f), Tool3 = new Leader(0.30f, 0.34f, 0.48f, 0.00f);
        // the people's own finishers (F4)
        public static readonly Leader RomeFin = new Leader(0.26f, 0.30f, 0.40f, 0.00f), CeltsFin = new Leader(0.30f, 0.34f, 0.50f, 0.00f), CarthFin = new Leader(0.28f, 0.30f, 0.30f, 0.00f), DacFin = new Leader(0.30f, 0.30f, 0.30f, 0.00f);
        public const float RomeFinSecond = 0.17f, CarthFinSecond = 0.27f, DacFinSecond = 0.30f;            // seconds after the finisher's first contact that its second one lands
        // the drawn-back blow (MoveSet "heavy"), the crushing blow (Q: "crush") and the chain's crushing end ("crush2"): the times are the same for every weapon class, the pose differs (keyed clips start at 0)
        public const float HeavyTell = 0.12f, HeavyTellMax = 0.20f, HeavyRecovery = 0.9f, HeavyCommit = 0.55f;      // contact this long after the release, then this recovery; he is committed this long (MeleeFeel.Heavy*)
        public const float HeavyPose = 0.70f, HeavyPoseKeyed = 0f;
        public const float CrushTell = 0.22f, CrushTellMax = 0.26f, CrushRecovery = 0.80f, Crush2Tell = 0.24f, Crush2TellMax = 0.28f, Crush2Recovery = 0.85f;
        public const float CrushPose = 0.70f, CrushPoseKeyed = 0f, CrushPoseSpear = 0.4f;

        // ---------------------------------------------------------------- 3. bash, kick and the owner's own jab
        public const float BashHold = 0.25f;                                  // seconds the attack button is held with the guard up before the bash or the kick begins
        public const float BashTell = 0.26f, BashRecovery = 0.50f, BashCost = 14f, BashCooldown = 1.4f;
        public const float KickTell = 0.30f, KickRecovery = 0.55f, KickCost = 12f, KickCooldown = 1.2f;
        public const float JabTellMax = 0.16f, JabPlayRate = 0.9f, JabLightThrustRecoveryMult = 1.35f;     // the jab's tell never longer; the raise is played at this share of the captured speed; the light thrust recovers this much slower
        public const float JabRaiseSeconds = 0.33f, JabMaxRecoverySpeed = 1.8f;

        // ---------------------------------------------------------------- 4. the pack's takes (Combat/PackAttacks.cs): the window of each clip, and which take plays which blow
        // clip, length s, contact s, the right hand's fast span from s, lead and follow-through seconds (of the take) the window adds around the fast span; `window` = (from, contact, to) as fractions of the clip.
        public struct Take { public string name; public float len, contact, fastFrom, lead, follow; public Vector3 window; }
        static Take T(string n, float len, float contact, float fastFrom, float lead, float follow)
        {
            float from = Mathf.Max(0f, fastFrom - lead), to = Mathf.Min(len, contact + follow);
            return new Take { name = n, len = len, contact = contact, fastFrom = fastFrom, lead = lead, follow = follow, window = new Vector3(from / len, contact / len, to / len) };
        }
        public const float LightLead = 0.30f, LightFollow = 0.50f, HeavyLead = 0.50f, HeavyFollow = 0.70f, ThrustLead = 0.30f, ThrustFollow = 0.50f;
        public static readonly Take[] Takes =
        {
            T("RM_combo_01_attack_01", 1.50f, 0.58f, 0.55f, LightLead, LightFollow),
            T("RM_combo_01_attack_02", 0.83f, 0.33f, 0.32f, LightLead, LightFollow),
            T("RM_combo_01_attack_03", 1.17f, 0.40f, 0.28f, LightLead, LightFollow),
            T("RM_combo_04_attack_03", 2.30f, 0.38f, 0.25f, LightLead, LightFollow),
            T("RM_combo_06_attack_03", 2.13f, 0.63f, 0.55f, LightLead, LightFollow),
            T("RM_attack_04", 2.50f, 0.77f, 0.62f, ThrustLead, ThrustFollow),
            T("RM_attack_02", 2.37f, 0.93f, 0.85f, ThrustLead, ThrustFollow),
            T("IP_attack_08", 1.60f, 0.40f, 0.33f, 0.25f, 0.60f),          // (the shield strike: the LEFT hand 7.7 m/s at 0.40 s, 0.85 m ahead; the right hand is quiet: smoke section yummyshield)
            T("RM_attack_kick_10", 2.37f, 0.65f, 0.57f, 0.30f, 0.60f),
            T("RM_combo_05_attack_01", 3.33f, 2.12f, 1.95f, HeavyLead, HeavyFollow),
            T("RM_attack_07", 2.23f, 0.87f, 0.68f, HeavyLead, HeavyFollow),          // (the heavy since sh1: a lunging cut from behind the board; YUMMYATK: hand 6.6 m/s at 0.87 s, reach 0.81 m)
            T("RM_attack_05", 1.73f, 0.35f, 0.28f, HeavyLead, HeavyFollow),          // (the crushing blow since sh2: a short, square cut over the board; YUMMYATK: contact at 0.35 s, reach 1.03 m)
            T("RM_attack_03", 1.83f, 0.80f, 0.62f, HeavyLead, HeavyFollow),          // (a soldier's compact swing since an8: shoulders -82 to +33)
            T("RM_combo_07_attack_01", 3.00f, 1.73f, 1.48f, HeavyLead, HeavyFollow),
            T("RM_combo_07_attack_02", 2.00f, 1.22f, 1.12f, HeavyLead, HeavyFollow),
        };
        // The pack's other long blows, listed only for a trial of the heavy take (ANCIENT_PACK_TAKE_TRIAL=1, the smoke section shieldspear's SHSPTAKE lines): the YUMMYATK measures.
        public static readonly Take[] TrialTakes =
        {
            T("RM_combo_05_attack_02", 4.17f, 2.37f, 2.25f, HeavyLead, HeavyFollow),
            T("RM_combo_03_attack_01", 1.83f, 1.07f, 0.98f, HeavyLead, HeavyFollow),
            T("RM_combo_06_attack_01", 2.67f, 1.47f, 1.32f, HeavyLead, HeavyFollow),
            T("RM_attack_06", 2.50f, 1.22f, 1.08f, HeavyLead, HeavyFollow),
            T("RM_combo_02_attack_03", 2.17f, 0.73f, 0.57f, HeavyLead, HeavyFollow),
            T("RM_combo_04_attack_01", 1.83f, 0.77f, 0.67f, HeavyLead, HeavyFollow),
            T("IP_attack_01", 2.30f, 0.90f, 0.78f, HeavyLead, HeavyFollow),
            T("RM_combo_02_attack_01", 1.67f, 0.72f, 0.58f, HeavyLead, HeavyFollow),
            T("RM_combo_02_attack_02", 1.17f, 0.20f, 0.15f, HeavyLead, HeavyFollow),
            T("RM_combo_03_attack_02", 1.47f, 0.68f, 0.52f, HeavyLead, HeavyFollow),
            T("RM_combo_03_attack_03", 2.70f, 0.48f, 0.25f, HeavyLead, HeavyFollow),
            T("RM_combo_04_attack_02", 1.50f, 0.27f, 0.12f, HeavyLead, HeavyFollow),
            T("RM_combo_06_attack_02", 1.83f, 0.95f, 0.72f, HeavyLead, HeavyFollow),
            T("RM_combo_07_attack_03", 3.60f, 1.60f, 1.42f, HeavyLead, HeavyFollow),
        };
        public const string TakeSword1 = "RM_combo_01_attack_01", TakeSword2 = "RM_combo_01_attack_02", TakeSword3 = "RM_combo_01_attack_03";
        public const string TakeHeavy = "RM_attack_07", TakeCrush = "RM_attack_05", TakeCrush2 = "RM_attack_07";          // the heavy since sh1, Q and the chain's crushing end since sh2 (ANCIENT_HEAVY_TAKE, ANCIENT_CRUSH_TAKE, ANCIENT_CRUSH2_TAKE pick others)
        public const string TakeOldCrush = "RM_combo_07_attack_01", TakeOldCrush2 = "RM_combo_07_attack_02";            // ANCIENT_COMPACT_CRUSH=0
        // A soldier's swings, one after the other by his own count: the old five, and the compact ones since an8 (ANCIENT_SOLDIER_COMPACT_TAKES=0 gives the old five back).
        public static readonly string[] SoldierSwingsOld = { "RM_combo_01_attack_01", "RM_combo_01_attack_03", "RM_combo_04_attack_03", "RM_combo_01_attack_02", "RM_combo_06_attack_03" };
        public static readonly string[] SoldierSwingsCompact = { "RM_attack_07", "RM_attack_03", "RM_attack_07", "RM_attack_07", "RM_attack_03" };

        // ---------------------------------------------------------------- 5. the impact lock (Combat/ImpactLockRules.cs): how long the two bodies of a blow that connected are held, and the shove
        public const float LockCap = 0.100f, LockFloor = 0.040f;                          // seconds: a hold is never longer than 100 ms, a block's never shorter than 40 ms
        public static readonly float[] LockHold = { 0.050f, 0.060f, 0.070f, 0.070f, 0.095f, 0.100f };          // by LockWeight (fist, dagger, one hand, spear, axe, two hand)
        public const float LockHeavyMult = 1.2f, LockBlockMult = 0.6f, LockParryMult = 0.8f;                  // a heavy blow a fifth longer; a block shorter and sharper; a parry a little shorter
        public static readonly float[] LockShove = { 0.02f, 0.03f, 0.05f, 0.05f, 0.08f, 0.10f };              // the struck body's shove along the blow, at full strength; cosmetic, the bones only
        public const float LockShoveCap = 0.12f, LockShoveBlocked = 0.35f, LockDrag = 0.15f, LockRebound = 0.14f, LockTwist = 9f;

        // ---------------------------------------------------------------- 6. heavy and charged blows: the hold (Combat/CommanderController.Heavy.cs, Wind.cs) and the stamina (Combat/CombatTuning.cs)
        public const float HeavyHold = 0.4f;               // held this long (times the weapon's factor) the swing becomes a heavy one
        public const float HeavyMaxHold = 1.6f;            // held longer than this and the swing is let go by itself
        public const float HeavyMoveMult = 0.45f;          // walking pace while the blow is being drawn back
        public const float HeavyRecoveryMult = 1.9f;       // times the weapon's cooldown
        public const float HeavyBuffer = 0.4f;             // a charged blow let go while the last still recovers is kept this long
        public const float HeavyRecoverMoveMult = 0.55f;   // he walks at this share of his pace while he recovers from a heavy blow (for HeavyCommit)
        public const float CrushRecoveryMult = 1.8f;
        public const float LightCost = 10f, HeavyCost = 26f;     // stamina: a light swing (a combo blow), a heavy swing before the weapon's own factor
        public const float SpearCockSeconds = 0.3f, CxCockAt = 0.75f;      // the draw back of the held heavy thrust; how far to its thrust the polearm clip is held drawn back (0 its window's start, 1 the contact)
        // How each weapon changes the heavy swing, by class 0 balanced (the sword), 1 long and narrow (spear, javelin: quicker to draw, a little weaker), 2 slow and heavy (axe, falx, hammer, pick).
        public struct HeavyRow { public float damage, reach, hold, cost, recovery, stagger, minDot; }
        public const float HeavyMinDot = -0.1f;
        public static readonly HeavyRow[] HeavyClass =
        {
            new HeavyRow { damage = 1f, reach = 0f, hold = 1f, cost = 1f, recovery = 1f, stagger = 1f, minDot = HeavyMinDot },
            new HeavyRow { damage = 0.9f, reach = 1.0f, hold = 0.85f, cost = 0.9f, recovery = 0.95f, stagger = 0.9f, minDot = 0.45f },
            new HeavyRow { damage = 1.3f, reach = 0.0f, hold = 1.3f, cost = 1.25f, recovery = 1.25f, stagger = 1.25f, minDot = -0.2f },
        };

        // ---------------------------------------------------------------- 7. the soldiers' and beasts' blows (CombatantWindup.For, Combatant)
        public const float WindupMelee = 0.38f, WindupBeast = 0.32f, WindupRider = 0.45f;       // seconds of tell before a blow aimed at the leader lands
        public const float SoldierMeleeCost = 3f;                                          // stamina of a soldier's swing
        public const float TiredBelow = 0.3f, TiredSlowest = 1.35f;                        // under this share of stamina a swing takes longer, up to this many times as long with none left

        // ---------------------------------------------------------------- 8. the attack tokens (Combat/AttackTokens.cs, Rts/LeaderTokens.cs): how many strike the leader at once, and the ring
        public const float TokenHold = 2.5f, TokenWantMemory = 0.5f, TokenReleaseWait = 1.0f, TokenTick = 0.1f, TokenSettle = 0.12f, TokenStarve = 2.0f;
        public const int TokenMax = 2;                                                    // tokens in play before MaxFor
        public const float RingRadius = 3.6f, RingDegPerSec = 14f;
        public static int TokensFor(int companions) => companions < 3 ? 2 : companions < 9 ? 3 : 4;      // 2 for a leader nearly alone (under 3 men with him), 3 with 3 to 8, 4 with 9 or more

        // ---------------------------------------------------------------- 9. the leader's melee curve (Combat/MeleeFeel.cs holds these as tunable fields, started from here)
        public const float ConsulCooldown = 0.54f;                // the swing time the move table is written for
        public const float TempoMin = 0.7f, TempoMax = 1.8f;      // the scale of recoveries by the leader's attackCooldown, kept within these
        public const float AnticipationTempo = 0.5f;              // and the anticipation follows it by this power only
        public const float LightAnticipationMax = 0.16f;          // the tell of a first blow never longer (online: a human reacts in about this)
        public const float EaseIn = 1.5f, EaseOut = 1.6f;         // the clip's curve
        public const float ActiveWindow = 0.08f;                  // seconds after contact the blade is still 'in the air'
        public const float GuardFrom = 0.35f;                     // the guard can be raised from this share of the recovery
        public const float WindShare = 0.7f;                      // a click still held when its raise has gone this share of the tell waits at the top

        // ---------------------------------------------------------------- 10. the deliberate wind-up (feature/combat-windup; owner 2026-11-25: "combat is still too fast and not methodical, make the wind-up clearly visible")
        // Multipliers ON TOP of the blow-tempo preset (section 1), for every body, while the blow tempo is in force (the Methodical combat tempo; Brisk is untouched); CombatWindup.cs applies them, ANCIENT_COMBAT_WINDUP=0
        // takes them off. Not in the pin (a new section, read by no old class). With the play defaults (Weighty, x1.35 Methodical) a leader's first light blow's wind-up goes from about 0.24 s to 0.39 s, a finisher's
        // from 0.39 s to 0.63 s, a soldier's tell at the leader from 0.56 s to 0.73 s; the leader's raise is the mocap clip played over the tell (MoveSet.Timing), so the clip itself is slower, not held.
        public const float WindupLeaderTell = 1.6f, WindupLeaderRecovery = 1.15f;
        public const float WindupSoldierTell = 1.3f, WindupSoldierRecovery = 1.15f;
    }
}
