using Ancient.Core;
using Ancient.Data;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // What each kind of person does when he stands about (the owner, 2026-11-10: "idle pose is horrible with the straight body"; docs/plans/idle-pass-findings.md). The game played one idle for every civilian, Loco_Idle
    // (arms 2 to 4 degrees off straight, 0.5 cm a second of movement over its 8 seconds: the stiff one), and one for each stance; the clips we own that stand with a relaxed weight shift were only played now and then
    // as short variants, chosen with the global random numbers. Now each role has a few base idles (which one a body stands in is picked from the unit's number, so the host and a joiner agree and the town does not stand
    // alike) and a list of variants played now and then in an order of its own (HumanoidBody.TickIdles). Every name is a clip the project already imports (HumanoidBody.Clip); nothing here is a new asset.
    // ANCIENT_IDLE_PICKS=0: the old single idle per stance and the random variants.
    // Show (added last, 2026-11-30): a figure put up to be looked at and judged for its build (the Meshy show figures, Rts/MeshyParade.cs). Upright idles only: no Idle_Calm, whose clip bows the trunk 26 degrees and
    // the neck 55 in its middle, and no folded arms; and it is not an armed role (no at-ease leg work).
    public enum IdleRole { CivilMan, CivilWoman, Worker, SoldierEase, SoldierReady, Officer, Archer, Leader, Rider, Show }

    public static class IdleRoles
    {
        public static bool On = Switches.Raw("ANCIENT_IDLE_PICKS") != "0";

        // The civil stance's standing loop, by role. A foot-compatible set: each has its feet within about 25 cm of each other and the arms hanging with a bend, so that the blend into a walk and out of it still reads.
        static readonly string[][] Bases =
        {
            /* CivilMan     */ new[] { "Idle_Calm2", "Idle_Breathing", "Idle_Neutral" },
            /* CivilWoman   */ new[] { "Idle_Neutral", "Idle_Calm2", "Idle_Breathing" },
            /* Worker       */ new[] { "Idle_Breathing", "Idle_Calm2", "Idle_Neutral" },
            /* SoldierEase  */ new[] { "Idle_Neutral", "Idle_Calm2" },
            /* SoldierReady */ new[] { "Idle_Neutral", "Idle_Calm2" },         // (in the civil stance: a spearman and his shield; a drawn sword has its own, Sword_Idle)
            /* Officer      */ new[] { "Idle_Neutral", "Idle_Calm2" },
            /* Archer       */ new[] { "Idle_Neutral", "Idle_Calm2" },         // (the bow's own stance keeps Bow_Idle)
            /* Leader       */ new[] { "Idle_Calm2", "Idle_Neutral", "Idle_Breathing" },
            /* Rider        */ new[] { "Idle_Calm2" },                          // (the upper body on the saddle: the quiet one, its hips hardly move)
            /* Show         */ new[] { "Idle_Calm2", "Idle_Neutral", "Idle_Breathing" },
        };

        // The variants played now and then, by role and stance (the civil stance's, the sword stance's, the bow's).
        static readonly string[][] Variants =
        {
            /* CivilMan     */ new[] { "Idle_Breathing", "Idle_Neutral", "Idle_Calm2", "Idle_Happy", "Idle_Calm" },
            /* CivilWoman   */ new[] { "Idle_Neutral", "Idle_Calm2", "Idle_Happy", "Idle_Breathing", "Idle_Calm" },
            /* Worker       */ new[] { "Idle_Breathing", "Idle_Calm", "Idle_Calm2", "Idle_Neutral", "Idle_Happy" },
            /* SoldierEase  */ new[] { "Idle_Neutral", "Idle_Calm2", "Idle_Breathing" },
            /* SoldierReady */ new[] { "Idle_Offensive", "Idle_Neutral", "Idle_Calm2" },
            /* Officer      */ new[] { "Idle_Talking_Loop", "Idle_Neutral", "Idle_Calm2", "Idle_Breathing" },
            /* Archer       */ new[] { "Bow_IdleLook", "Bow_IdleExamine" },
            /* Leader       */ new[] { "Idle_Breathing", "Idle_Neutral", "Idle_Calm2", "Idle_Calm" },
            /* Rider        */ new string[0],
            /* Show         */ new[] { "Idle_Neutral", "Idle_Calm2", "Idle_Breathing" },
        };
        static readonly string[] SwordVariants = { "Idle_Offensive" };
        static readonly string[] BowVariants = { "Bow_IdleLook", "Bow_IdleExamine" };

        // The owner's packs (Rts/EverydayClips.cs): a woman's own standing loop first among hers; arms folded for a man with his hands free, a worker waiting and a townsman
        // (held a while: HumanoidBody.IdleHold; a soldier at ease has a shield and a spear in them); the long weight shift for everybody on foot; a mood's own (HumanoidBody.Mood).
        static readonly string[] HurtVariants = { "Injured_HurtIdle", "Injured_StumbleIdle" };
        static readonly string[] DrunkVariants = { "Drunk_Idle2", "Drunk_Idle3" };
        static string[][] basesNow, variantsNow;
        static bool nowMocap, nowFolk;
        static void Now()
        {
            if (basesNow != null && nowMocap == MocapSet.Active && nowFolk == TownsfolkTraits.On) return;
            nowMocap = MocapSet.Active; nowFolk = TownsfolkTraits.On;
            basesNow = new string[Bases.Length][]; variantsNow = new string[Variants.Length][];
            for (int r = 0; r < Bases.Length; r++)
            {
                var b = new System.Collections.Generic.List<string>(Bases[r]); var v = new System.Collections.Generic.List<string>(Variants[r]);
                var role = (IdleRole)r;
                if (role == IdleRole.CivilWoman) { b.Insert(0, "LocoF_Idle"); b.Insert(1, "LocoF_Idle"); }          // (twice: two women in five stand in it)
                if ((role == IdleRole.Worker || role == IdleRole.CivilMan)) v.Add("Idle_FoldArms_Loop");
                if (role != IdleRole.Rider && role != IdleRole.Archer && role != IdleRole.SoldierReady) v.Add("Gesture_WeightShift");
                if (nowMocap && role != IdleRole.CivilWoman && role != IdleRole.Archer && role != IdleRole.Rider)          // (the MoCap set: the men's base idles, fidgets and talks; Rts/HumanoidBody.MocapSet.cs)
                {
                    b.Clear(); b.Add(MocapSet.Idle); b.Add(MocapSet.Idle2);
                    v.Clear(); v.AddRange(MocapSet.Fidgets);
                    if (role == IdleRole.Officer) v.AddRange(MocapSet.Talks);
                }
                if (nowFolk) TownsfolkHabits.AddVariants(role, v);          // (the townsfolk's own fidgets once their clips are in the project: Rts/TownsfolkHabits.cs)
                basesNow[r] = b.ToArray(); variantsNow[r] = v.ToArray();
            }
        }

        public static string[] BasesOf(IdleRole role) { Now(); return basesNow[(int)role]; }
        public static string[] VariantsOf(IdleRole role, HumanoidBody.Stance stance)
        {
            Now();
            return stance == HumanoidBody.Stance.Sword ? SwordVariants : stance == HumanoidBody.Stance.Bow ? BowVariants : stance == HumanoidBody.Stance.Hurt ? HurtVariants : stance == HumanoidBody.Stance.Drunk ? DrunkVariants : variantsNow[(int)role];
        }

        // A number from 0 to 1 from the unit's number and what it is for: the same on every machine, nothing random.
        public static float Unit(uint who, int salt)
        {
            uint h = (who == 0 ? 0x9E3779B9u : who) * 2654435761u + (uint)salt * 40503u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        // The base idle of this unit in this role: one of the role's, the first the project has.
        public static string BaseFor(IdleRole role, uint who)
        {
            var set = BasesOf(role);
            int n = 0;
            foreach (var c in set) if (HumanoidBody.Clip(c) != null) n++;
            if (n == 0) return null;
            int pick = Mathf.Min(n - 1, (int)(Unit(who, 21) * n));
            foreach (var c in set) if (HumanoidBody.Clip(c) != null && pick-- == 0) return c;
            return null;
        }

        // The variant after `count` others, not the one just played; null when the role has none.
        public static string VariantFor(IdleRole role, HumanoidBody.Stance stance, uint who, int count, string last)
        {
            var set = VariantsOf(role, stance);
            int n = 0;
            foreach (var c in set) if (HumanoidBody.Clip(c) != null) n++;
            if (n == 0) return null;
            for (int tries = 0; tries < 4; tries++)
            {
                int pick = Mathf.Min(n - 1, (int)(Unit(who, 300 + count * 4 + tries) * n));
                foreach (var c in set) if (HumanoidBody.Clip(c) != null && pick-- == 0) { if (c != last || n == 1 || tries == 3) return c; break; }
            }
            return null;
        }

        // Seconds until the first idle variant, and between the next ones (the old ranges: 3 to 14, then 8 to 24).
        public static float FirstGap(uint who) => 3f + 11f * Unit(who, 22);
        public static float NextGap(uint who, int count) => 8f + 16f * Unit(who, 500 + count);
    }
}
