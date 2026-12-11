using UnityEngine;

namespace Ancient.Combat
{
    // The rules of the blow-weight reaction (Combat/BlowWeight.cs, Rts/HumanoidBody.BlowWeight.cs; ANCIENT_BLOW_WEIGHT), with no engine in them so the pure-logic suite checks them (area `blowweight`).
    // A blow that lands moves the struck body by the MASS behind it: the weapon's effective striking mass (its own weight and the arm's share) times the blow's strength, against the mass of the man struck (an
    // armoured man is harder to move, a blocked blow is mostly spent in the shield). The answer is a damped swing of the trunk, head and hips ALONG the way the blow travelled, so a thrust from the front throws the
    // chest back, a cut from a side rolls it away, and a heavy axe or two-hander drops the knees where a dagger barely turns the head. The one who struck leans a little into it (commit, a third of the size).
    // Numbers are metres and degrees at a full reaction (peak 1); every one is capped. Cosmetic: nothing here is read by the simulation.
    public struct BlowReaction
    {
        public float Peak;                  // 0..1: how much of a full reaction this blow is
        public float Duration;              // seconds of the body's own time
        public float ChestBend, HeadSnap;   // degrees, tilted along the blow's travel (the head lags the chest)
        public float Yaw;                   // degrees about the vertical: the head and shoulders turn away from the side struck
        public float HipsDrop, HipsShove;   // metres: the knees give, the hips go along the blow
        public bool Stumble;                // a blow big enough that the feet should be caught (a heavy blow on flesh or mail)
    }

    public static class BlowWeightRules
    {
        // Effective striking mass in kilograms by the weapon class (blade or head plus about a third of the arm): a fist or a dagger is arm alone, a two-hander the whole swing.
        public static readonly float[] StrikeMass = { 2.0f, 2.2f, 3.0f, 3.4f, 4.0f, 4.8f };          // by LockWeight order: Fist, Dagger, OneHand, Spear, Axe, TwoHand
        public const float ReferenceMass = 3.0f;               // a one-hand sword at a middling strength is a peak of about a half
        public const float ArmouredMass = 1.3f, BlockedShare = 0.3f, ParriedShare = 0.15f;       // against a man in mail or bronze; the share of a blow a shield or a parry lets through
        public const float MaxBendDeg = 16f, MaxHeadDeg = 22f, MaxYawDeg = 14f, MaxDropM = 0.07f, MaxShoveM = 0.06f;
        public const float BaseTime = 0.34f, ExtraTime = 0.26f, StumblePeak = 0.8f, CommitShare = 0.33f;

        public static float Mass(LockWeight w) => StrikeMass[(int)w];

        // How big a reaction a blow of `w` at `strength` (0..1) is on a man of `victimScale` (his body's height scale) in this material (flesh, mail or bronze, shield, parry).
        public static BlowReaction Make(LockWeight w, float strength, LockMaterial m, bool armoured, float travelRight, float victimScale = 1f)
        {
            strength = Mathf.Clamp01(strength);
            float through = m == LockMaterial.Shield ? BlockedShare : m == LockMaterial.Parry ? ParriedShare : 1f;
            float victim = (armoured ? ArmouredMass : 1f) * Mathf.Clamp(victimScale, 0.6f, 1.6f);
            float peak = Mathf.Clamp01(Mass(w) * strength * through / victim / ReferenceMass * 0.55f);
            var r = new BlowReaction();
            r.Peak = peak;
            r.Duration = BaseTime + ExtraTime * peak;
            r.ChestBend = MaxBendDeg * peak;
            r.HeadSnap = MaxHeadDeg * peak;
            r.Yaw = -MaxYawDeg * Mathf.Clamp(travelRight, -1f, 1f) * peak;          // (the same sign as ImpactLockRules.Twist: toward the one who struck)
            r.HipsDrop = MaxDropM * peak * peak;                                      // (the knees give mostly on the big blows)
            r.HipsShove = MaxShoveM * peak;
            r.Stumble = peak >= StumblePeak && m != LockMaterial.Shield && m != LockMaterial.Parry;
            return r;
        }

        // The attacker's own commit into a blow that landed on flesh or mail: a third of the struck man's lean, none when it was blocked or parried (the blow stopped dead; the hand's rebound shows that).
        public static float Commit(BlowReaction struck, LockMaterial m) => m == LockMaterial.Shield || m == LockMaterial.Parry ? 0f : struck.Peak * CommitShare;

        // 0..1 through the reaction: in quickly, then a damped swing back with a little overshoot, and over (0) at the end. `lag` (0..0.2) delays it for the head, which trails the chest.
        public static float Curve(float u, float lag = 0f)
        {
            u = Mathf.Clamp01((u - lag) / Mathf.Max(0.0001f, 1f - lag));
            if (u <= 0f || u >= 1f) return 0f;
            const float attack = 0.15f;
            if (u < attack) return Mathf.SmoothStep(0f, 1f, u / attack);
            float v = (u - attack) / (1f - attack);
            float tail = 1f - Mathf.SmoothStep(0f, 1f, (u - 0.9f) / 0.1f);
            return Mathf.Exp(-3.2f * v) * Mathf.Cos(2.6f * v) * tail;
        }
    }
}
