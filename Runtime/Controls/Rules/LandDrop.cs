using Ancient.Combat;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // Landing weight by the height of the drop (moved from Ancient Empires' CommanderController.LandWeight into Saecula Core 0.23.0, same sums in the same order; Ancient Empires' plan
    // docs/plans/combat-feel-formations-plan.md 5.4, stage G1). The inertia's landing (LandStagger.Land) is by the speed of the fall and feels a hop the same as a step off a wall. The drop is the height he fell
    // below where he last stood (a jump on the level is no drop):
    //   under Soft (1 m)       the knees give: the inertia's own landing, no control lost
    //   to Hard (2.5 m)        a hard landing: 0.25 s nearly without control (longer with a load), a dip of the spine
    //   above                  a stumble: 0.6 s nearly without control, a big dip
    // No engine: the caller keeps where the ground was (`groundY`, NaN for unknown), asks Apply on the landing, scales its velocity and plays its own thud, shake and dust.
    public static class LandDrop
    {
        public static float Soft = 1f, Hard = 2.5f, HardSeconds = 0.25f, StumbleSeconds = 0.6f;

        public enum Kind : byte { None = 0, Hard = 1, Stumble = 2 }

        // How far below where he stood he came down (0 when the ground was not known).
        public static float Drop(float groundY, float y) => float.IsNaN(groundY) ? 0f : groundY - y;

        // A landing `drop` metres down with this load: sets the stagger (`land`) and says what it was. `velMult`: what his pace keeps (1 for none); `heavy`: 0.7 to 1.3 by the load (the thud's weight).
        public static Kind Apply(ref LandStagger land, float drop, float load01, float now, out float velMult, out float heavy)
        {
            velMult = 1f; heavy = 0f;
            if (drop < Soft) return Kind.None;
            bool stumble = drop >= Hard;
            float t = stumble ? StumbleSeconds : HardSeconds;
            heavy = 0.7f + 0.6f * Mathf.Min(1f, load01);
            land.Set(now, t * heavy, stumble ? 1f : 0.9f, LeaderInertia.LandDip * (stumble ? 3f : 2f));
            velMult = stumble ? 0.2f : 0.4f;
            return stumble ? Kind.Stumble : Kind.Hard;
        }
    }
}
