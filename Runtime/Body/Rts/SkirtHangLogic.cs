using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The rules of the hanging skirt that need no engine (docs/plans/gown-drape-findings.md, "the hanging skirt that swings"; checked in tools/purelogic, area skirthang). The Roman women's gowns
    // were modelled as a bell wide enough to hold the legs of the wide standing pose and of a stride, because their cloth followed the legs' bones. Near the camera (ANCIENT_SKIRT_HANG, on in play)
    // the same cloth is drawn in to a column, hangs from the nodes of the figure's cloth simulation (Rts/ClothSway.cs: the legs push it, it trails a stride and settles) and the woman who wears it
    // stands with her feet together (Rts/HumanoidBody.GownStance.cs). Far from the camera, in a crowd past the simulation's budget and in a batch run it is the bell of the pack, as before.
    public static class SkirtHangLogic
    {
        public static bool On = Switches.Bool("ANCIENT_SKIRT_HANG", true, false);
        public static float Taper = Mathf.Clamp(Switches.Float("ANCIENT_SKIRT_HANG_TAPER", 0.33f), 0f, 0.6f);         // how much wider the pack's bell is at the floor than at the hips that is taken out (0.33: the Roman bell becomes a column)
        public static float Feet = Mathf.Clamp(Switches.Float("ANCIENT_SKIRT_HANG_FEET", 14f), 4f, 40f) * 0.01f;      // centimetres between the ankles of a gowned woman who stands (the library's idle: about 30)

        // The garments that hang: the Roman woman's long tunic (the common one, the poor one, what shows of the matron's under her stola) and the stola. Another people's gown is added here when
        // its bell is to go too (the rule is the same; its pack needs no change).
        public static bool Wants(string part)
        {
            return part == "rome2_tunica_f" || part == "rome2_tunica_f_poor" || part == "rome2_tunica_f_yoke" || part == "rome2_stola_f";
        }

        // How far from the skirt's axis a point of the cloth at height y stands, as a share of where the pack put it: 1 down to `top` (under the hips), 1 / (1 + taper) at `floor` (the ankle).
        public static float Scale(float y, float top, float floor, float taper)
        {
            if (top - floor < 1e-4f || taper <= 0f) return 1f;
            float t = Mathf.Clamp01((top - y) / (top - floor));
            return 1f / (1f + taper * t);
        }

        // The share of the cloth simulation's nodes in a point at height y: none from 2 cm over the belt up (the pack's own weights: the trunk), all of it from 10 cm under the belt down.
        public static float Share(float y, float belt)
        {
            float k = Mathf.Clamp01((belt + 0.02f - y) / 0.12f);
            return k * k * (3f - 2f * k);
        }

        // How far inside its node the cloth hangs (the nodes stand on the game's own wide skirt; a leg must push the cloth when it reaches the cloth, not when it reaches the node).
        public static float Inset(float nodeReach, float clothReach)
        {
            return Mathf.Clamp(nodeReach - clothReach, -0.1f, 0.25f);
        }

        // How far each ankle is brought in: half of what the two stand wider apart than `want`, by the weight of the stance (0..1).
        public static float FeetIn(float apart, float want, float weight)
        {
            float over = apart - want;
            return over <= 0.002f ? 0f : over * 0.5f * Mathf.Clamp01(weight);
        }
    }
}
