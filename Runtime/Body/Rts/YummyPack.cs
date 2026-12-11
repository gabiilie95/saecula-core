using System.Collections.Generic;
using Ancient.Core;
using Ancient.Data;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The bought Yummy Games "260 Sword and Shield Mocap Animations" (the owner, 2026-11-23; docs/plans/pack-yummy260-inventory.md): clips extracted to .anim under Resources/Yummy260 (Humanoid, no FBX in the repo).
    // The owner's decision: for ACTIVE combat (Readiness.Combat) the pack's IP_idle_01, the deep staggered fighter's stance, is the standing stance, the eight strafe walks the legs' ring and, under a raised
    // guard, the same eight with the shield up (`_defense`); Alert, the "idle combat", is not touched. Each family of the pack has its own switch (ANCIENT_COMBAT_PACK is the stance and the ring); with it off
    // Cost: nothing for a body that never fights; the clips are read from their folder the first time one is asked for (HumanoidBody.Clip), a body that fights has the ring's 16 clips as mixer inputs.
    public static partial class YummyPack
    {
        public static bool On = Switches.Bool("ANCIENT_COMBAT_PACK", true, false);
        public const string Folder = "Yummy260";
        public const string Idle = "IP_idle_01", IdleBlock = "IP_Idle_block";
        const string W = "IP_strafe_walk_", J = "IP_strafe_jog_";

        static bool loaded;
        public static bool Has(string name) => name.Length > 3 && (name[2] == '_') && (name.StartsWith("IP_") || name.StartsWith("RM_"));
        public static void Ensure()
        {
            if (loaded) return;
            loaded = true;
            using (CoreWatch.Watch("load the combat pack", 40)) HumanoidBody.AddClips(Folder);
        }

        // The ring, by the way he goes in the body's own frame (degrees, positive to the right): F, F 45 right, R, B 45 right, B, B 45 left, L, F 45 left.
        static readonly string[] Suffix = { "F", "F_45_right", "R", "B_45_right", "B", "B_45_left", "L", "F_45_left" };
        // Measured on the game's figure (smoke section yummymeasure): heading, pace m/s at scale 1, where the left heel comes down.
        static readonly float[] Heading = { 0f, 46f, 91f, 137f, 179f, -132f, -88f, -43f };
        static readonly float[] Pace = { 0.69f, 0.63f, 0.59f, 0.58f, 0.64f, 0.59f, 0.58f, 0.62f };
        static readonly float[] Down = { 0.63f, 0.39f, 0.99f, 0.37f, 0.37f, 0.37f, 0.41f, 0.63f };

        static CombatClips.Dir[] Ring(string tail) => Ring(W, tail, Heading, Pace, Down);
        static CombatClips.Dir[] Ring(string gait, string tail, float[] heading, float[] pace, float[] down)
        {
            var r = new CombatClips.Dir[8];
            for (int i = 0; i < 8; i++) r[i] = new CombatClips.Dir(gait + Suffix[i] + tail, heading[i], pace[i], down[i]);
            return r;
        }
        // The jogs (measured on the figure, smoke section yummymeasure).
        static readonly float[] JHeading = { 0f, 45f, 90f, 133f, 180f, -137f, -91f, -45f };
        static readonly float[] JPace = { 1.66f, 1.67f, 1.21f, 1.25f, 1.25f, 1.20f, 1.21f, 1.65f };
        static readonly float[] JDown = { 0.42f, 0.41f, 0.72f, 0.59f, 0.61f, 0.96f, 0.11f, 0.41f };
        public static string[] JogNames() { var l = new List<string>(); foreach (var d in Ring(J, "", JHeading, JPace, JDown)) l.Add(d.name); return l.ToArray(); }
        public static bool DeathsOn = Switches.Bool("ANCIENT_COMBAT_PACK_DEATHS", true, false);
        public static bool FidgetsOn = Switches.Bool("ANCIENT_COMBAT_PACK_FIDGETS", true, false);
        public const string Parry = "IP_parry", ParryFail = "RM_parry_fail";
        public static readonly string[] Dodges = { "IP_dodge_front", "IP_dodge_right", "IP_dodge_back", "IP_dodge_left" };          // (by the way the roll goes against the way he faces: 0, 90, 180, -90)
        public static readonly string[] Deaths = { "RM_death_01", "RM_death_02", "RM_death_03", "RM_death_04" };
        public static readonly string[] GetUps = { "RM_death_getting_up_01", "RM_death_getting_up_02", "RM_death_getting_up_03", "RM_death_getting_up_04" };
        public static readonly string[] Breaks = { "IP_Idle_break_01", "IP_Idle_break_02", "IP_Idle_break_03" };
        public static string DodgeFor(float angle) => Dodges[Mathf.RoundToInt(Mathf.Repeat(angle, 360f) / 90f) & 3];
        public static readonly string[] Hits = { "RM_get_hit_01", "RM_get_hit_02", "RM_get_hit_03", "RM_get_hit_04" };
        public static readonly string[] BlockHits = { "IP_blocking_get_hit_01", "IP_blocking_get_hit_02", "IP_blocking_get_hit_03", "IP_blocking_get_hit_04" };
        public static bool IsReaction(string clip) => clip != null && Has(clip) && (clip.Contains("get_hit") || clip.Contains("parry"));
        // The names the action layers list (the wounds and the block impacts; the turns are played by the turn rule, HumanoidBody.TurnClips).
        public static void AddActions(List<string> all) { if (!On) return; all.AddRange(Hits); all.AddRange(BlockHits); all.AddRange(TurnNames); all.Add(Parry); all.Add(ParryFail); all.AddRange(Dodges); all.AddRange(Deaths); all.AddRange(GetUps); all.AddRange(Breaks); }          // (listed whatever the family switches say: the list is made once)
        public static bool WholeBody(string clip) => System.Array.IndexOf(TurnNames, clip) >= 0 || System.Array.IndexOf(Dodges, clip) >= 0 || System.Array.IndexOf(Deaths, clip) >= 0 || System.Array.IndexOf(GetUps, clip) >= 0 || System.Array.IndexOf(Breaks, clip) >= 0;          // (the turns stand on their own feet; the wounds and blocks are the stand reactions': HumanoidBody.StandReact)
        // The pack's attacks and the pieces of its combos (the clips an attack variant may be taken from).
        public static string[] AttackNames()
        {
            var l = new List<string> { "IP_attack_01", "IP_attack_08", "RM_attack_kick_10" };
            for (int i = 2; i <= 7; i++) l.Add("RM_attack_0" + i);
            for (int c = 1; c <= 7; c++) for (int k = 1; k <= 3; k++) if (!(c == 5 && k == 3)) l.Add($"RM_combo_0{c}_attack_0{k}");
            return l.ToArray();
        }
        public static string[] RingNames() { var l = new List<string>(); foreach (var d in Ring("")) l.Add(d.name); foreach (var d in Ring("_defense")) l.Add(d.name); return l.ToArray(); }

        // Does this body stand and step in the pack's fighting stance now? A man with a drawn sword (and the shield on his arm or not) in Combat, on foot.
        public static bool Wants(HumanoidBody body) => On && body.SwordStance && body.ReadyState == Readiness.Combat;

        // Every frame after the set is given: the crouch behind a raised guard (the set's second standing loop) while he stands in the pack's stance.
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<HumanoidBody, object> braced = new System.Runtime.CompilerServices.ConditionalWeakTable<HumanoidBody, object>();
        public static void Tick(HumanoidBody body, CombatClips.LocoSet now)
        {
            bool mine = now == CombatSet;
            bool was = braced.TryGetValue(body, out _);
            bool want = mine && body.GuardWanted;
            if (want == was) return;
            body.SetCombatBrace(want);
            if (want) braced.Add(body, null); else braced.Remove(body);
        }

        public static readonly string[] TurnNames = { "RM_turn_90_L", "RM_turn_90_R", "RM_turn_180" };

        static CombatClips.LocoSet set;
        public static CombatClips.LocoSet CombatSet => set ?? (set = new CombatClips.LocoSet
        {
            family = CombatFamily.Shield, directional = true, idle = Idle, brace = IdleBlock, maxSpeed = UprightOn ? UprightMaxSpeed : 4.2f, maxCadence = 2.8f,
            walk = Ring(""), guard = Ring("_defense"),
            run = UprightOn ? UprightRing() : Ring(J, "", JHeading, JPace, JDown), walkPace = WalkTop, runPace = JogFrom, variants = FidgetsOn ? Breaks : null,
        });
        const float WalkTop = 1.2f, JogFrom = 1.8f;          // the walks give way to the jogs between these paces (m/s at scale 1)
    }
}
