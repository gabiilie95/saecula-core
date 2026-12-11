using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Data
{
    // The hair material's tint (owner chose 2026-12-08 on a card: "Yes, warm them"; docs/plans/npc-hair-variety.md). HumanoidBody brightens a hair colour 1.7 times to make up for
    // the grey hair texture (T_Hair_1/2, about 0.56 grey). Clamped channel by channel, a pale colour lost its hue: fair (0.82, 0.66, 0.36) became (1, 1, 0.61), a yellow green,
    // and the lightest shades the same, so fair and grey Celts looked greenish on the grass. With ANCIENT_HAIR_WARM the colour is scaled as a whole (the brightest channel at 1, the
    // hue kept: fair is a warm straw (1, 0.80, 0.44)), and a nearly grey colour gets a faint warm cast (white hair yellows a little; a neutral grey reads green beside grass).
    // ANCIENT_HAIR_WARM=0: the channel clamp, as before. Off in a batch run (recorded counts and pictures stay put). No engine beyond Color: the pure area `hairwarm` runs it.
    public static class HairTint
    {
        public static bool On = Switches.Bool("ANCIENT_HAIR_WARM", true, false);

        public const float Boost = 1.7f;
        public static readonly Color GreyCast = new Color(1f, 0.95f, 0.86f);          // (the warm cast of a grey: a share of each channel)
        public const float GreyLimit = 0.08f;                                         // (a colour whose channels differ by less than this is grey)

        public static Color Tint(Color c, bool warm)
        {
            float r = c.r * Boost, g = c.g * Boost, b = c.b * Boost;
            if (!warm) return new Color(Mathf.Clamp01(r), Mathf.Clamp01(g), Mathf.Clamp01(b), 1f);
            if (Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b)) < GreyLimit) { r *= GreyCast.r; g *= GreyCast.g; b *= GreyCast.b; }
            float m = Mathf.Max(r, Mathf.Max(g, b));
            if (m > 1f) { r /= m; g /= m; b /= m; }
            return new Color(r, g, b, 1f);
        }
    }
}
