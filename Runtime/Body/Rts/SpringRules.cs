using UnityEngine;

namespace Ancient.Combat
{
    // The damped-spring maths of the leader's reaction springs (Rts/HumanoidBody.ReactionSprings.cs; ANCIENT_REACTION_SPRINGS; docs/plans/onfoot-weight-plan.md stage C, leader-physics-feel-note.md P2),
    // with no engine in it so the pure-logic suite checks it (area `springs`). A blow does not set a pose, it gives a spring a VELOCITY: the upper body is shoved, goes past where it was shoved to, comes back
    // past rest by a smaller amount and settles, the way a body on its own muscles does. One spring per axis (degrees, degrees a second); the body's channels are trunk, head and weapon hand, each two axes
    // (along the body's forward and along its right). Numbers are degrees and seconds; every extent is capped, and a spring that has settled is put to sleep so it costs nothing. Cosmetic: nothing here is read
    // by the simulation, the wire or a save.
    public static class SpringRules
    {
        // Natural frequency (rad/s) and damping ratio by channel: the trunk is the slowest and best damped, the head follows it quicker, the weapon hand is the loosest (it is on the end of the arm).
        public const float TrunkOmega = 14f, TrunkZeta = 0.40f;
        public const float HeadOmega = 18f, HeadZeta = 0.35f;
        public const float HandOmega = 16f, HandZeta = 0.30f;
        // How far a channel may ever be turned (degrees): the trunk's share stays under the 20 degree trunk limit (HumanoidBody.TrunkLimit) with the blow-weight bend and the lean under it.
        public const float TrunkMaxDeg = 9f, HeadMaxDeg = 14f, HandMaxDeg = 14f;
        // The velocity (degrees a second) a full blow (peak 1) gives each channel.
        public const float TrunkKick = 240f, HeadKick = 360f, HandKick = 600f;
        // A struck soldier's kick is this share of the leader's (ANCIENT_SOLDIER_SPRINGS, Rts/HumanoidBody.SoldierSprings.cs): a line of men each rocking as far as the hero would read as noise.
        public const float SoldierShare = 0.8f;
        // Asleep: the extent and the speed under which a spring is at rest.
        public const float RestDeg = 0.15f, RestSpeed = 1.5f;
        public const float MaxStep = 1f / 240f;          // the integrator's largest step, seconds (a slow frame is cut into steps of it so the spring never blows up)

        public struct Axis
        {
            public float x, v;
            public bool Asleep => Mathf.Abs(x) < RestDeg && Mathf.Abs(v) < RestSpeed;
        }

        // One semi-implicit Euler step (stable for omega * h well under 2; the steps are cut to MaxStep). `x` degrees, `v` degrees a second, towards 0.
        public static void Step(ref Axis a, float omega, float zeta, float dt, float maxDeg)
        {
            if (dt <= 0f) return;
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / MaxStep), 1, 64);
            float h = dt / n;
            for (int i = 0; i < n; i++)
            {
                float acc = -omega * omega * a.x - 2f * zeta * omega * a.v;
                a.v += acc * h;
                a.x += a.v * h;
            }
            if (a.x > maxDeg) { a.x = maxDeg; if (a.v > 0f) a.v = 0f; }          // (a stop, not a bounce: the cap holds the extent)
            else if (a.x < -maxDeg) { a.x = -maxDeg; if (a.v < 0f) a.v = 0f; }
            if (a.Asleep) { a.x = 0f; a.v = 0f; }
        }

        // The velocity a blow of `peak` (0..1) gives a channel, split along the body's forward and right by the blow's direction (`along`, `across`: the blow's unit direction's dot with them).
        public static void Kick(ref Axis fwd, ref Axis right, float peak, float kick, float along, float across, float scale = 1f)
        {
            peak = Mathf.Clamp01(peak);
            fwd.v += kick * peak * scale * along;
            right.v += kick * peak * scale * across;
        }

        // The fraction of the first swing the spring comes back past rest by: exp(-pi zeta / sqrt(1 - zeta^2)).
        public static float Overshoot(float zeta)
        {
            zeta = Mathf.Clamp(zeta, 0f, 0.99f);
            return Mathf.Exp(-Mathf.PI * zeta / Mathf.Sqrt(1f - zeta * zeta));
        }

        // About how long a spring kicked to `peakDeg` takes to be under RestDeg (the envelope exp(-zeta omega t)).
        public static float SettleTime(float omega, float zeta, float peakDeg)
        {
            if (peakDeg <= RestDeg) return 0f;
            return Mathf.Log(peakDeg / RestDeg) / Mathf.Max(0.01f, zeta * omega);
        }

        // The angle a kick of `v` degrees a second reaches first, before the cap: x(t) = v / wd * exp(-zeta omega t) * sin(wd t), largest where tan(wd t) = wd / (zeta omega).
        public static float FirstPeak(float v, float omega, float zeta)
        {
            zeta = Mathf.Clamp(zeta, 0.01f, 0.99f);
            float wd = omega * Mathf.Sqrt(1f - zeta * zeta);
            float t = Mathf.Atan2(wd, zeta * omega) / wd;
            return Mathf.Abs(v) / wd * Mathf.Exp(-zeta * omega * t) * Mathf.Sin(wd * t);
        }
    }
}
