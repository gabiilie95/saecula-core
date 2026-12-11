using UnityEngine;

namespace Ancient.Combat
{
    // The clock of the view's feel (camera kick, nod, dolly, the impact effects' gaps, the animation LOD's refresh): real time as played, but the fixed frames when a run fixes them
    // (Time.captureDeltaTime: the pictures and the replay tests). Before this, a loaded machine ran the same recorded frames against a different wall clock, so which frame a dolly or a
    // refresh fell on moved from run to run (the founderseam determinism checks). Nothing changes in play, where captureDeltaTime is 0.
    public static class FeelClock
    {
        public static float Now => Time.captureDeltaTime > 0f ? Time.time : Time.unscaledTime;
        public static float Dt => Time.captureDeltaTime > 0f ? Time.captureDeltaTime : Time.unscaledDeltaTime;
    }
}
