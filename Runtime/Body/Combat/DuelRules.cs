using UnityEngine;

namespace Ancient.Combat
{
    // The numbers of a soldier's duelling, with no engine in them (checked by tools/purelogic, area `duels`; the rules in play: Rts/RtsUnit.Duel.cs, Combat/Combatant.Duel.cs; switch ANCIENT_AI_DUELS, DuelMode.cs).
    //   * PACE: between two exchanges a man pauses (0.6 to 1.5 s by his temper), guarding or circling, and now and then feints; a bold man sometimes follows a blow up at once.
    //   * THE READ: he sees the foe's blow coming (a wind-up, or a swing in the air) and may guard it. He needs his REACTION time to answer: a tell shorter than that is not answered. By his skill he guards
    //     with a chance, and of those some raise the guard just before the blow lands (inside PoiseRules.PerfectWindow): a perfect block. Skill is the Fighting dial (Gentle, Normal, Hard) and one step more for a champion.
    //   * HURT OR WINDED: below a health or stamina mark he steps back behind his guard for a moment and closes again.
    //   * THE BLOW: light, heavy (slower, harder, drains more poise, tires him) or a feint (a tell with no blow behind it, aimed at the leader's guard), by temper and wind.
    //   * THE WOUND: classified front, back, left or right of the body, and the clip chosen by it and by the blow's weight.
    public enum DuelTemper { Cautious = 0, Steady = 1, Bold = 2 }
    public enum HitDir { Front = 0, Back = 1, FromLeft = 2, FromRight = 3 }
    public enum DuelBlow { Light = 0, Heavy = 1, Feint = 2 }

    public static class DuelRules
    {
        // ---- the pace
        public static readonly float[] PauseMin = { 1.0f, 0.8f, 0.6f }, PauseMax = { 1.5f, 1.2f, 0.9f };
        public static readonly float[] FollowUpChance = { 0f, 0.1f, 0.25f };                // a follow-up blow with no pause
        public static float Pause(DuelTemper t, float u) => Mathf.Lerp(PauseMin[(int)t], PauseMax[(int)t], Mathf.Clamp01(u));
        public static bool FollowsUp(DuelTemper t, float u) => u < FollowUpChance[(int)t];
        public static readonly float[] GuardPauseShare = { 0.7f, 0.45f, 0.2f };            // of the pauses, the share spent behind a raised guard (the rest circling)
        public const float CircleSpeed = 0.45f;                                              // of his pace, across the foe

        // ---- the read (a tier: 0 Gentle, 1 Normal, 2 Hard, 3 a champion on Hard)
        public static readonly float[] Reaction = { 0.45f, 0.30f, 0.20f, 0.14f };            // seconds
        public static readonly float[] BlockChance = { 0.30f, 0.55f, 0.75f, 0.90f };
        public static readonly float[] PerfectChance = { 0.03f, 0.12f, 0.25f, 0.40f };       // of the blows he guards
        public const float ReactionJitter = 0.06f, GuardHold = 0.35f, LastRaise = 0.03f;      // +/- of the reaction; the guard stays up this long past the hit; a guard is raised no later than this before the hit

        public static int Tier(int dial, bool champion) => Mathf.Clamp(dial + (champion ? 1 : 0), 0, 3);

        // Plans the answer to a blow seen at `seenAt` that lands at `hitAt`. Three draws (0 to 1) decide: whether he guards, whether perfectly, and how close to the hit. False: he does not guard it
        // (not seen, too late to answer, or not minded to). `raiseAt` is when the guard goes up.
        public static bool PlanBlock(int tier, float seenAt, float hitAt, float uReact, float uBlock, float uPerfect, float uTiming, out bool perfect, out float raiseAt)
        {
            perfect = false; raiseAt = 0f;
            tier = Mathf.Clamp(tier, 0, 3);
            float ready = seenAt + Reaction[tier] + (uReact * 2f - 1f) * ReactionJitter;
            if (ready > hitAt - LastRaise) return false;                                         // the blow is on him before he can answer
            if (uBlock >= BlockChance[tier]) return false;
            perfect = uPerfect < PerfectChance[tier];
            if (perfect)
            {
                float lead = Mathf.Lerp(LastRaise, PoiseRules.PerfectWindow - 0.02f, Mathf.Clamp01(uTiming));
                raiseAt = Mathf.Max(ready, hitAt - lead);
            }
            else raiseAt = Mathf.Min(ready, hitAt - PoiseRules.PerfectWindow - 0.02f);          // (an early guard: held up, soaks the blow, not perfect)
            if (!perfect && raiseAt < seenAt) raiseAt = seenAt;
            return true;
        }

