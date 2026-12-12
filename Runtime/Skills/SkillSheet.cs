using System;
using UnityEngine;

namespace Saecula.Core.Skills
{
    // One character's skills over a SkillTable: a level (1 to the table's top) and the experience inside it for each skill, learned by doing (Train),
    // and a ledger of where the experience came from ([skill * sources + source], the points actually awarded). Plain data, no engine state: it is
    // kept with the character, so a fall and a return keep it. Ancient Empires' SkillBook and Subura's StreetSkills both sit on it.
    public sealed class SkillSheet
    {
        public readonly SkillTable table;
        readonly int[] level;
        readonly float[] xp;
        readonly float[] ledger;

        public float xpMult = 1f;                     // the character's own multiplier (Ancient Empires: the leader's house)
        public event Action<int, int> LeveledUp;      // (skill, new level), once for each level gained

        public SkillSheet(SkillTable table)
        {
            this.table = table;
            level = new int[table.Count];
            xp = new float[table.Count];
            ledger = new float[table.Count * table.sources];
            for (int i = 0; i < level.Length; i++) level[i] = 1;
        }

        public int Count => level.Length;
        public int Level(int s) => level[s];
        public float Xp(int s) => xp[s];
        public float XpToNext(int lvl) => table.curve.XpToNext(lvl);
        public float Progress(int s) => level[s] >= table.maxLevel ? 1f : xp[s] / XpToNext(level[s]);
        public bool Has(int s, int lvl) => level[s] >= lvl;
        public SkillPerk? NextPerk(int s) => table.NextPerk(s, level[s]);

        // Awards `amount` times the character's multiplier times the skill's pace, notes it in the ledger and climbs as many levels as it pays for.
        public void Train(int s, float amount, int source)
        {
            if (level[s] >= table.maxLevel || amount <= 0f) return;
            float got = amount * xpMult * table.rates[s];
            xp[s] += got;
            ledger[s * table.sources + Clamp(source)] += got;
            while (level[s] < table.maxLevel && xp[s] >= XpToNext(level[s]))
            {
                xp[s] -= XpToNext(level[s]);
                level[s]++;
                LeveledUp?.Invoke(s, level[s]);
            }
            if (level[s] >= table.maxLevel) xp[s] = 0f;
        }

        int Clamp(int source) => source < 0 ? 0 : source >= table.sources ? table.sources - 1 : source;

        // ---- kept between plays

        public void Export(out int[] levels, out float[] xps) { levels = (int[])level.Clone(); xps = (float[])xp.Clone(); }

        // A short array (an older file) leaves the rest at level 1; levels are clamped to 1..top, experience is never below 0 and is 0 at the top.
        public void Import(int[] levels, float[] xps)
        {
            for (int i = 0; i < level.Length; i++)
            {
                int l = levels != null && i < levels.Length ? levels[i] : 0;
                level[i] = Mathf.Clamp(l, 1, table.maxLevel);
                xp[i] = level[i] >= table.maxLevel || xps == null || i >= xps.Length ? 0f : Mathf.Max(0f, xps[i]);
            }
        }

        public float Earned(int s, int source) => ledger[s * table.sources + source];
        public float Earned(int s) { float t = 0f; for (int k = 0; k < table.sources; k++) t += ledger[s * table.sources + k]; return t; }
        public float EarnedTotal() { float t = 0f; foreach (float v in ledger) t += v; return t; }
        public float[] ExportLedger() => (float[])ledger.Clone();

        // A shorter array fills what it has and leaves the rest at zero; a longer one is cut.
        public void ImportLedger(float[] from)
        {
            for (int i = 0; i < ledger.Length; i++) ledger[i] = from != null && i < from.Length ? Mathf.Max(0f, from[i]) : 0f;
        }
    }
}
