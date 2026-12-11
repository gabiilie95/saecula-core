using Ancient.Data;
using UnityEngine;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // Every number of the leader's combat (stamina, light and heavy blows, the parry, the stagger, the enemy's tell) and of the army's commands
    // (charge, follow, cohesion) in one place, so they can be tuned after play-testing without hunting through the code. Nothing here has been
    // played yet: they are first guesses, chosen so that stamina matters for the leader and never freezes a soldier.
    //
    //   ANCIENT_STAMINA=0 (or CombatTuning.Enabled = false) switches the whole feature off: no stamina, no heavy hold, no parry, no stagger, no tells
    //   and no extra damage. That is the game as it was before, and the "before" of the duel and battle tests.
    public static partial class CombatTuning          // (engine-free: WindupFor, which reads a Combatant, is in CombatantWindup.cs; tools/purelogic compiles this file)
    {
        public static bool Enabled = Switches.Raw("ANCIENT_STAMINA") != "0";

        // The dice of the stagger: a private stream, so a light blow's chance never shifts any other random draw of the game (tests seed it).
        static System.Random dice = new System.Random(7);
        public static float Roll() => (float)dice.NextDouble();
        public static void Seed(int seed) { dice = new System.Random(seed); }

        // ---- the leader's stamina
        public const float LeaderMax = 100f;
        public const float LeaderRegen = 24f;             // a second, once the delay has passed
        public const float LeaderRegenDelay = 0.9f;       // seconds after anything was spent before it comes back
        public const float LeaderRegenWhileGuarding = 0.4f;   // the share of the regeneration that is left while the guard is up
        public const float LightCost = AttackTable.LightCost;               // a light swing (a combo blow)
        public const float HeavyCost = AttackTable.HeavyCost;               // a heavy swing, before the weapon's own factor
        public const float RollCost = 20f;
        public const float SprintPerSecond = 7f;
        public const float SprintMin = 8f;                // a sprint cannot begin with less than this
        public const float BlockPerDamage = 0.55f;        // stamina taken by a blocked blow, for each point of its damage
        public const float BlockMinimum = 4f;             // ... but never less than this
        public const float FistGuardStops = 0.45f;        // the share of a blow a raised fist guard stops (the weapon away, ANCIENT_UNARMED_BLOCK); the weapon's guard stops 0.75 (a quarter gets through), a blocked blow costs the same stamina
        public const float FistGuardArc = 0.2f;           // ... and only a blow from the front: dot(facing, to the attacker) at least this (the parry's arc)
        public const float LowShare = 0.25f;              // under this share the bar turns red

        // ---- a soldier's stamina: lighter, and it never stops him (a tired man fights slower, he does not freeze)
        public const float SoldierMax = 40f;
        public const float SoldierRegen = 4.5f;
        public const float SoldierRegenDelay = 1.3f;
        public const float SoldierMeleeCost = AttackTable.SoldierMeleeCost;
        public const float SoldierShotCost = 1.2f;
        public const float SoldierChargeCost = 14f;       // a charge (see Charge below)
        public const float TiredBelow = AttackTable.TiredBelow;             // under this share a swing takes longer ...
        public const float TiredSlowest = AttackTable.TiredSlowest;          // ... up to this many times as long when there is none left
        public const float BarShowsBelow = 0.5f;          // the small bar over a soldier is drawn under this share

        // ---- the heavy swing: hold the attack button (LMB); Q is the crushing blow that ends a chain
        public const float HeavyHoldSeconds = AttackTable.HeavyHold;       // held this long (times the weapon's factor) the swing becomes a heavy one
        public const float HeavyMaxHold = AttackTable.HeavyMaxHold;           // held longer than this and the swing is let go by itself
        public const float HeavyMoveMult = AttackTable.HeavyMoveMult;         // walking pace while the blow is being drawn back
        public const float HeavyDamage = 2.2f;            // times the weapon's damage (a light blow is 1)
        public const float HeavyReach = 0.5f;             // metres added to the reach
        public const float HeavyMinDot = AttackTable.HeavyMinDot;           // the arc it covers
        public const float HeavyKnock = 8f;
        public const float HeavyRecovery = AttackTable.HeavyRecoveryMult;          // times the weapon's cooldown
        public const float HeavyStaggerSeconds = 0.9f;

        // Q, the crushing blow that follows a chain (it cost nothing before the stamina; it costs a heavy swing now)
        public const float CrushDamage = 2f, CrushChainDamage = 2.6f, CrushRecovery = AttackTable.CrushRecoveryMult;

        // How each weapon changes the heavy swing. Sword: balanced. Spear: long and narrow, quicker to draw, a little weaker. Axe and hammer: slow and heavy.
        public struct HeavyProfile { public float damage, reach, hold, cost, recovery, stagger, minDot; }
        static HeavyProfile Profile(AttackTable.HeavyRow r) => new HeavyProfile { damage = r.damage, reach = r.reach, hold = r.hold, cost = r.cost, recovery = r.recovery, stagger = r.stagger, minDot = r.minDot };          // (the numbers: Combat/AttackTable.cs section 6)
        public static HeavyProfile Heavy(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Spear: case WeaponKind.Javelin: return Profile(AttackTable.HeavyClass[1]);
                case WeaponKind.Axe: case WeaponKind.Falx: case WeaponKind.Hammer: case WeaponKind.Pick: return Profile(AttackTable.HeavyClass[2]);
                default: return Profile(AttackTable.HeavyClass[0]);
            }
        }

        // ---- weight: what a blow feels like. A blow's weight (0 to 1) comes from its damage and the weapon's heft, and scales the pause on impact, the shake of the
        // camera, the shove, the sound, and the dust (sparks on armour). Only the leader's own blows and the blows he takes are dressed like this (it is cheap, and it is his).
        public const float WeightBase = 0.9f, WeightSpan = 1.8f;      // weight = (damage multiplier x the weapon's heft - WeightBase) / WeightSpan
        public const float HitStopMax = 0.13f;                        // seconds of pause on a blow of weight 1 (none under HitStopFrom)
        public const float HitStopFrom = 0.3f;
        public const float ShakeMin = 0.04f, ShakeMax = 0.42f;        // camera trauma on a blow of weight 0 and of weight 1
        public const float KnockExtra = 0.8f;                         // the shove of a blow of weight 1 is this much more again
        public const float DustFrom = 0.5f;                           // a blow this heavy raises a puff of dust (sparks on armour)
        public const float ThudVolume = 0.9f, ThudPitch = 0.85f;      // the low note under a heavy blow, at weight 1 (pitch 1 is the usual)
        public const float TakenHitStopMax = 0.07f;                   // the pause when the leader takes a heavy blow (a blow of a third of his health or more)
        public const float HeavyCommitSeconds = AttackTable.HeavyCommit;                // after a heavy blow no roll or guard until this long: it is committed to
        public const float HeavyRecoverMoveMult = AttackTable.HeavyRecoverMoveMult;              // and he walks at this share of his pace for the same time
        public const bool HeavyCancelable = false;                    // a heavy blow drawn back past its threshold cannot be put down by a roll or a guard
        public static float WeaponHeft(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Spear: case WeaponKind.Javelin: return 0.8f;
                case WeaponKind.LongSword: case WeaponKind.Falcata: return 1.1f;
                case WeaponKind.Axe: return 1.25f;
                case WeaponKind.Falx: return 1.3f;
                case WeaponKind.Pick: return 1.25f;
                case WeaponKind.Hammer: return 1.35f;
                default: return 1f;
            }
        }
        public static float Weight(float damageMult, WeaponKind k) => Mathf.Clamp01((damageMult * WeaponHeft(k) - WeightBase) / WeightSpan);
        public static float HitStopFor(float weight) => weight < HitStopFrom ? 0f : HitStopMax * Mathf.InverseLerp(HitStopFrom, 1f, weight);
        public static float ShakeFor(float weight) => Mathf.Lerp(ShakeMin, ShakeMax, weight);

        // ---- the parry and the stagger
        public const float ParryWindow = 0.22f;           // a guard raised this recently when the blow lands is a parry
        public const float ParryArc = 0.2f;               // the blow must come from the front: dot(facing, to the attacker) at least this
        public const float ParryStaggerSeconds = 1.1f;    // what the parried attacker suffers
        public const float GuardBreakStaggerSeconds = 1.0f;   // what the guard breaking costs the leader
        public static float LightStaggerChance = 0.05f;   // a light blow staggers about one time in twenty (a field, not a constant: the tests that measure damage switch it off)
        public const float LightStaggerSeconds = 0.35f;
        public const float StaggerVulnerability = 1.35f;  // blows on a staggered man hit this much harder
        public const float StaggerKnock = 3f;             // pushed back along the blow
        public const float ChargedStaggerSeconds = 0.8f;  // a cavalry charge landing counts as a heavy blow

        // ---- the enemy's tell: a short wind-up before a blow aimed at the leader lands, so a roll or a parry has something to answer
        public static float WindupMelee = AttackTable.WindupMelee;          // soldiers and bandits (fields, not constants, so that the leader lab can move them: Dev/LeaderLab.cs)
        public static float WindupBeast = AttackTable.WindupBeast;          // wolves, boars and bears
        public static float WindupRider = AttackTable.WindupRider;
        public static float EnemyDamageVsLeader = 1.35f;   // blows on the leader hit this much harder
        public const float TellPulse = 0.9f;              // how strongly the attacker flashes
        public static readonly Color TellColor = new Color(1f, 0.55f, 0.15f);

        // ---- army commands (Rts/RtsUnit.Orders.cs)
        public const float ChargeSeconds = 6f;            // how long a charge's speed bonus lasts
        public const float ChargeSpeedBonus = 1.3f;       // times the pace
        public const float FollowRange = 70f;             // the army within this many metres answers "follow me"
        public const float MarchStraggle = 4f;            // a man this far behind (or ahead of) his squad's middle along the march hurries (eases off)
        public const float MarchCatchUp = 1.2f;           // ... by up to this much more speed
        public const float MarchAheadSlow = 0.85f;        // ... or this much less
        public const float FollowBack = 3.5f;             // the middle of the army's front stands this far behind the leader

        // The paragraph of the help panel (F1).
        public const string HelpText = "Fighting: you have a stamina bar (green, under your health). Swings, rolls, sprinting and blocked blows spend it and it comes back when you stop; with none you cannot swing or roll, and a guard that runs dry breaks and staggers you. Click for the sword combo: nothing on the screen marks the timing, the rhythm is yours to find by feel. Wait until the last swing has all but settled and the next blow rings fuller, with a deep thunk under the steel, hits harder, throws the foe back and costs you less breath; click too soon and it is dull and light and wears you out fast, so mashing gets you nowhere. Hold the click to draw back a heavy blow and let go to strike (slow, costly, it staggers). Right-click and hold to block: you keep facing where the camera looks, the walking keys step across and back, and a blow on the shield is taken down to a quarter for some of your breath; raise it just before a blow lands for a parry: no harm, no stamina lost, and the attacker reels. Watch for the flash and raised weapon of an enemy winding up a blow: roll through it or parry it. Soldiers tire too: a worn-out man fights slower, never stops.";

        public const string CommandsHelpText = "Army commands (select soldiers in the overview): X stop (clear the order and stand; they stay put when you take control), H hold (do not chase), F attack-move, C charge (then click a foe or the ground: everyone rushes it at a quicker pace for a few seconds, ignoring formation, and loses some stamina), L follow (they follow you at their places in the block; press it again to release them). On foot, three buttons under your health bar give the army within 70 m its orders: Follow (L; press it again to release them where they stand), Attack (C: they attack-move to the nearest foe in front of you, else to the ground you look at, and come back to what they were doing when the fight is over) and Hold (X: they stand their ground where they are and do not follow). Taking control of the leader gives the army no order: the men carry on as they were until you call them. Hold Alt to use the mouse on them; on the pad, D-pad right opens a ring (up Follow, right Attack, down Hold). Squads march together at their slowest man's pace, but not when charging. A plain right-click walks and a double right-click runs (see Walking and formations).";
    }
}
