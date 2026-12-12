using System.Collections.Generic;
using Ancient.Data;
using Ancient.Items;
using UnityEngine;

namespace Ancient.Survival
{
    // How worn the leader's gear is (docs/SURVIVAL.md, "Gear"): a condition from 1 down to 0 for each of the slots (one for every EquipSlot; only the first four, weapon, shield, helmet and armour, ever wear: the
    // blows and the hurts that wear gear call Worn for those, so boots and a charm stay whole). An ItemDef is one asset shared by every copy of the piece, so the
    // wear cannot live on it; it is a side table that belongs to the slot, and follows a piece into the bag and back (`spares`), so taking a worn helmet off and putting it on again mends nothing.
    // A new piece is whole. Nothing breaks and nothing is lost: at worst a piece gives x0.6 of its bonus (and an armory, a blacksmith or a toolsmith mends it for one tool in two and a few coins).
    public sealed class GearWear
    {
        public static readonly int Slots = System.Enum.GetValues(typeof(EquipSlot)).Length;
        public readonly float[] cond = NewConditions();             // by (int)EquipSlot
        readonly ItemDef[] owner = new ItemDef[Slots];              // the piece each number belongs to
        public struct Spare { public ItemDef item; public float cond; }
        public readonly List<Spare> spares = new List<Spare>(4);    // worn pieces that are in the bag (a worn one put away keeps its wear)

        static float[] NewConditions() { var c = new float[Slots]; for (int i = 0; i < c.Length; i++) c[i] = 1f; return c; }
        public bool dirty = true;                                   // the table has not been matched to what is worn yet (a new game, a reset): the director syncs it at its next step

        public float Of(EquipSlot slot) => cond[(int)slot];
        public ItemDef OwnerOf(int slot) => owner[slot];

        // What a piece of this condition gives of its bonus: all of it, x0.85 under half, x0.6 at nothing.
        public static float FactorOf(float c) => c <= 0.001f ? SurvivalTuning.BrokenFactor : c < SurvivalTuning.WornBelow ? SurvivalTuning.WornFactor : 1f;
        public static int TierOf(float c) => c <= 0.001f ? 2 : c < SurvivalTuning.WornBelow ? 1 : 0;

        public float Factor(ItemDef item) => item == null ? 1f : FactorOf(cond[(int)item.slot]);

        // A number that changes when any piece changes tier: the leader's stats are worked out again only then.
        public int Signature { get { int s = 0; for (int i = 0; i < Slots; i++) s = s * 3 + TierOf(cond[i]); return s; } }

        // The worst condition among what is worn (1 with nothing on): the pip.
        public float Worst()
        {
            float w = 1f;
            for (int i = 0; i < Slots; i++) if (owner[i] != null && cond[i] < w) w = cond[i];
            return w;
        }

        // What is missing from the worn pieces, all together (0 to 4).
        public float Missing()
        {
            float m = 0f;
            for (int i = 0; i < Slots; i++) if (owner[i] != null) m += 1f - cond[i];
            return m;
        }

        // The piece in a slot has taken this much wear (nothing in the slot, nothing to wear).
        public void Worn(EquipSlot slot, float amount)
        {
            int i = (int)slot;
            if (owner[i] == null || amount <= 0f) return;
            cond[i] = Mathf.Max(0f, cond[i] - amount);
        }

        // What is worn has changed (equipped, taken off, the bag cleared): each slot's number goes with its piece. A piece put away keeps its wear in `spares`; one that comes out again takes it
        // back; one that is no longer in the bag (sold, lost with the campaign) is forgotten.
        public void Sync(Inventory inv)
        {
            dirty = false;
            for (int i = 0; i < Slots; i++)
            {
                inv.equipped.TryGetValue((EquipSlot)i, out var now);
                if (now == owner[i]) continue;
                if (owner[i] != null && cond[i] < 0.999f) spares.Add(new Spare { item = owner[i], cond = cond[i] });
                owner[i] = now;
                cond[i] = 1f;
                if (now == null) continue;
                for (int k = 0; k < spares.Count; k++)
                    if (spares[k].item == now) { cond[i] = spares[k].cond; spares.RemoveAt(k); break; }
            }
            for (int k = spares.Count - 1; k >= 0; k--) if (!inv.bag.Contains(spares[k].item)) spares.RemoveAt(k);
        }

        // ---- save and load (SurvivalSave): the numbers by slot and the worn pieces in the bag, by item key

        public void Capture(out float[] c, out string[] keys, out float[] sc)
        {
            c = new float[Slots];
            for (int i = 0; i < Slots; i++) c[i] = R3(cond[i]);
            keys = new string[spares.Count]; sc = new float[spares.Count];
            for (int k = 0; k < spares.Count; k++) { keys[k] = spares[k].item.key; sc[k] = R3(spares[k].cond); }
        }

        // The pieces are worn and bagged as the leader part left them: each slot's number goes to the piece in it.
        public void Restore(Inventory inv, float[] c, string[] keys, float[] sc)
        {
            Reset();
            Sync(inv);
            for (int i = 0; i < Slots; i++) if (owner[i] != null && c != null && i < c.Length) cond[i] = Mathf.Clamp01(c[i]);
            if (keys == null || sc == null) return;
            for (int k = 0; k < keys.Length && k < sc.Length; k++)
            {
                var item = ItemCatalog.Get(keys[k]);
                if (item != null && inv.bag.Contains(item)) spares.Add(new Spare { item = item, cond = Mathf.Clamp01(sc[k]) });
            }
        }

        public void Reset()
        {
            for (int i = 0; i < Slots; i++) { cond[i] = 1f; owner[i] = null; }
            spares.Clear();
            dirty = true;
        }

        static float R3(float v) => float.IsInfinity(v) || float.IsNaN(v) ? v : Mathf.Round(v * 1000f) / 1000f;          // (the save's rounding, as Ancient Empires' SaveMath.R3)

        // ---- the smith's arithmetic (what it costs and who pays is the game's: Ancient Empires' GearWearSmith)

        // One tool mends 40% of a piece: this many tools to make everything worn whole again (0 when nothing is worn down).
        public int ToolsFor(float missing) => missing < 0.01f ? 0 : Mathf.CeilToInt(missing / SurvivalTuning.RepairChunk - 0.001f);
        public int ToolsNeeded => ToolsFor(Missing());

        // Mends with `tools` tools, the worst piece first, a tool's 40% at a time.
        public void Mend(int tools)
        {
            float budget = tools * SurvivalTuning.RepairChunk;
            while (budget > 0.0001f)
            {
                int worst = -1;
                for (int i = 0; i < Slots; i++) if (owner[i] != null && cond[i] < 0.9999f && (worst < 0 || cond[i] < cond[worst])) worst = i;
                if (worst < 0) break;
                float add = Mathf.Min(1f - cond[worst], budget);
                cond[worst] += add; budget -= add;
            }
        }

        // For the gear panel: "worn 62%" for a piece that is, nothing for one that is whole.
        public string Note(EquipSlot slot)
        {
            int i = (int)slot;
            if (owner[i] == null || cond[i] >= 0.995f) return "";
            return $"  (worn {Mathf.RoundToInt(cond[i] * 100f)}%)";
        }
    }
}
