using Ancient.Rts;
using UnityEngine;

namespace Saecula.Core.Day
{
    // One game's clock on the shared rules (ClockRules: the uneven pace, the sun's height). Ancient Empires keeps its own in Climate (weather, seasons, Tempo); a game with none (Subura) makes one of these
    // and ticks it every frame. TimeOfDay: 0 midnight, 0.25 dawn, 0.5 noon, 0.75 dusk.
    public sealed class DayClock
    {
        public float TimeOfDay = 0.3f;
        public int Day = 1;
        public float DaySeconds = ClockRules.DefaultDaySeconds;          // seconds of play for a full day
        public float PinHour = -1f;                                      // >= 0: the clock stands at this hour whatever the time

        public float Hour => TimeOfDay * 24f;
        public float SunHeight => ClockRules.SunHeight(TimeOfDay);
        public float Night => HoursLight.On ? HoursLight.Night(SunHeight) : 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.18f, 0.22f, SunHeight));
        public bool IsDay => Night < 0.5f;

        public void SetHour(float hour) { TimeOfDay = Mathf.Repeat(hour / 24f, 1f); }

        // Moves the clock on by `dt` seconds of play; returns how many midnights it passed (the day counter counts them).
        public int Tick(float dt)
        {
            if (PinHour >= 0f) { TimeOfDay = Mathf.Repeat(PinHour / 24f, 1f); return 0; }
            int midnights = ClockRules.Advance(ref TimeOfDay, dt, ClockRules.DayLength(DaySeconds, 1f));
            Day += midnights;
            return midnights;
        }

        public string Text
        {
            get
            {
                int minutes = Mathf.FloorToInt(TimeOfDay * 24f * 60f);
                return "Day " + Day + "  " + (minutes / 60).ToString("00") + ":" + (minutes % 60).ToString("00");
            }
        }
    }
}
