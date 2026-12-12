using System.Collections.Generic;
using Ancient.Rts;
using UnityEngine;

namespace Ancient.Combat
{
    // The blow clips' windows (moved from Ancient Empires' BodyVisuals.Combat / .Blows into Saecula Core 0.28.0, the same table and lookups): for each attack clip, the part worth playing and its moment of
    // contact, as fractions of the clip (from, contact, to). Ancient Empires' BodyVisuals.WindowOf / BlowWindow read these; Saecula Core's OnFootFighter plays Subura's blows by them.
    public static class BlowClips
    {
        // from, contact, to: fractions of the clip.
        static readonly Dictionary<string, Vector3> Windows = new Dictionary<string, Vector3>
        {
            ["Sword_Attack"] = new Vector3(0.05f, 0.26f, 0.60f),
            ["Sword_Attack2"] = new Vector3(0.18f, 0.50f, 0.82f),
            ["Sword_Attack3"] = new Vector3(0.14f, 0.44f, 0.76f),
            ["Sword_Attack4"] = new Vector3(0.08f, 0.43f, 0.85f),
            ["Sword_Slash1"] = new Vector3(0.12f, 0.40f, 0.72f),
            ["Sword_Slash3"] = new Vector3(0.24f, 0.53f, 0.82f),
            ["Sword_Slash5"] = new Vector3(0.12f, 0.43f, 0.74f),
            ["Meshy_LowThrust"] = new Vector3(0.10f, 0.30f, 0.55f), ["Meshy_OverheadCut"] = new Vector3(0.15f, 0.42f, 0.80f),          // (the Meshy gap-fillers, from the measured hand: the cut's fastest hand at 0.34 and furthest reach at 0.78, the thrust's at 0.23 and 0.53, the blow just after the fastest hand; Rts/MeshyAttackVariety.cs)
            ["Stab_Bayonet"] = new Vector3(0.15f, 0.31f, 0.55f),
            // The leader's own melee clips (tools/blender/make_melee_clips.py prints these: from, the blow, to as fractions of the clip; the clip's blow is where the keyed weapon meets a foe 1.2 to 1.45 m in front).
            ["Melee_AxeDiag"] = new Vector3(0.100f, 0.567f, 0.867f),
            ["Melee_AxeSweep"] = new Vector3(0.000f, 0.500f, 0.857f),
            ["Melee_AxeOverhead"] = new Vector3(0.000f, 0.594f, 0.875f),
            ["Melee_FalxCleave"] = new Vector3(0.000f, 0.500f, 0.857f),
            ["Melee_FalxBack"] = new Vector3(0.000f, 0.500f, 0.857f),
            ["Melee_FalxOverhead"] = new Vector3(0.000f, 0.594f, 0.875f),
            ["Melee_SpearSweep"] = new Vector3(0.000f, 0.500f, 0.846f),
            ["Melee_Stab"] = new Vector3(0.130f, 0.478f, 0.826f),
            ["Melee_Thrust"] = new Vector3(0.130f, 0.478f, 0.826f),
            ["Punch_Jab"] = new Vector3(0.154f, 0.231f, 0.750f), ["Punch_Cross"] = new Vector3(0.167f, 0.267f, 0.867f),          // (the library's punches, the fist furthest ahead of the hips at the contact: Dev/PunchProbe.cs, the PUNCHWIN lines of the picture set noshield)
            ["Melee_Punch"] = new Vector3(0.111f, 0.389f, 0.778f),                   // (the sheathed leader's punch: a cross with the empty right fist, the blow at frame 7 of 18)
            ["Melee_RomeFinisher"] = new Vector3(0.000f, 0.433f, 0.800f),           // (the finishers' blow is the second contact: the shield's at frame 8 of 30, the thrust's at 13)
            ["Melee_CeltsFinisher"] = new Vector3(0.000f, 0.559f, 0.824f),
            ["Melee_CarthageFinisher"] = new Vector3(0.000f, 0.531f, 0.812f),
            ["Melee_DacianFinisher"] = new Vector3(0.000f, 0.529f, 0.794f),
            ["Spell_Simple_Shoot"] = new Vector3(0f, 0.4f, 1f),
            ["Bow_ReactFront"] = new Vector3(0f, 0f, 0.7f),
        };
        public static Vector3 WindowOf(string clip) => Windows.TryGetValue(clip, out var w) || CombatClips.Window(clip, out w) || PackAttacks.Window(clip, out w) ? w : new Vector3(0f, 0.4f, 1f);          // (the combat packs' are with their tables: Rts/CombatClips.cs)

        public static Vector3 BlowWindow(string clip)
        {
            if (Ual2Sword.TryWindow(clip, out var uw)) return uw;                    // (the UAL2 sword set's clips, measured: Combat/Ual2Sword.cs)
            var w = WindowOf(clip);
            if (clip == "Sword_Slash1") w.y = 0.43f;
            return w;
        }
    }
}
