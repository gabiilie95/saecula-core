using UnityEngine;

namespace Ancient.Combat
{
    // The poise numbers, with no engine in them (checked by tools/purelogic, area `poise`; the rules in play: Combatant.Poise.cs, CommanderController.Poise.cs; switch ANCIENT_POISE, PoiseMode.cs).
    // One meter for every body. Blows, bashes and charges drain it by weight; it refills when he is not hit; empty, he is staggered with his guard broken. A guard raised just before a blow
    // lands is a perfect block: the attacker's poise breaks and the defender's next light blow is a counter. A foe with broken poise can take a finisher.
    public static class PoiseRules
    {
        // ---- the meter
        public const float MaxShareOfHealth = 0.4f, MinMax = 50f, MaxMax = 160f;     // a body's poise: 40% of its health, within these
        public const float RefillDelay = 2f, RefillSeconds = 1.5f;                   // not hit for this long, then the meter fills in this time
        public const float BrokenSeconds = 1.0f;                                     // staggered, guard broken (0.8 to 1.2 s)
        public const float LightDamage = 20f, HeavyDamage = 60f, BashDamage = 50f;
        public const float BlockShare = 1f / 3f;                                     // a blocked blow drains this much of its poise damage

        // ---- the perfect block and the counter
        public const float PerfectWindow = 0.18f;                                    // block pressed this long (or less) before the hit
        public const float CounterSeconds = 1.0f;                                    // the window the perfect block opens
        public const float CounterTell = 0.6f, CounterDamage = 1.4f;                 // the counter's tell is this share of a light blow's; it hits this much harder

        // ---- the feint and the finisher
        public const float FeintCostShare = 0.6f;                                    // of a light blow's stamina, on top of the jab's own
        public const float FinisherRange = 2.4f, FinisherDot = 0.5f, FinisherDamage = 1.5f;

        public static float Max(float healthMax) => Mathf.Clamp(healthMax * MaxShareOfHealth, MinMax, MaxMax);

        // The poise damage of the leader's blow: a bash and a heavy by their numbers, a light blow's from its weight (0 to 1) between a light's and half way to a heavy's.
        public static float ForBlow(bool heavy, bool bash, float weight)
        {
            if (bash) return BashDamage;
            if (heavy) return HeavyDamage;
            return Mathf.Lerp(LightDamage, (LightDamage + HeavyDamage) * 0.5f, Mathf.Clamp01(weight));
        }

        // A soldier's, beast's or champion's blow (no weight): a light blow's, more where the blow itself staggers (seconds).
        public static float ForBody(float staggerSeconds) => staggerSeconds <= 0f ? LightDamage : Mathf.Min(HeavyDamage, LightDamage + staggerSeconds * 45f);

        // What is left after a blow: a blocked one drains a third of its damage.
        public static float Drain(float damage, bool blocked) => blocked ? damage * BlockShare : damage;

        // The meter at `now` when it stood at `atHit` at `hitAt`: held for the delay, then filled in RefillSeconds.
        public static float Value(float atHit, float hitAt, float now, float max)
        {
            float t = now - hitAt - RefillDelay;
            if (t <= 0f) return Mathf.Min(atHit, max);
            return Mathf.Min(max, atHit + max * t / RefillSeconds);
        }

        public static bool PerfectBlock(float now, float guardRaisedAt) => now - guardRaisedAt <= PerfectWindow && now >= guardRaisedAt;

        // A finisher needs a foe with broken poise, close (centre to centre, less his radius) and in front.
        public static bool CanFinish(bool broken, float distance, float dot) => broken && distance <= FinisherRange && dot >= FinisherDot;

        // A counter's tell and damage: a light blow's own, turned.
        public static float CounterAnticipation(float a) => Mathf.Max(0.05f, a * CounterTell);
    }
}
