namespace Ancient.Combat
{
    // The body's blend and ease times in ONE place (docs/plans/anim-pipeline-streamline.md, stage A2), beside Combat/AttackTable.cs (the blows' timing). They were statics spread over fifteen partial files
    // of Rts/HumanoidBody; each of those statics still exists (tests and the Dev tools set them) and now STARTS from the number here, the way MeleeFeel's fields start from AttackTable. No number changed
    // in A2: the pure-logic area `responsetable` pins every one to the value it had on 2026-12-10. Stage A5 (one state machine with a blend table) reads its from/to times from here.
    // Seconds unless said. No engine in it.
    public static class ResponseTable
    {
        // ---------------------------------------------------------------- 1. the action layers (Rts/HumanoidBody.Actions.cs, Phased.cs, Work.cs, Additive.cs)
        public const float ActionIn = 0.10f, ActionOut = 0.18f, ActionCross = 0.12f;      // a one-shot comes in, goes out, and takes over from the one it cuts short
        public const float IdleVariant = 0.45f;                                           // an idle variant eases in and out slowly
        public const float BlowIn = 0.05f, BlowCross = 0.07f;                             // a phased blow's layer comes in and takes over quickly: its anticipation is short
        public const float WorkFade = 0.30f;                                              // a work stroke in and out
        public const float HitAdditive = 0.60f, HitAdditiveIn = 0.06f;                    // a wound in the additive layer: its length, and how fast it comes in
        public const float ReguardIn = 0.30f;                                             // the upper layer after a blow when the guard comes back (ANCIENT_REGUARD_EASE)

        // ---------------------------------------------------------------- 2. the guard, the shield and the fists (Guard.cs, Readiness.cs, NoShieldBlock.cs, FistGuard.cs)
        public const float Guard = 0.14f;                                                 // the board up and down
        public const float ShieldCarry = 0.22f;                                           // the board between its carried places
        public const float ShieldReady = 0.45f, ShieldReadyStill = 0.12f;                 // the shield follows a change of readiness; standing still it does so this fast
        public const float Parry = 0.12f, FistGuard = 0.14f, PunchGuard = 0.06f;          // the guard with a weapon and no shield; with the fists; the fists' guard for a punch

        // ---------------------------------------------------------------- 3. the legs (Gait.cs, Stop.cs, TurnClips.cs, Mood.cs)
        public const float LegsBlendRate = 20f;                                           // metres a second squared: how fast the loops follow the real pace
        public const float CadenceSmoothing = 0.05f;
        public const float StopHold = 0.20f, StopStep = 0.26f;                            // a stop: the hold before the feet are placed, and the step that places them
        public const float TurnWait = 0.40f;                                              // standing, a turn clip waits this long before it plays
        public const float LegStanceRate = 5f;                                            // a share a second: a change of weapon blends the legs' stance over a fifth of a second (Gait.cs)
        public const float MoodRate = 2.5f;                                               // a share a second: a mood's stance comes and goes in 0.4 s

        // ---------------------------------------------------------------- 4. reactions (Flinch.cs)
        public const float Flinch = 0.34f;

        /// <summary>The number of values above (the pin counts them, so one added here without a pin fails).</summary>
        public const int Count = 25;
    }
}
