using Saecula.Core.Settings;
using UnityEngine;

namespace Ancient.Rts
{
    // The light at dawn, dusk and night (ANCIENT_HOURS_LIGHT, docs/plans/hours-lighting-findings.md). The pictures of 2026-12-06 showed (a) dusk and dawn that are over too fast: the sun and the sky went from
    // full day (17:00) to night 0.57 (18:00) to 0.99 (18:36), because the night factor ramps over a sun height of -0.18 to 0.22 only; (b) a night that is a dark navy where roofs and ground are near black
    // (moon 0.20, ambient sky 0.07/0.09/0.20). Only the LIGHT changes here (sun, moon, ambient, the sky's night value): Climate.NightFactor itself, which the lamps, the clock and the sim read, is as before.
    public static class HoursLight
    {
        public static bool On = Switches.Bool("ANCIENT_HOURS_LIGHT", true, false);

        // The night factor the light uses: the same curve over a wider band of sun height (-0.30 to 0.30), so the sun goes down and comes up over about twice the time.
        public static float Night(float height)
        {
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.30f, 0.30f, height));
        }

        // The moon's light on top of what the night already has, scaled by the night: a stronger, still blue moon and a little fill on the sky, the walls and the ground, so a town can be read.
        public const float MoonBoost = 0.11f;
        public static Color SkyFill(float night) => new Color(0.05f, 0.06f, 0.10f) * night;
        public static Color EquatorFill(float night) => new Color(0.05f, 0.055f, 0.08f) * night;
        public static Color GroundFill(float night) => new Color(0.02f, 0.02f, 0.03f) * night;
    }
}
