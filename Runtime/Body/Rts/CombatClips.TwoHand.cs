using UnityEngine;

namespace Ancient.Rts
{
    // The legs of the leader's two-handed style (Combat/TwoHandStyle.cs, ANCIENT_LEADER_TWOHAND, on by default; docs/plans/leader-twohanded-findings.md): the great sword pack under the falx, the axe pack
    // under the axe held in both hands. One set a weapon: the pack's stance, its block as the second standing loop (taken while his guard is up: `brace`), and a ring of four steps (the walk ahead and
    // back the soldiers' stances already play, and the pack's two strafes, new in the folders) with their lurch given back (CombatClips.Lurch.cs). Above a walk his own legs take over, as for the
    // soldiers: the packs' runs slid 0.41 and 0.48 m per m (docs/plans/anim-combat-findings.md).
    // Measured in the packs' facing by Editor/CombatClipReport.cs: the great sword stands 10 degrees side-on, walks 27 to 30 and strafes 24 to 26; its block turns the other shoulder to the foe
    // (-50, the hips at 0.75 m). The axe stands 40, walks 43 to 54, steps across 70 to 83 and blocks at 38 with the haft held across in both hands (the hips at 0.72 m).
    public static partial class CombatClips
    {
        static readonly Dir ThFalxFwd = new Dir("GSword_Walk1", 0f, 1.11f, 0.23f), ThFalxBack = new Dir("GSword_Walk2", 180f, 1.00f, 0.22f);
        static readonly Dir ThFalxRight = new Dir("GSword_Strafe2", 90f, 1.36f, 0.51f), ThFalxLeft = new Dir("GSword_Strafe1", -90f, 1.22f, 0.98f);
        static readonly Dir ThAxeFwd = new Dir("Axe_WalkFwd", 1f, 1.05f, 0.25f), ThAxeBack = new Dir("Axe_WalkBack", 178f, 0.95f, 0.23f);
        static readonly Dir ThAxeRight = new Dir("Axe_WalkRight", 89f, 1.11f, 0.22f), ThAxeLeft = new Dir("Axe_WalkLeft", -90f, 1.00f, 0.27f);

        public static readonly LocoSet TwoHandFalx = new LocoSet
        {
            family = CombatFamily.GreatSword, idle = "GSword_Idle1", brace = "GSword_BlockIdle", directional = true, walkPace = 1.1f, maxSpeed = 2.2f, maxCadence = 2.0f, lurch = true,
            walk = new[] { ThFalxFwd, ThFalxRight, ThFalxBack, ThFalxLeft },
        };
        public static readonly LocoSet TwoHandAxe = new LocoSet
        {
            family = CombatFamily.Axe, idle = "Axe_Idle", brace = "Axe_BlockIdle", directional = true, walkPace = 1.0f, maxSpeed = 2.2f, maxCadence = 2.0f, lurch = true,
            walk = new[] { ThAxeFwd, ThAxeRight, ThAxeBack, ThAxeLeft },
        };
        public static bool IsTwoHand(LocoSet s) => s != null && (s == TwoHandFalx || s == TwoHandAxe);

        // (properties: CombatClips.cs reads them while the class is set up, as it does the side-on set's)
        static string[] TwoHandFalxFiles => new[] { "GSword_BlockIdle", "GSword_Strafe1", "GSword_Strafe2", "GSword_Impact1" };
        static string[] TwoHandAxeFiles => new[] { "Axe_BlockIdle", "Axe_BlockReact", "Axe_WalkLeft", "Axe_WalkRight" };
        // Played on the upper body over his legs: the axe pack's block held while he steps behind the guard, and a blow taken on the guard with either weapon. Listed with the families' other
        // clips (no file is read until one plays, and with the style off none does). The style's cuts are the soldiers' three great sword blows, already listed.
        static readonly string[] TwoHandUpper = { "Axe_BlockIdle", "Axe_BlockReact", "GSword_Impact1" };
    }
}
