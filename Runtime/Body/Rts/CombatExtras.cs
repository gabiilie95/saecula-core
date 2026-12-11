using System.Collections.Generic;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // Clips taken from the packs we own for three things the figures did with procedural or borrowed motion (docs/plans/combat-extras.md; the owner, 2026-11-21): the spearman's stance and thrust (Kevin Iglesias'
    // polearm pair), the shield bash and the charge behind the shield (Quaternius UAL2), and the townsfolk sitting down, sitting and getting up (UAL1). One switch, ANCIENT_COMBAT_EXTRAS: on in play, off in a batch
    // run unless it is 1; off, none of it is asked for and every place keeps the old motion. The clips are listed in the action layers whatever the switch says (as the own mocap's are), and read the first time one plays.
    public static class CombatExtras
    {
        public static bool On = Switches.Bool("ANCIENT_COMBAT_EXTRAS", true, false);

        public const string PolearmIdle = "HumanM@CombatIdlePolearm01", PolearmThrust = "HumanM@AttackPolearm01", ShieldPackBash = "HumanM@AttackShield01";
        public const string ShieldBash = "Shield_OneShot", ShieldCharge = "Shield_Dash", ShieldSprint = "Sprint_Shield_Loop";
        public const string SitEnter = "Sitting_Enter", SitIdle = "Sitting_Idle_Loop", SitExit = "Sitting_Exit", SitTalk = "Sitting_Talking_Loop";

        // The Kevin Iglesias clips are in the Resources folder of the pack (the rest of his combat folder is not), so they are read from it when first asked for.
        public static readonly string[] Pack = { PolearmIdle, PolearmThrust, ShieldPackBash };
        public static readonly string[] Ual2 = { ShieldBash, ShieldCharge, ShieldSprint };
        public const string PackFolder = "KevinIglesias";

        // Where in each clip the blow lands (from, contact, to; fractions of the clip): measured by the smoke section `combatextras` (CXWIN lines) and kept here.
        public static readonly UnityEngine.Vector3 ThrustWindow = new UnityEngine.Vector3(0.10f, 0.32f, 0.85f);
        public static readonly UnityEngine.Vector3 BashWindow = new UnityEngine.Vector3(0.00f, 0.14f, 0.90f);

        static bool packLoaded;
        public static bool IsPackClip(string name) { foreach (var n in Pack) if (n == name) return true; return false; }
        public static void EnsurePack()
        {
            if (packLoaded) return;
            packLoaded = true;
            using (CoreWatch.Watch("load the combat extras", 40)) HumanoidBody.AddClips(PackFolder);
        }

        // Listed in every body's action layers.
        public static void AddActions(List<string> all) { all.AddRange(Pack); all.AddRange(Ual2); }

        // The clips that stand on their own feet (the whole-body layer): the charge. The thrust and the bash are over the legs.
        public static bool WholeBody(string clip) => clip == ShieldCharge;

        public static float SeatHeight = 0.45f;        // the game's stool and bench (Rts/LifeProps.cs); the sitting clips' hips are about this high
    }
}
