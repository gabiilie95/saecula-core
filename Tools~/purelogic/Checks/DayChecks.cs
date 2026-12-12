using Ancient.Rts;
using Saecula.Core.Day;

namespace Saecula.PureChecks
{
    // Runtime/Day: the clock's pace and the sun's height, the light's night band, the daylight balance and the one-game clock.
    static class DayChecks
    {
        [Area("day")]
        static void Clock()
        {
            Check.That(System.Math.Abs(ClockRules.SunHeight(0.5f) - 1f) < 1e-5f && System.Math.Abs(ClockRules.SunHeight(0f) + 1f) < 1e-5f && System.Math.Abs(ClockRules.SunHeight(0.25f)) < 1e-5f, "noon is 1, midnight -1, dawn 0");
            Check.That(ClockRules.RealPerClock(0.5f) > 1.5f && ClockRules.RealPerClock(0f) < 0.4f, "the light hours take longer than the dark ones");
            var c = new DayClock { DaySeconds = 720f, TimeOfDay = 0.3f };
            float t = 0f; int turns = 0;
            while (turns == 0 && t < 5000f) { turns += c.Tick(0.5f); t += 0.5f; }
            Check.That(turns == 1 && c.Day == 2 && System.Math.Abs(t - 0.7f * 720f) < 0.2f * 720f, "a clock started at 7 h passes its first midnight within the day (" + t + " s)");
            c.PinHour = 12f; c.Tick(1f);
            Check.That(System.Math.Abs(c.Hour - 12f) < 1e-4f && c.IsDay, "a pinned clock stands at its hour");
            c.PinHour = -1f; c.SetHour(0f);
            Check.That(!c.IsDay && c.Night > 0.99f, "midnight is night");
        }

        [Area("daylight")]
        static void Light()
        {
            Check.That(HoursLight.Night(-1f) > 0.999f && HoursLight.Night(1f) < 0.001f, "the light's night is 1 at midnight and 0 at noon");
            Check.That(HoursLight.Night(0f) > 0.4f && HoursLight.Night(0f) < 0.6f, "half night at sunset");
            Check.That(LightBalance.Sun(-0.5f) == 1f && LightBalance.Sun(1f) < 1f && LightBalance.Ambient(0f) == 1f, "the balance lowers only the high sun");
        }
    }
}
