using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // The gladius' third light blow, quicker and snappier (owner 2026-12-01: "the last finisher in the 3 light attacks should be quicker and snappier"). MoveSet.Blow hands the gladius' finisher
    // (Rome's shield bash and gladius `romefin`, anybody else's `sword3`) out as a tuned copy: a shorter wind-up and recovery, a second contact that follows the first sooner, a sharper contact (a touch
    // more camera kick and punch, a freeze that is a little shorter so the hit is crisp rather than heavy). The clips, damage, reach, knock and stagger are unchanged, so the chain's damage is the same.
    // The deliberate wind-up (CombatWindup) and the blow tempo still multiply the tell afterwards, so the finisher stays the readable one of the chain, only less sluggish. Engine-free (pure-logic area `finishersnap`).
    // ANCIENT_FINISHER_SNAP=0 (Dev row "Snappy gladius finisher"): the finisher as before. On in play, off in a batch run (no other test section moves). It changes when the blow lands: a simulation switch.
    public static class FinisherSnap
    {
        public static bool On = Switches.Bool("ANCIENT_FINISHER_SNAP", true, false);

        public const float TellScale = 0.78f;          // x on the wind-up (tell and its cap): the Consul's 0.26 s becomes about 0.20 s
        public const float RecoveryScale = 0.80f;      // x on the recovery after contact
        public const float SecondScale = 0.75f;        // x on the delay of the second contact (Rome's bash to gladius: 0.17 s becomes about 0.13 s)
        public const float FreezeScale = 0.85f;        // x on the freeze share at contact: crisper
        public const float KickScale = 1.15f, PunchScale = 1.10f;   // the view's kick and field-of-view punch, a little sharper
        public const float TellFloor = 0.10f, RecoveryFloor = 0.25f, SecondFloor = 0.11f;     // never quicker than these (a blow must stay readable, and the second contact a distinct hit)

        public static float Tell(float tell) => On ? Max(tell * TellScale, TellFloor, tell) : tell;
        public static float Recovery(float recovery) => On ? Max(recovery * RecoveryScale, RecoveryFloor, recovery) : recovery;
        public static float SecondDelay(float delay) => On ? Max(delay * SecondScale, SecondFloor, delay) : delay;
        public static float Freeze(float freeze) => On ? freeze * FreezeScale : freeze;
        public static float Kick(float kick) => On ? kick * KickScale : kick;
        public static float Punch(float punch) => On ? punch * PunchScale : punch;

        // the scaled value, held at its floor, but never above the original (a move already quicker than the floor is left alone)
        static float Max(float scaled, float floor, float original) => scaled < floor ? (original < floor ? original : floor) : scaled;
    }
}