        // ---- hurt or winded
        public static readonly float[] BackOffHealth = { 0.45f, 0.30f, 0.18f };             // below this share of health he steps back (a cautious man sooner)
        public const float BackOffStamina = 0.2f, ResumeStamina = 0.5f;
        public const float BackOffMin = 1.4f, BackOffMax = 2.4f, BackOffCooldown = 3f, BackOffSpeed = 0.7f;
        public static bool ShouldBackOff(DuelTemper t, float healthShare, float staminaShare) => healthShare < BackOffHealth[(int)t] || staminaShare < BackOffStamina;

        // ---- the blow
        public static readonly float[] HeavyChance = { 0.10f, 0.18f, 0.30f }, FeintChance = { 0.05f, 0.12f, 0.18f };
        public const float HeavyMult = 1.6f, HeavyTell = 1.4f, HeavyRecovery = 0.5f, HeavyExtraCost = 3f, HeavyStamina = 0.5f, FeintStamina = 0.35f, FeintShare = 0.55f;
        // `isLeaderFoe`: only the leader's guard is a thing to bait with a feint (a soldier's blow has no tell to cut short).
        public static DuelBlow ChooseBlow(DuelTemper t, float staminaShare, bool leaderFoe, float u)
        {
            if (staminaShare < FeintStamina) return DuelBlow.Light;                              // a tired man does not waste a blow
            float feint = leaderFoe ? FeintChance[(int)t] : 0f;
            if (u < feint) return DuelBlow.Feint;
            if (staminaShare >= HeavyStamina && u < feint + HeavyChance[(int)t]) return DuelBlow.Heavy;
            return DuelBlow.Light;
        }

        // ---- the wound
        // Which side of the body took a blow that travelled along `blow` (flat) when the body faces `forward`.
        public static HitDir Classify(Vector3 forward, Vector3 blow)
        {
            forward.y = 0f; blow.y = 0f;
            if (forward.sqrMagnitude < 1e-4f || blow.sqrMagnitude < 1e-4f) return HitDir.Front;
            forward.Normalize(); blow.Normalize();
            float along = Vector3.Dot(blow, forward), side = Vector3.Dot(blow, Vector3.Cross(Vector3.up, forward));
            if (Mathf.Abs(along) >= Mathf.Abs(side)) return along > 0f ? HitDir.Back : HitDir.Front;
            return side > 0f ? HitDir.FromLeft : HitDir.FromRight;                               // (a blow travelling to his right came from his left)
        }

        public const float HeavyWound = 40f;                                                      // a blow of this much poise damage or more is a heavy wound
        public static readonly string[] FrontLight = { "Sword_Impact1", "Sword_Impact2" };
        public const string FrontHeavy = "Sword_Impact3", SideHit = "Hit_Chest", BackHit = "Hit_Head";
        // The owned clips (Mixamo Sword_Impact1 to 3, the Quaternius Hit_Chest and Hit_Head): a wound from the front is the sword set's (the third, the heaviest, for a heavy blow), from a side the chest
        // clip, from behind the head clip.
        public static string HitClip(HitDir d, bool heavy, uint salt)
        {
            switch (d)
            {
                case HitDir.Back: return BackHit;
                case HitDir.FromLeft: case HitDir.FromRight: return SideHit;
                default: return heavy ? FrontHeavy : FrontLight[(int)(salt % (uint)FrontLight.Length)];
            }
        }
    }
}
