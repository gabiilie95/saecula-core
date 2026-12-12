using UnityEngine;

namespace Ancient.Rts
{
    // The day's clock with no engine in it (moved out of Climate.cs and Tempo.cs, 2026-11-11, job dc1; behaviour unchanged): how long a day is at each pace, the sun's height, and the uneven pace the clock
    // turns at (the dark hours go by faster than the light ones, so the night is about a fifth of the day). Climate keeps the weather, the seasons' hooks and the lights; Tempo the player's choice of pace.
    // Checked by Dev/ClockChecks.cs (area `clock`) and the section `daylength`.
    public static class ClockRules
    {
        public const float DefaultDaySeconds = 720f, RateDaySeconds = 480f;
        public static readonly float[] DayScales = { 1f, 1.5f, 2f };          // how much longer a day is than at Brisk (Steady, Leisurely)
        public const float NightHaste = 4.5f;       // how many times faster the clock runs in the dead of night than at noon (the dark half of the clock takes about a fifth of the time)
        public const float NightEase = 0.3f;        // the pace eases over the sun's height from +0.3 to -0.3 (about an hour either side of sunset and sunrise)

        // Seconds for a full day: the Brisk figure (never under a minute) times the pace's scale.
        public static float DayLength(float baseDaySeconds, float dayScale) => Mathf.Max(60f, baseDaySeconds) * dayScale;

        // -1 midnight .. 1 noon (the clock: 0 = midnight, 0.25 = dawn, 0.5 = noon, 0.75 = dusk).
        public static float SunHeight(float timeOfDay) => -Mathf.Cos(timeOfDay * Mathf.PI * 2f);

        // How long a stretch of the clock takes, as a multiple of what it would take at an even pace: about 1.6 in the light, 0.36 in the dead of night. The average over a day is exactly one.
        public static float RealPerClock(float t)
        {
            float dark = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(NightEase, -NightEase, -Mathf.Cos(t * Mathf.PI * 2f)));
            float light = 2f * NightHaste / (NightHaste + 1f);
            return Mathf.Lerp(light, light / NightHaste, dark);
        }

        // Moves the clock on by `dt` seconds of play in steps of a second at most (so a long jump follows the same curve); returns how many midnights were passed.
        public static int Advance(ref float timeOfDay, float dt, float dayLength)
        {
            int midnights = 0;
            while (dt > 0f)
            {
                float step = Mathf.Min(dt, 1f);
                dt -= step;
                timeOfDay += step / (dayLength * RealPerClock(timeOfDay));
                if (timeOfDay >= 1f) { timeOfDay -= 1f; midnights++; }
            }
            return midnights;
        }
    }
}
