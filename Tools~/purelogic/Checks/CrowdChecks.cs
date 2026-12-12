using Ancient.Rts;

namespace Saecula.PureChecks
{
    // Runtime/Crowds: how many idling townspeople a city shows, and who stands where.
    static class CrowdChecks
    {
        [Area("crowds")]
        static void Rules()
        {
            Check.That(CityCrowdRules.TotalFor(0) == 0f && CityCrowdRules.TotalFor(100000) == CityCrowdRules.MaxTotal, "no people, no crowd; the city is capped");
            Check.That(CityCrowdRules.HourShare(10.5f) > CityCrowdRules.HourShare(14f) && CityCrowdRules.HourShare(14f) < CityCrowdRules.HourShare(17f) && CityCrowdRules.HourShare(3f) < 0.1f, "forenoon peak, afternoon lull, evening stroll, empty night");
            Check.That(System.Math.Abs(CityCrowdRules.HourShare(1f) - CityCrowdRules.HourShare(25f)) < 1e-4f, "the hour wraps");
            Check.That(CityCrowdRules.WeatherShare(1f, 0f, 0f) < CityCrowdRules.WeatherShare(0f, 0f, 0f) && CityCrowdRules.MoodShare(1f) > CityCrowdRules.MoodShare(0f) && CityCrowdRules.WinterShare(true) < 1f, "rain, want and winter thin the crowd");
            Check.That(CityCrowdRules.Slots(CityCrowdRules.Kind.Hub, 1000, 1000) == 56 && CityCrowdRules.Slots(CityCrowdRules.Kind.Water, 5, 5) == 6, "a place holds at most its slots");
            Check.That(CityCrowdRules.PlaceWant(100f, 1f, 2f, 10) == 10f && CityCrowdRules.Level(10f, 5f) == 0 && CityCrowdRules.Level(10f, 200f) == 3, "a place never shows more than its slots; a high camera draws none");
        }
    }
}
