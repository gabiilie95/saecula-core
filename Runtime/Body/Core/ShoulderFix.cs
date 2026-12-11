using System;

using Saecula.Core.Settings;
namespace Ancient.Core
{
    // The clothing shoulders (docs/plans/clothing-shoulders-findings.md). No engine in this file: the pure-logic area `shoulderfix` runs it.
    //
    // HumanoidBody drew the body, its hair and its beard on `SkinQuality.Bone2` (a CPU-skinning saving of 0.7 to 1.8 ms: PERF_PASS3). Everything worn over it is skinned on every weight it was fitted
    // to: the garments (`HumanoidFit.CreateRenderer`: Bone4), the baked packs (SkinQuality.Auto: the Ultra tier's `skinWeights` is 255) and the checker's `EquipClearance.WorldVertices` (all four weights; whether `BakeMesh` honours a renderer's quality is not documented, so the old clearance numbers may or may not have seen the two-bone body). A shoulder vertex of the Superhero body carries three or four influences (clavicle, upper arm, spine_03, neck), so with the arm
    // raised the body's shoulder was a two-bone blend and the cloth's a four-bone one: skin through the seam, a tunic standing off the arm or sunk into it, plates and tunic parting "where the arms drop"
    // (clothes-layer-1-findings, section 3). ANCIENT_SHOULDER_FIX draws the body, its hair and its beard on four bones as the clothes are. With GPU skinning on (feature/gpu-skinning-on) the extra weights are nearly free.
    public static class ShoulderFix
    {
        public static bool On = Switches.Bool("ANCIENT_SHOULDER_FIX", true, false);

        // How many bone weights a body is drawn with: all four with the fix, two as before. The garments and the checker use four.
        public static int BodyBones(bool fix) => fix ? 4 : 2;
        public const int ClothBones = 4;

        // True when the body is skinned on fewer weights than the cloth over it: the state that parted them.
        public static bool Mismatch(int bodyBones, int clothBones) => bodyBones < clothBones;

        // What Unity does to a vertex drawn on fewer weights than it has: keeps the largest ones and renormalises. The pure picture of the error (the checks use it): the share of a four-weight vertex's pull
        // that is lost when only `bones` are kept, 0 for a vertex with no more than `bones` influences.
        public static float LostShare(float[] weights, int bones)
        {
            var w = (float[])weights.Clone();
            Array.Sort(w); Array.Reverse(w);
            float total = 0f, kept = 0f;
            for (int i = 0; i < w.Length; i++) { total += w[i]; if (i < bones) kept += w[i]; }
            return total <= 0f ? 0f : 1f - kept / total;
        }
    }
}
