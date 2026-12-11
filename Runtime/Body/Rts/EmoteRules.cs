namespace Ancient.Rts
{
    // The rules of the owned-clip emotes with no engine in them (docs/plans/owned-animations-survey.md; the clips are the bought sword-and-shield pack's heal loop, taunts and emote loop, Rts/YummyEmotes.cs).
    // Plain C#: the pure-logic suite compiles it. A body's picks come from its unit's number, never from the random stream, so two men of one number cheer the same way and nothing is saved or sent.
    public static class EmoteRules
    {
        public const string HealLoop = "IP_heal_loop", EmoteLoop = "IP_emote_loop";
        public static readonly string[] Taunts = { "IP_taunt_01", "IP_Taunt_02", "IP_taunt_03", "IP_taunt_04" };

        // A medic mends a man within this long of the last mending (RtsUnit.Roles.cs treatedAt), so he is "at his work".
        public const float TendWindow = 0.8f;
        // The heal loop is 1.5 s long; the next one is begun this long before the last ends, so the two blend (the body's second slot) and the hands do not drop between.
        public const float TendLead = 0.45f;
        // A burst never takes more bodies than this (the cost of a victory with a big army near the camera).
        public const int MaxPerBurst = 40;
        // A place taken: the men of the taking team within this many metres of it cheer.
        public const float TakenRadius = 45f;

        // Should a medic who mended a man at `treatedAt` begin the heal loop at `now`? `busyUntil` is when his last loop ends; he stands still and is not running from a foe.
        public static bool TendWanted(bool on, float now, float treatedAt, float busyUntil, bool moving, bool fleeing)
            => on && !moving && !fleeing && now - treatedAt < TendWindow && now >= busyUntil - TendLead;

        // Who cheers: soldiers, heroes and leaders (not villagers at their work, medics, engines or beasts).
        public static bool Cheers(bool soldier, bool leaderOrHero, bool medic, bool siege, bool animal, bool dead, bool hidden)
            => !dead && !hidden && !medic && !siege && !animal && (soldier || leaderOrHero);

        // The clip a man of this number cheers with: four in six taunt (the pack's four taunts by his number), two in six wave the emote loop.
        public static string CheerClip(uint who)
        {
            uint n = Mix(who) % 6u;
            return n < 4u ? Taunts[n] : EmoteLoop;
        }

        // Where in the clip he comes in (0 to 0.5 of it), so a crowd of one number's worth is not in step.
        public static float CheerPhase(uint who) => 0.5f * ((Mix(who ^ 0x9E3779B9u) >> 8) & 0xFFFFu) / 65535f;

        // A small integer hash (the unit's number is a counter, so its low bits alone would repeat).
        static uint Mix(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16;
            return x;
        }
    }
}
