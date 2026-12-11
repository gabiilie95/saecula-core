using System;

using Saecula.Core.Settings;
namespace Ancient.Core
{
    // Why people shone, and the switch that fixes it (docs/plans/npc-shine-findings.md). No engine in this file: the pure-logic area `peoplelook` runs it.
    //
    // THE SHINE. The game is Built-in Standard, Gamma colour space, Ultra quality (reflection intensity 0.55, the skybox probe). In that shader even a low smoothness picks up the sky at a glancing angle (the
    // "white veil" of docs/plans/lighting-balance-findings.md) and the sun's highlight is a bright lens. What the people carried:
    //   skin  (HumanoidBody.SetSkin, Prims.Skin)   smoothness 0.22 and 0.32 under a strong normal map: a plastic doll's
    //   hair  (HumanoidBody.Attach)                smoothness 0.30 on an albedo multiplied by 1.7: a helmet of lacquer
    //   the clothes kits' msa maps                 smoothness 0.11-0.15 median, 0.30 at the 95th percentile (cloth is a dull surface; Standard still paints a sky film on it at 0.15)
    //   every one of these                         glossy reflections on, so the sky shows at the silhouette of a tunic, an arm, a head
    // The fix (ANCIENT_PEOPLE_MATTE): skin 0.10, hair 0.12, brows 0.05, the clothes kits' smoothness map scaled by 0.5 (`_GlossMapScale`), and glossy reflections and specular off on cloth and hair, so
    // the sky does not paint a film on them. Eyes (wet, 0.85) and every metal keep theirs; the armour kits are untouched (their metal is the point, and their leather and wood share one atlas with the
    // metal, which only a re-bake can separate: findings, "what was left").
    //
    public static class PeopleMatte
    {
        public static bool On = Switches.Bool("ANCIENT_PEOPLE_MATTE", true, false);

        // The numbers, old and new, in one place (the checks read them from here).
        public const float SkinOld = 0.22f, SkinNew = 0.10f;
        public const float SkinProceduralOld = 0.32f, SkinProceduralNew = 0.12f;
        public const float HairOld = 0.30f, HairNew = 0.12f;
        public const float BrowOld = 0.10f, BrowNew = 0.05f;
        public const float ClothMapScaleNew = 0.5f;

        public static float Skin(bool matte) => matte ? SkinNew : SkinOld;
        public static float SkinProcedural(bool matte) => matte ? SkinProceduralNew : SkinProceduralOld;
        public static float Hair(bool matte) => matte ? HairNew : HairOld;
        public static float Brow(bool matte) => matte ? BrowNew : BrowOld;
        public static float ClothMapScale(bool matte) => matte ? ClothMapScaleNew : 1f;

        // The name a cached material is filed under: the switch's state is part of it, so turning the switch over mid-run builds the other material instead of reusing a stale one.
        public static string Key(string key, bool matte) => matte ? key + "|matte" : key;
    }
}
