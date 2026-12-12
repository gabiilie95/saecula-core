using UnityEngine;
using Saecula.Core.Settings;

namespace Ancient.Rts
{
    // The daylight balance (docs/plans/lighting-balance-findings.md). The project draws in the Gamma colour space with the Standard lighting, no tone map and an 8-bit picture, so a surface
    // facing the high sun is lit by about 1.5 times its texture (the sun's 1.05 times the sine of its height, plus the sky's 0.6 as ambient) and anything lighter than about two thirds of that
    // clips to white: paving, plaster, a pale stone. With ANCIENT_LIGHT_BALANCE on (the default since 2026-11-10), ClimateDirector.Light scales the day's sun down and the day's ambient by the two factors below while the sun
    // is high; at dawn, at dusk, by night and under cloud-free low sun they are 1 (the day's mood is the same). Nothing is drawn extra and nothing runs besides the two multiplications of the
    // light the director already sets every frame. With ANCIENT_LIGHT_BALANCE=0 both factors are exactly 1 and the old numbers come out bit for bit.
    public static class LightBalance
    {
        public static bool On = true;                          // on since 2026-11-10; the ANCIENT_LIGHT_BALANCE switch is retired, this stays as a test seam (false is the old light, bit for bit)
        public static float SunPeak = Switches.Float("ANCIENT_LIGHT_BALANCE_SUN", 0.72f);              // the sun's intensity at its highest, as a share of the old one
        public static float AmbientPeak = Switches.Float("ANCIENT_LIGHT_BALANCE_AMBIENT", 1f);         // the day's ambient colours at the sun's highest, as a share of the old ones

        // 0 below a sun height of 0.2 (about 16 degrees up: dawn, dusk), 1 from 0.6 (about 42 degrees up: from about nine in the morning to three), smooth between.
        public static float High(float sunHeight) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.6f, sunHeight));

        // The factor on the sun's day intensity.
        public static float Sun(float sunHeight) => On ? Mathf.Lerp(1f, SunPeak, High(sunHeight)) : 1f;

        // The factor on the day's ambient colours.
        public static float Ambient(float sunHeight) => On ? Mathf.Lerp(1f, AmbientPeak, High(sunHeight)) : 1f;
    }
}
