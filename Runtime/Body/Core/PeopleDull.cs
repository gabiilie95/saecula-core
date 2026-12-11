using System;

using Saecula.Core.Settings;
namespace Ancient.Core
{
    // Why the people still shone with ANCIENT_PEOPLE_MATTE on (docs/plans/shiny-rc18-findings.md). The game is in the Gamma colour space, where the Standard shader's dielectric reflects 22 per cent
    // (unity_ColorSpaceDielectricSpec, not the 4 per cent of Linear: docs/plans/lighting-balance-findings.md, "the white veil"), whatever the smoothness, and _GLOSSYREFLECTIONS_OFF only swaps the probe for
    // the flat ambient colour (the film stays). The Standard (Specular setup) shader has the one control that removes both: its specular colour. With the switch on skin, hair, brows and cloth are drawn with
    // it, at a specular of 2 to 3.5 per cent. Metal, eyes and the armour kits keep Standard. No engine in this file: the pure area `peoplematte` runs its checks.
    public static class PeopleDull
    {
        public static bool On = Switches.Bool("ANCIENT_PEOPLE_DULL", true, false);

        public const float DielectricGamma = 0.22f;          // (what Standard reflects in Gamma, the number being replaced)
        public const float SkinSpec = 0.035f, SkinSmooth = 0.15f;
        public const float HairSpec = 0.02f, HairSmooth = 0.10f;
        public const float ClothSpec = 0.02f, ClothSmooth = 0.06f;
        public const string ShaderName = "Standard (Specular setup)";
    }
}
