using UnityEngine;

namespace Ancient.Core
{
    // The sums of the sound that follows the camera (docs/AUDIO_PACK.md, "Camera sound"), with no engine: how muffled the world sounds at a height, which of the day, dusk and night beds is heard, and how quiet the
    // workshops are at night. Audio/CameraSound.cs plays them; the pure-logic area `camerasound` checks them.
    public static class CameraSoundRules
    {
        public const float OpenHz = 22000f, FarHz = 3000f;          // the low-pass cut-off of a camera at the ground and of one at the top of the wheel
        public const float NearHeight = 25f, FarHeight = 160f;       // the camera's height (m, above the ground it looks at): nothing is muffled below the first, fully so from the second

        // 0 close to the ground .. 1 as high as the wheel goes.
        public static float Zoom01(float height, float near = NearHeight, float far = FarHeight) => far <= near ? 0f : Mathf.Clamp01((height - near) / (far - near));

        // The low-pass cut-off for a zoom: a straight line in pitch (octaves), so each step of the wheel sounds as much further.
        public static float CutoffHz(float zoom) => OpenHz * Mathf.Pow(FarHz / OpenHz, Mathf.Clamp01(zoom));

        // The loudness of the world heard from up there: a little less the higher the camera.
        public static float Loudness(float zoom) => 1f - 0.2f * Mathf.Clamp01(zoom);

        public struct Beds { public float morning, dusk, nightWind; }

        // Which bed is heard: `night` is Climate.NightFactor (0 day .. 1 night), `evening` whether the clock is past noon. The morning bed is the day's, the dusk bed (water, frogs, the last birds) swells while the light
        // goes and while it comes back, the night's open air sits under the crickets. The three sum to a steady level, so a change of hour is a cross-fade and never a gap.
        public static Beds BedsFor(float night, bool evening)
        {
            night = Mathf.Clamp01(night);
            float twilight = 4f * night * (1f - night);                              // 0 in full day and in full night, 1 half-way
            var b = new Beds();
            b.morning = (1f - night) * (1f - 0.5f * twilight);
            b.dusk = twilight * (evening ? 1f : 0.45f);                              // (dawn has the birds, dusk the frogs)
            b.nightWind = night * (1f - 0.5f * twilight);
            return b;
        }

        // How loud work is at night: a smith's hammer, an axe, a pick. Full by day, a quarter at full night.
        public static float WorkVolume(float night) => 1f - 0.75f * Mathf.Clamp01(night);
    }
}
