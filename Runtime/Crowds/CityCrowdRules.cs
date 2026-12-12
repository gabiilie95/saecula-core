using UnityEngine;

namespace Ancient.Rts          // (the namespace is kept: Saecula Core 0.14.0, Runtime/Crowds)
{
    // How many idling townspeople a city shows (Rts/CityCrowds.cs; no engine in this file, so tools/purelogic checks it). The figures are cosmetic: they are not citizens and change nothing in the game.
    //   visible = min(MaxTotal, 0.45 x pop^0.85) x HourShare(hour) x WeatherShare x MoodShare x WinterShare
    //   a town of 50 people is 12 figures at the busiest hour, 200 is 40, 600 is 100, 2000 is 240 (capped) (the cap is 240); the share of the hour is 1 at the forenoon peak, 0.75 in the early afternoon, 0.95 at the
    //   evening stroll, 0.05 at night (a few by the lamps); rain takes up to 70 %, mist a quarter, cloud a seventh; contentment runs it from 0.6 (a town in want) to 1.4 (a town at ease); winter takes a fifth.
    // The figures are spread over the town's public places by weight (the forum or agora most, then the market, the baths and taverns, the temples, the wells), each place holding at most as many as its slots.
    public static class CityCrowdRules
    {
        public const int MaxTotal = 240;                 // figures in a whole city at the busiest
        public const int MaxDrawn = 120;                 // drawn in one frame whatever the camera sees (the budget per screen)
        public const float ShowRange = 125f;             // from the camera: places farther off are not looked at
        public const float NearM = 32f, MidM = 70f;      // animation levels: swapping poses / one static pose; past ShowRange nothing is drawn
        public const float StrategyHeight = 90f;         // a camera higher than this above the ground draws no crowd at all (a figure would be a pixel)

        public enum Kind : byte { Hub, Trade, Faith, Leisure, Water }
        public enum Pose : byte { Stand, Chat, Sit, Browse, Child, Walk }

        public static float TotalFor(int pop) => pop <= 0 ? 0f : Mathf.Min(MaxTotal, 0.45f * Mathf.Pow(pop, 0.85f));

        // Piecewise by the hour of the day (0 to 24): dawn stirring, the forenoon peak, a lull at midday heat, the evening stroll, night.
        static readonly float[] hourAt = { 0f, 5f, 7f, 10f, 13f, 15f, 17f, 19f, 21f, 22f, 24f };
        static readonly float[] hourShare = { 0.05f, 0.05f, 0.5f, 1f, 1f, 0.75f, 0.95f, 0.5f, 0.12f, 0.05f, 0.05f };
        public static float HourShare(float hour)
        {
            hour = Mathf.Repeat(hour, 24f);
            for (int i = 1; i < hourAt.Length; i++)
                if (hour <= hourAt[i]) return Mathf.Lerp(hourShare[i - 1], hourShare[i], Mathf.InverseLerp(hourAt[i - 1], hourAt[i], hour));
            return hourShare[hourShare.Length - 1];
        }

        public static float WeatherShare(float rain, float mist, float overcast) =>
            Mathf.Clamp(1f - 0.7f * Mathf.Clamp01(rain) - 0.25f * Mathf.Clamp01(mist) - 0.15f * Mathf.Clamp01(overcast), 0.15f, 1f);

        public static float MoodShare(float prosperity) => 0.6f + 0.8f * Mathf.Clamp01(prosperity);

        public static float WinterShare(bool winter) => winter ? 0.8f : 1f;

        public static float Visible(int pop, float hour, float rain, float mist, float overcast, float prosperity, bool winter) =>
            TotalFor(pop) * HourShare(hour) * WeatherShare(rain, mist, overcast) * MoodShare(prosperity) * WinterShare(winter);

        // A place's weight among the others, and how many slots (the most it can hold) its footprint gives it.
        public static float KindWeight(Kind k) => k == Kind.Hub ? 3f : k == Kind.Trade ? 2f : k == Kind.Leisure ? 1.5f : k == Kind.Faith ? 1.2f : 0.8f;
        public static int Slots(Kind k, float sizeX, float sizeZ)
        {
            float area = Mathf.Max(0f, sizeX) * Mathf.Max(0f, sizeZ);
            switch (k)
            {
                case Kind.Hub: return Mathf.Clamp(20 + Mathf.RoundToInt(area / 30f), 20, 56);
                case Kind.Water: return 6;
                default: return Mathf.Clamp(8 + Mathf.RoundToInt(area / 30f), 8, 28);
            }
        }
        public static float PlaceWeight(Kind k, int slots) => KindWeight(k) * Mathf.Sqrt(Mathf.Max(1, slots));

        // The figures a place shows now: its share of the whole, never more than its slots.
        public static float PlaceWant(float visibleTotal, float placeWeight, float sumWeights, int slots) =>
            sumWeights <= 0f ? 0f : Mathf.Min(slots, visibleTotal * placeWeight / sumWeights);

        // 0 near (poses swap), 1 mid (one static pose), 2 far (static, no movement), 3 not drawn.
        public static int Level(float dist, float cameraHeightAboveGround)
        {
            if (cameraHeightAboveGround > StrategyHeight || dist > ShowRange) return 3;
            return dist <= NearM ? 0 : dist <= MidM ? 1 : 2;
        }

        // Who is in a place's slots: the order a place fills as its figure count rises, as a repeating pattern of groups (c chat of two to four, s stand, k sit on the steps, b browse the stalls, w walk, h children).
        public static string Pattern(Kind k)
        {
            switch (k)
            {
                case Kind.Hub: return "csckwhscbkcwsh";
                case Kind.Trade: return "bcbwbskcbhw";
                case Kind.Faith: return "skcskwsc";
                case Kind.Leisure: return "ckcskcw";
                default: return "cscsw";
            }
        }
    }
}
