using System.Collections.Generic;
using Ancient.Core;
using Ancient.Data;
using Ancient.Rts;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // The bought pack's sword attacks as our blows (owner 2026-11-23, "focus on attack/parry/movement"; docs/plans/pack-yummy260-inventory.md, the YUMMYATK lines): the leader's sword moves and the soldiers' swings play
    // the mocap takes of the Yummy "260 Sword and Shield" pack instead of the Mixamo ones, in active combat. Which take plays which blow:
    //   sword 1, 2, 3 (the light chain)   RM_combo_01_attack_01, _02, _03        thrust1 / stab (Rome's thrusts)   RM_attack_04 / RM_attack_02
    //   heavy / crush / crush chain       RM_attack_07 (HeavyTake), RM_attack_05 / RM_attack_07 (CrushTake, Crush2Take)     a soldier's swing: the light chain's takes by his own count (RM_combo_01/04/06)
    // The blow's CONTACT is the moment the right hand is fastest in the take (measured: smoke section yummymeasure); the phased play (HumanoidBody.PlayPhased) lands exactly that moment on the sim's contact time, so
    // the host's timing, hit resolution and the wire are untouched (nothing here is read by them). The window of a take is its fast span with a lead before it and a follow-through after it, in seconds of the take.
    // A man standing (not moving, not in the leader's eyes) plays it on the whole body with the foot IK on and the hips held where they stood (as the own jab's legs do), so the legs and pelvis move with the arm; walking
    // or running it stays in the upper mask. The leader's own jab (light 1 when it is on), the axe, falx and spear moves, the people's finishers and the first-person view's legs are left alone.
    // ANCIENT_COMBAT_PACK_ATTACKS=0 gives the old clips back; ANCIENT_COMBAT_PACK_ATTACK_LEGS=0 keeps the pack's takes but in the upper mask as the old ones were.
    // (the takes are listed in the action layers whatever the switch says, like the pack's others: the list is made once; they load when first played.)
    // Cost: nothing while no blow is played; one table lookup a blow, no allocation.
    public static class PackAttacks
    {
        public static bool On = Switches.Bool("ANCIENT_COMBAT_PACK_ATTACKS", true, false);
        public static bool LegsOn = Switches.Bool("ANCIENT_COMBAT_PACK_ATTACK_LEGS", true, false);

        // The takes and their hit windows are Combat/AttackTable.cs section 4 (clip, length, contact, the right hand's fast span, lead and follow-through; window = from, contact, to as fractions of the clip).
        static readonly AttackTable.Take[] Takes = AttackTable.Takes;
        static readonly AttackTable.Take[] TrialTakes = AttackTable.TrialTakes;
        static readonly bool trial = Switches.Raw("ANCIENT_PACK_TAKE_TRIAL") == "1";
        static readonly Dictionary<string, Vector3> windows = BuildWindows();
        static Dictionary<string, Vector3> BuildWindows()
        {
            var d = new Dictionary<string, Vector3>();
            foreach (var t in Takes) d[t.name] = t.window;
            if (trial) foreach (var t in TrialTakes) d[t.name] = t.window;
            return d;
        }

        // The leader's moves by name (the sword class; the tool class shares the names' clips but not the sword).
        static string ForMove(string moveName)
        {
            switch (moveName)
            {
                case "sword1": return AttackTable.TakeSword1;
                case "sword2": return AttackTable.TakeSword2;
                case "sword3": return AttackTable.TakeSword3;
                // thrust1 and stab keep the game's own thrust clips for now: RM_attack_04 is a deep fencing lunge (the trunk 58 degrees over on our rig), wrong behind a scutum; the pitch of the other takes is measured by yummyshield
                case "heavy": return HeavyTake;
                case "crush": return CompactCrush ? CrushTake : AttackTable.TakeOldCrush;
                case "crush2": return CompactCrush ? Crush2Take : AttackTable.TakeOldCrush2;
                default: return null;
            }
        }
        // The drawn-back blow's take (MoveSet "heavy"). It was RM_combo_05_attack_01, a diagonal chop that turns the hips through 125 degrees and the shoulders through 133 (smoke section shieldspear,
        // SHSPTAKE lines): standing, on the whole body, he spun hunched with the cloak wrapped round him and the board went round his side (the owner's rc9 video, 6 s: "attack animations still look wonky").
        // RM_attack_07 is the pack's lunging cut from behind the shield: hips 34 degrees, shoulders 43, the board in front of the chest all through (the least turn of the twelve long takes measured).
        // ANCIENT_HEAVY_TAKE=RM_combo_05_attack_01 gives the old one back (any listed take works; a trial lists more with ANCIENT_PACK_TAKE_TRIAL=1).
        public static string HeavyTake = Switches.Get("ANCIENT_HEAVY_TAKE", AttackTable.TakeHeavy);

        // The crushing blow (Q) and the chain's crushing end (MoveSet "crush", "crush2"). They were RM_combo_07_attack_01 and _02, which turn his shoulders through 177 and 223 degrees: he spun round (the owner,
        // 2026-11-24: "swap them"). Now the most compact of the pack's takes that keep the board in front (smoke section shieldspear, SHSPTAKE lines). ANCIENT_COMPACT_CRUSH=0 (the Dev menu's row): the old takes;
        // ANCIENT_CRUSH_TAKE / ANCIENT_CRUSH2_TAKE=<take> pick another listed take.
        public static bool CompactCrush = Switches.Raw("ANCIENT_COMPACT_CRUSH") != "0";
        public static string CrushTake = Switches.Get("ANCIENT_CRUSH_TAKE", CrushDefault), Crush2Take = Switches.Get("ANCIENT_CRUSH2_TAKE", Crush2Default);
        // Of the 26 long and short takes measured only two turn his shoulders through less than 90 degrees: RM_attack_07 (43, the heavy) and RM_attack_05 (82, the board 0.14 m behind the chest's plane at most).
        // Q is RM_attack_05; the chain's crushing end, which a held click reaches through the heavy's own wind-up, is the heavy's take, so the raise and the blow are one take.
        const string CrushDefault = AttackTable.TakeCrush, Crush2Default = AttackTable.TakeCrush2;
        public static string TakeOf(string moveName) => ForMove(moveName);          // (the tests: which take a move plays now)

        // The soldiers' swings: one after the other by his own count.
        // The old five (the light chain, and two spin takes) turn the chest 100 to 180 degrees off the root and lunge the hips, so the board ended behind the body (an3's finding; smoke section shieldspear's
        // SHSPTAKE lines: shoulders -97 to +60 for _01_01, up to +78 for _04_03, the board 0.3 to 0.5 m behind the chest's plane). The compact ones are the three pack takes that keep the shoulders under 90 degrees
        // (RM_attack_05, _07 and _03). ANCIENT_SOLDIER_COMPACT_TAKES=0 (the Dev menu's row) gives the old five back.
        public static bool SoldierCompact = Switches.Bool("ANCIENT_SOLDIER_COMPACT_TAKES", true, true);
        static readonly string[] OldSoldierSwings = AttackTable.SoldierSwingsOld;
        static readonly string[] CompactSoldierSwings = AttackTable.SoldierSwingsCompact;
        public static string[] SoldierSwings => SoldierCompact ? CompactSoldierSwings : OldSoldierSwings;

        public static bool IsAttack(string clip) => clip != null && windows.ContainsKey(clip);
        public static bool Window(string clip, out Vector3 w) { w = default; return On && windows.TryGetValue(clip, out w); }
        public static void AddActions(List<string> all) { foreach (var t in Takes) all.Add(t.name); if (trial) foreach (var t in TrialTakes) all.Add(t.name); }

        // The take of a leader's move with this weapon in hand (a sword in the sword's blows; not the own jab, not a people's finisher, not a keyed axe or falx clip). False: the move keeps its own clip.
        public static bool For(Move m, WeaponKind weapon, out string clip, out Vector3 window)
        {
            clip = null; window = default;
            if (!On || !YummyPack.On || m == null || m.signature != null || OwnJab.IsOwn(m) || !Ual2Sword.IsSwordKind(weapon)) return false;
            if (m.keyed && m.name != "stab" && m.name != "thrust1") return false;
            string c = ForMove(m.name);
            if (c == null || HumanoidBody.Clip(c) == null || !windows.TryGetValue(c, out window)) return false;
            clip = c;
            return true;
        }

        // A soldier's swing by his count: only for a man with a drawn sword in active combat (YummyPack.Wants).
        public static string ForSoldier(HumanoidBody body, uint count)
        {
            if (!On || !YummyPack.On || body == null || !YummyPack.Wants(body)) return null;
            string c = SoldierSwings[count % (uint)SoldierSwings.Length];
            return HumanoidBody.Clip(c) != null ? c : null;
        }

        // Is one of the takes playing on the whole body now (the legs are the take's: the procedural step into the blow would fight them)?
        public static bool LegsPlaying(HumanoidBody body) => On && LegsOn && body != null && IsAttack(body.ActionClip(true, out _));
    }
}
