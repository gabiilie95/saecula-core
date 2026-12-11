using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The lean of soldiers and townsfolk from their OWN motion (ANCIENT_NPC_LEAN; docs/plans/npc-lean-old-walk.md, the audit's finding S3), with no engine in it: HumanoidBody.NpcLean feeds it the body's
    // smoothed ground speed and the drawn figure's yaw rate each time the pose is worked out, and shows the result through the leader's own lean fields (HumanoidBody.Lean).
    //   forward   the speed is followed by a slow copy (Memory); what the speed has gained on it is a start (bow forward, StartPer degrees for each m/s, at most StartMax), what it has lost a stop (lean
    //             back, StopPer, at most StopMax). The gain dies away by itself, so at a steady pace the back is straight again;
    //   sideways  the yaw rate times the speed is the pull of a curve (m/s/s): CurvePer degrees each, into the turn, at most SideMax at a run and less in proportion at a walk, nothing standing;
    //   steady    a dead zone on both (a man in a formation who trims his pace or his facing does not wobble), an ease with the time constant Ease, and a cap on how fast the lean may change.
    // Every step takes the time since the last one, so a body worked out every second frame (the animation levels) gets the same lean as one worked out every frame.
    public static class NpcLeanRules
    {
        public static bool On = Switches.Bool("ANCIENT_NPC_LEAN", true, false);

        public static float Memory = 0.45f;                    // seconds the slow copy of the speed lags by
        public static float GainDead = 0.25f;                  // m/s of change that shows nothing
        public static float StartPer = 2.6f, StartMax = 4f;    // degrees forward for each m/s gained, and the most
        public static float StopPer = 1.6f, StopMax = 3f;      // degrees back for each m/s lost, and the most
        public static float CurveDead = 0.6f, CurvePer = 0.5f, SideMax = 5f, RunRef = 4.2f;      // m/s/s of a curve that shows nothing; degrees for each m/s/s over it; the most, at RunRef m/s or faster
        public static float YawRateMax = 720f;                 // degrees a second: the unit's own turn rate (a jump of the figure, a spawn, is no curve)
        public static float Ease = 0.25f, MaxRate = 20f;       // the time constant of the ease; degrees a second the lean may change by
        public const float Sleep = 0.02f;                      // degrees under which a lean with nothing asked is zero

        public struct State { public float track, f, s; public bool init; }

        // x with `dead` taken off toward zero.
        public static float DeadZone(float x, float dead) => x > dead ? x - dead : x < -dead ? x + dead : 0f;

        // Degrees forward (positive) or back for a change of speed of `gain` m/s.
        public static float WantForward(float gain)
        {
            float g = DeadZone(gain, GainDead);
            return g >= 0f ? Mathf.Min(StartMax, g * StartPer) : Mathf.Max(-StopMax, g * StopPer);
        }

        // Degrees to his right (positive) for a yaw rate (degrees a second, positive turning right) at a ground speed.
        public static float WantSide(float yawRateDeg, float speed)
        {
            if (speed <= 0f) return 0f;
            float curve = Mathf.Clamp(yawRateDeg, -YawRateMax, YawRateMax) * Mathf.Deg2Rad * speed;
            float most = SideMax * Mathf.Clamp01(speed / RunRef);
            return Mathf.Clamp(DeadZone(curve, CurveDead) * CurvePer, -most, most);
        }

        // One eased, rate-capped step of a lean toward what is asked.
        public static float EaseTo(float now, float want, float dt)
        {
            if (dt <= 0f) return now;
            float step = (want - now) * (1f - Mathf.Exp(-dt / Ease));
            float cap = MaxRate * dt;
            now += Mathf.Clamp(step, -cap, cap);
            return want == 0f && Mathf.Abs(now) < Sleep ? 0f : now;
        }

        // `free`: his trunk is his own (false at work, in an action, dying: the lean then eases out).
        public static void Step(ref State st, float speed, float yawRateDeg, float dt, bool free)
        {
            if (!st.init) { st.init = true; st.track = speed; }
            if (dt <= 0f) return;
            st.track = Mathf.Lerp(st.track, speed, 1f - Mathf.Exp(-dt / Memory));
            float wantF = free ? WantForward(speed - st.track) : 0f, wantS = free ? WantSide(yawRateDeg, speed) : 0f;
            st.f = EaseTo(st.f, wantF, dt);
            st.s = EaseTo(st.s, wantS, dt);
        }
    }
}
