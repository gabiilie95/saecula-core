using System;
using UnityEngine;

namespace Saecula.Core.Skills
{
    // The experience a skill needs from one level to the next: Round(Base x level^Power). Ancient Empires' leader uses 30 and 1.45 (owner, 2026-11-10).
    // The expression keeps Ancient Empires' shape (Mathf.Round(30f * Mathf.Pow(lvl, 1.45f))), so the numbers agree to the bit under Mono.
    [Serializable]
    public struct SkillCurve
    {
        public float Base, Power;
        public SkillCurve(float b, float p) { Base = b; Power = p; }
        public static readonly SkillCurve Leader = new SkillCurve(30f, 1.45f);

        public float XpToNext(int lvl) => Mathf.Round(Base * Mathf.Pow(lvl, Power));

        // All the experience from level 1 to `level`.
        public float XpToReach(int level)
        {
            float t = 0f;
            for (int l = 1; l < level; l++) t += XpToNext(l);
            return t;
        }
    }

    // A milestone bonus earned at a level of one skill (its index in the table). What it DOES is the game's; the sheet only says whether it is earned.
    public readonly struct SkillPerk
    {
        public readonly int skill, level; public readonly string name, text;
        public SkillPerk(int s, int l, string n, string t) { skill = s; level = l; name = n; text = t; }
    }

    // One game's list of skills (Documentation~/SKILLS.md): their names, how fast each is learned (a multiplier on what Train is given), its perks,
    // the top level and the curve. Ancient Empires' leader has its RTS list (woodcutting, leadership...); Subura has its own (stealth, pickpocket...).
    public sealed class SkillTable
    {
        public readonly string[] names;
        public readonly float[] rates;
        public readonly SkillPerk[] perks;
        public readonly int maxLevel;
        public readonly SkillCurve curve;
        public readonly int sources;          // how many kinds of play the ledger tells apart (Ancient Empires: combat, work, deeds, other)

        public SkillTable(string[] names, float[] rates, SkillPerk[] perks, int maxLevel, SkillCurve curve, int sources)
        {
            this.names = names ?? new string[0];
            this.rates = new float[this.names.Length];
            for (int i = 0; i < this.rates.Length; i++) this.rates[i] = rates != null && i < rates.Length ? rates[i] : 1f;
            this.perks = perks ?? new SkillPerk[0];
            this.maxLevel = Math.Max(1, maxLevel);
            this.curve = curve;
            this.sources = Math.Max(1, sources);
        }

        public int Count => names.Length;

        public int IndexOf(string name) => Array.IndexOf(names, name);

        // The next perk of `skill` above `level`, or null when all are earned.
        public SkillPerk? NextPerk(int skill, int level)
        {
            foreach (var p in perks) if (p.skill == skill && level < p.level) return p;
            return null;
        }
    }
}
