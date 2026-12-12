using Ancient.Rts;
using UnityEngine;

namespace Saecula.Core.Day
{
    // The sun's path and the day's light colours, the sums Ancient Empires' ClimateDirector.Light used (moved here with the same expressions in the same order, so its light is unchanged).
    // The hour comes in as the clock's TimeOfDay (0 midnight, 0.25 dawn, 0.5 noon, 0.75 dusk) and the sun's height (ClockRules.SunHeight); `day` is 1 minus the night the light uses (HoursLight.Night).
    public static class DayLight
    {
        public const float MoonElevation = 52f, MoonYaw = 205f;
        public static readonly Color MoonColour = new Color(0.45f, 0.55f, 0.9f);
        public static readonly Color Gray = new Color(0.55f, 0.57f, 0.6f);

        // The sun rises in the east, crosses the sky and sets: its elevation by height, its yaw by the clock.
        public static float SunElevation(float height) => Mathf.Lerp(3f, 68f, Mathf.Clamp01(height));
        public static float SunYaw(float timeOfDay) => Mathf.Lerp(-110f, 110f, Mathf.InverseLerp(0.25f, 0.75f, timeOfDay));

        // The sun or the moon's rotation: the moon's by night, blended by `day`.
        public static Quaternion Rotation(float height, float timeOfDay, float day)
        {
            var sunRot = Quaternion.Euler(SunElevation(height), SunYaw(timeOfDay), 0f);
            var moonRot = Quaternion.Euler(MoonElevation, MoonYaw, 0f);
            return Quaternion.Slerp(moonRot, sunRot, day);
        }

        // Low sun is orange; high sun is warm white (times the season's tint); the moon is blue.
        public static Color SunColour(float height, Color tint) => Color.Lerp(new Color(1f, 0.58f, 0.3f), new Color(1f, 0.94f, 0.82f), Mathf.Clamp01(height * 2.4f)) * tint;
        public static Color LightColour(Color sunColour, float day) => Color.Lerp(MoonColour, sunColour, day);

        // The light's intensity before a lightning flash is added: the moon's at night (a Career night made readable by nightLift), the sun's by day (cloud takes up to 0.55 off; LightBalance lowers the high sun).
        public static float Intensity(float height, float day, float cloud, float nightLift)
            => Mathf.Lerp(0.2f + 0.55f * nightLift + (HoursLight.On ? HoursLight.MoonBoost : 0f), 1.05f * (1f - 0.55f * cloud) * LightBalance.Sun(height), day);

        // The ambient sky colour before a flash is added; `amb` is LightBalance.Ambient(height).
        public static Color AmbientSky(float day, float cloud, float amb, float nightLift)
            => Color.Lerp(new Color(0.07f, 0.09f, 0.2f) + new Color(0.12f, 0.15f, 0.2f) * nightLift, Color.Lerp(new Color(0.5f, 0.6f, 0.76f), Gray, cloud * 0.7f) * amb, day);

        // The ambient ground colour; `shade` is a game's own ground shade colour for this height (white when it has none).
        public static Color AmbientGround(float day, float amb, Color shade)
            => Color.Lerp(new Color(0.03f, 0.03f, 0.05f), new Color(0.27f, 0.25f, 0.2f) * amb * shade, day);

        // A plain equator colour for a game with no look pass of its own (Subura): the sky's cousin, grey-warm by day.
        public static Color AmbientEquator(float day, float cloud, float amb, float nightLift)
            => Color.Lerp(new Color(0.06f, 0.07f, 0.12f) + new Color(0.14f, 0.16f, 0.2f) * nightLift, Color.Lerp(new Color(0.60f, 0.56f, 0.50f) * 0.9f, Gray * 0.9f, cloud * 0.7f) * amb, day);
    }
}
