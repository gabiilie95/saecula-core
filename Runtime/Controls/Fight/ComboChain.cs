using UnityEngine;

namespace Ancient.Combat
{
    // The founder's sword combo, by click timing alone. The timing is HIDDEN: nothing on the screen marks it (no bar, no pips, no words). The blow that falls on the cadence (a
    // click in the last fifth of the recovery, and a little after) rings fuller, lands heavier, throws the foe further and costs less wind; a blow struck early (the chain
    // continuing in the middle of the recovery, which is what mashing gives) is ragged: lighter, dull, and costs half as much again; one struck late is plain. See docs/GAME_FEEL.md.
    // The first blow is an ordinary click; a click as the blow finishes follows it with the next, and a third
    // makes the finisher. Nothing new to learn (keep clicking and the chain comes of itself); the skill is the rhythm: a click in the last fifth of the
    // recovery is a PERFECT and hits a quarter harder. Too early is ignored (and remembered for a moment, so nothing is lost), too late and the chain starts again.
    // Moved from Ancient Empires' Combat/ComboChain.cs into Saecula Core 0.28.0 (name, namespace and GUID kept): both games' fighters chain their blows by the same clock.
    public struct ComboChain
    {
        public enum Verdict { Ignore, Start, Chain, Perfect }

        // How a blow that was struck sits against the cadence: plain (the first of a chain), ragged (the chain continued early: mashing), loose (continued late), on the cadence.
        public enum Feel { Plain, Ragged, Loose, Cadence }

        // The multipliers of the feels (CombatTuning.LightCost is the plain cost). A blow on the cadence is cheaper and lets him breathe sooner after it (the regeneration is held back only
        // CadenceBreath seconds, not the usual 0.9), so a steady cadence is sustainable; a ragged blow is dearer, lighter and throws the foe less, so mashing is never worth it.
        public const float CadenceCost = 0.5f, RaggedCost = 1.5f, CadenceBreath = 0.2f;
        public const float RaggedDamage = 0.7f, RaggedKnock = 0.7f, CadenceKnock = 1.3f;

        // One blow of the chain: how hard, how far it reaches, how it throws the foe, how long it takes to recover, which swing is drawn.
        public struct Blow { public float damage, reachAdd, minDot, knock, recovery; public string clip; public float shake, hitStop; }

        public static readonly Blow[] Blows =
        {
            new Blow { damage = 1.0f, reachAdd = 0.0f, minDot = 0.2f,  knock = 2.5f, recovery = 1.0f,  clip = "Sword_Slash3",  shake = 0.05f, hitStop = 0f },
            new Blow { damage = 1.2f, reachAdd = 0.2f, minDot = 0.1f,  knock = 3.0f, recovery = 0.85f, clip = "Sword_Attack2", shake = 0.08f, hitStop = 0f },
            new Blow { damage = 1.7f, reachAdd = 0.5f, minDot = -0.1f, knock = 7.0f, recovery = 1.3f,  clip = "Sword_Attack4", shake = 0.22f, hitStop = 0.07f },
        };
        public const float PerfectDamage = 1.25f, OpenAt = 0.5f, PerfectFrom = 0.8f, PerfectSlack = 0.14f, Grace = 0.45f;
        public static int Count => Blows.Length;

        public int Limit;                // the chain's length when a stance of the UAL2 sword set makes it other than Count (0: Count; Combat/Ual2Sword.cs)
        int Len => Limit > 0 ? Limit : Count;
        public int Step;                 // blows landed in the chain so far (0 when there is no chain)
        public float SwingAt, Length;    // when the last blow was struck, and how long it takes to recover
        public int Perfects;             // perfect clicks in this chain

        public bool Active(float now) => Step > 0 && now - SwingAt <= Length + Grace;

        // What a click at `now` means.
        public Verdict Judge(float now)
        {
            if (Done || !Active(now)) return Verdict.Start;               // after the finisher the next click is a fresh chain (once it has recovered)
            float t = now - SwingAt;
            if (t < OpenAt * Length) return Verdict.Ignore;
            return t >= PerfectFrom * Length && t <= Length + PerfectSlack ? Verdict.Perfect : Verdict.Chain;
        }

        // How a click that is judged `v` at `now` sits against the cadence (what it will feel like).
        public Feel FeelOf(Verdict v, float now)
        {
            if (v == Verdict.Perfect) return Feel.Cadence;
            if (v != Verdict.Chain) return Feel.Plain;
            return now - SwingAt < PerfectFrom * Length ? Feel.Ragged : Feel.Loose;
        }

        public static float CostMult(Feel f) => f == Feel.Cadence ? CadenceCost : f == Feel.Ragged ? RaggedCost : 1f;
        public static float DamageMult(Feel f) => f == Feel.Cadence ? PerfectDamage : f == Feel.Ragged ? RaggedDamage : 1f;
        // How long the breath is held back after the blow (seconds), or -1 for the usual delay of the stamina: a blow that starts a chain or falls on the cadence lets him breathe soon, so a steady
        // cadence is sustainable even with a quick sword; a ragged or a loose one does not.
        public static float BreathOf(Feel f) => f == Feel.Cadence || f == Feel.Plain ? CadenceBreath : -1f;
        public static float KnockMult(Feel f) => f == Feel.Cadence ? CadenceKnock : f == Feel.Ragged ? RaggedKnock : 1f;

        // Where in its recovery the chain is (0 to 1 and a little beyond), for the timing bar.
        public float Progress(float now) => Length <= 0f ? 1f : (now - SwingAt) / Length;

        // The blow a click would make (after a Start the first; the chain continues to the finisher, which ends it).
        public int NextIndex(Verdict v) => v == Verdict.Start ? 0 : Mathf.Min(Step, Len - 1);

        // A blow was struck.
        public void Struck(Verdict v, float now, float recovery)
        {
            int index = NextIndex(v);
            Step = index + 1;
            if (v == Verdict.Start) Perfects = 0;
            if (v == Verdict.Perfect) Perfects++;
            SwingAt = now;
            Length = recovery;
            if (Step >= Len) Step = Len;                        // the finisher: nothing follows it (see Done)
        }

        public bool Done => Step >= Len;
        public void Reset() { Step = 0; Perfects = 0; }
    }
}
