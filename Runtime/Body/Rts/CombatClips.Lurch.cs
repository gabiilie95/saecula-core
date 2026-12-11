using System.Collections.Generic;
using UnityEngine;

namespace Ancient.Rts
{
    // The lurch of the packs' guarded steps (job l2h, 2026-11-13; applied by Rts/HumanoidBody.CombatLurch.cs). A shuffle behind a shield does not travel evenly: the body is pushed forward over one
    // foot, all but stops while the other is brought up, and goes again. The packs' clips step in place, so the game carries the body at one pace and the foot it stands on slides by the difference:
    // 0.17 to 0.29 m for each metre behind the leader's guard, the same at 1 m/s as at 2 (the section swordside measured it; lowering his pace alone changed nothing). Each row is the body's place
    // against an even travel at 32 points of the loop (x to the right, z ahead, metres at body scale 1), measured off the planted feet by Editor/CombatClipReport.cs (the `CCRL` lines;
    // tools/lurch-tables.py prints the rows): the body is put that far off its unit while the loop plays, which is the travel the clip was made with. A loop without a row is carried evenly, as before.
    public static partial class CombatClips
    {
        public static bool LurchOn = true;              // (for the before and after of the smoke sections: off, every loop is carried evenly again)
        public const int LurchPoints = 32;

        static readonly Dictionary<string, float[]> LurchTable = new Dictionary<string, float[]>
        {
            ["SwordSide_Walk1"] = new[] { 0.009f, 0.005f, 0.011f, 0.007f, 0.012f, 0.007f, 0.013f, 0.007f, 0.012f, 0.006f, 0.011f, 0.004f, 0.008f, 0.003f, 0.003f, 0.000f, 0.003f, -0.002f, 0.005f, -0.002f, 0.007f, -0.002f, 0.005f, -0.001f, -0.001f, 0.005f, -0.006f, 0.011f, -0.009f, 0.015f, -0.011f, 0.015f, -0.011f, 0.013f, -0.011f, 0.009f, -0.011f, 0.005f, -0.012f, 0.000f, -0.012f, -0.007f, -0.011f, -0.013f, -0.009f, -0.016f, -0.007f, -0.016f, -0.005f, -0.016f, -0.003f, -0.014f, -0.002f, -0.016f, -0.001f, -0.012f, 0.002f, -0.004f, 0.006f, 0.003f, 0.007f, 0.004f, 0.008f, 0.005f },          // pace 1.498 m/s, heading 1.0, at most 3 cm
            ["SwordSide_Strafe1"] = new[] { 0.010f, -0.019f, 0.012f, -0.024f, 0.016f, -0.032f, 0.028f, -0.033f, 0.036f, -0.035f, 0.045f, -0.038f, 0.045f, -0.036f, 0.043f, -0.033f, 0.039f, -0.031f, 0.034f, -0.030f, 0.026f, -0.030f, 0.016f, -0.030f, 0.007f, -0.030f, 0.001f, -0.027f, -0.004f, -0.021f, -0.012f, -0.013f, -0.020f, -0.002f, -0.014f, 0.010f, -0.025f, 0.020f, -0.029f, 0.025f, -0.029f, 0.032f, -0.036f, 0.039f, -0.040f, 0.044f, -0.037f, 0.046f, -0.032f, 0.047f, -0.026f, 0.048f, -0.022f, 0.046f, -0.018f, 0.041f, -0.011f, 0.033f, -0.004f, 0.024f, -0.003f, 0.012f, 0.004f, -0.005f },          // pace 1.246 m/s, heading 90.4, at most 8 cm
            ["SwordSide_Walk2"] = new[] { 0.038f, -0.014f, 0.036f, -0.010f, 0.032f, -0.006f, 0.027f, -0.003f, 0.021f, 0.003f, 0.015f, 0.007f, 0.008f, 0.009f, -0.002f, 0.011f, -0.013f, 0.022f, -0.023f, 0.033f, -0.031f, 0.038f, -0.038f, 0.038f, -0.042f, 0.034f, -0.044f, 0.030f, -0.040f, 0.026f, -0.034f, 0.022f, -0.030f, 0.017f, -0.027f, 0.012f, -0.026f, 0.008f, -0.024f, 0.003f, -0.018f, -0.004f, -0.012f, -0.010f, -0.004f, -0.011f, 0.003f, -0.019f, 0.009f, -0.022f, 0.017f, -0.029f, 0.025f, -0.035f, 0.031f, -0.037f, 0.035f, -0.035f, 0.037f, -0.031f, 0.037f, -0.026f, 0.038f, -0.021f },          // pace 1.147 m/s, heading -179.7, at most 9 cm
            ["SwordSide_Strafe2"] = new[] { 0.010f, 0.020f, 0.007f, 0.031f, 0.006f, 0.040f, 0.002f, 0.047f, -0.001f, 0.053f, -0.001f, 0.055f, -0.003f, 0.053f, -0.004f, 0.052f, -0.007f, 0.049f, -0.011f, 0.044f, -0.016f, 0.039f, -0.021f, 0.034f, -0.023f, 0.027f, -0.021f, 0.019f, -0.016f, 0.009f, -0.011f, -0.001f, -0.009f, -0.012f, -0.009f, -0.023f, -0.007f, -0.031f, -0.003f, -0.040f, 0.001f, -0.047f, 0.005f, -0.051f, 0.011f, -0.053f, 0.014f, -0.053f, 0.018f, -0.052f, 0.020f, -0.050f, 0.021f, -0.046f, 0.019f, -0.041f, 0.014f, -0.034f, 0.008f, -0.025f, 0.003f, -0.013f, 0.005f, 0.001f },          // pace 1.086 m/s, heading -89.7, at most 7 cm
            // (the leader's two-handed style, Rts/CombatClips.TwoHand.cs; the soldiers' axe and falx stances play four of these loops too and are carried evenly, as before: `LocoSet.lurch`)
            ["GSword_Walk1"] = new[] { 0.039f, -0.007f, 0.041f, -0.014f, 0.041f, -0.020f, 0.040f, -0.027f, 0.038f, -0.034f, 0.031f, -0.037f, 0.022f, -0.035f, 0.015f, -0.033f, 0.007f, -0.014f, -0.003f, 0.005f, -0.012f, 0.024f, -0.019f, 0.038f, -0.024f, 0.045f, -0.025f, 0.048f, -0.027f, 0.048f, -0.029f, 0.045f, -0.033f, 0.040f, -0.035f, 0.032f, -0.032f, 0.021f, -0.031f, 0.011f, -0.031f, -0.001f, -0.028f, -0.012f, -0.022f, -0.020f, -0.017f, -0.023f, -0.011f, -0.023f, -0.009f, -0.014f, 0.001f, -0.014f, 0.009f, -0.011f, 0.018f, -0.007f, 0.024f, -0.005f, 0.029f, -0.003f, 0.034f, -0.003f },          // pace 1.113 m/s, heading -0.5, at most 9 cm
            ["GSword_Strafe2"] = new[] { 0.013f, 0.004f, 0.019f, -0.005f, 0.023f, -0.012f, 0.028f, -0.015f, 0.033f, -0.017f, 0.033f, -0.019f, 0.030f, -0.022f, 0.025f, -0.026f, 0.018f, -0.030f, 0.011f, -0.032f, 0.002f, -0.033f, -0.007f, -0.032f, -0.015f, -0.032f, -0.022f, -0.032f, -0.024f, -0.029f, -0.023f, -0.023f, -0.012f, -0.016f, -0.003f, -0.006f, -0.004f, -0.007f, -0.003f, 0.002f, -0.002f, 0.014f, -0.002f, 0.023f, -0.004f, 0.029f, -0.007f, 0.034f, -0.009f, 0.037f, -0.012f, 0.039f, -0.015f, 0.040f, -0.018f, 0.040f, -0.021f, 0.041f, -0.020f, 0.038f, -0.010f, 0.027f, -0.003f, 0.018f },          // pace 1.364 m/s, heading 90.4, at most 5 cm
            ["GSword_Walk2"] = new[] { 0.029f, 0.004f, 0.027f, 0.006f, 0.024f, 0.008f, 0.021f, 0.009f, 0.017f, 0.008f, 0.011f, 0.003f, 0.007f, 0.002f, -0.002f, -0.002f, -0.012f, -0.001f, -0.018f, -0.004f, -0.022f, -0.003f, -0.024f, -0.001f, -0.025f, 0.003f, -0.027f, 0.008f, -0.027f, 0.013f, -0.027f, 0.019f, -0.026f, 0.021f, -0.025f, 0.021f, -0.024f, 0.021f, -0.021f, 0.018f, -0.015f, 0.012f, -0.007f, 0.003f, 0.000f, -0.009f, 0.005f, -0.017f, 0.009f, -0.012f, 0.014f, -0.020f, 0.017f, -0.029f, 0.021f, -0.029f, 0.022f, -0.021f, 0.024f, -0.015f, 0.025f, -0.010f, 0.029f, -0.005f },          // pace 1.002 m/s, heading -179.2, at most 6 cm
            ["GSword_Strafe1"] = new[] { 0.001f, 0.005f, -0.013f, 0.010f, -0.024f, 0.015f, -0.021f, 0.021f, -0.024f, 0.028f, -0.026f, 0.034f, -0.022f, 0.039f, -0.016f, 0.041f, -0.010f, 0.042f, -0.005f, 0.042f, 0.000f, 0.040f, 0.003f, 0.036f, 0.006f, 0.032f, 0.008f, 0.025f, 0.007f, 0.018f, 0.006f, 0.012f, 0.004f, 0.006f, 0.003f, -0.005f, -0.003f, -0.019f, -0.003f, -0.027f, -0.001f, -0.034f, 0.003f, -0.039f, 0.005f, -0.041f, 0.009f, -0.039f, 0.012f, -0.040f, 0.016f, -0.040f, 0.019f, -0.038f, 0.020f, -0.036f, 0.017f, -0.031f, 0.013f, -0.027f, 0.007f, -0.023f, 0.009f, -0.007f },          // pace 1.219 m/s, heading -89.7, at most 5 cm
            ["Axe_WalkFwd"] = new[] { 0.044f, -0.012f, 0.043f, -0.024f, 0.040f, -0.033f, 0.034f, -0.042f, 0.028f, -0.048f, 0.021f, -0.049f, 0.013f, -0.044f, 0.004f, -0.031f, -0.006f, -0.012f, -0.015f, -0.004f, -0.024f, 0.014f, -0.032f, 0.028f, -0.037f, 0.036f, -0.039f, 0.036f, -0.038f, 0.033f, -0.038f, 0.029f, -0.040f, 0.026f, -0.039f, 0.018f, -0.037f, 0.010f, -0.034f, 0.005f, -0.030f, 0.002f, -0.025f, -0.001f, -0.021f, -0.004f, -0.013f, 0.001f, -0.003f, 0.010f, 0.017f, 0.008f, 0.026f, 0.015f, 0.032f, 0.016f, 0.038f, 0.013f, 0.042f, 0.008f, 0.044f, 0.002f, 0.045f, -0.004f },          // pace 1.050 m/s, heading 1.0, at most 10 cm
            ["Axe_WalkRight"] = new[] { 0.005f, -0.046f, -0.002f, -0.042f, -0.011f, -0.039f, -0.019f, -0.034f, -0.022f, -0.026f, -0.020f, -0.017f, -0.007f, -0.008f, 0.014f, 0.000f, 0.027f, 0.005f, 0.034f, 0.013f, 0.044f, 0.019f, 0.040f, 0.027f, 0.034f, 0.030f, 0.027f, 0.033f, 0.022f, 0.033f, 0.013f, 0.034f, 0.001f, 0.033f, -0.011f, 0.033f, -0.022f, 0.032f, -0.031f, 0.031f, -0.031f, 0.028f, -0.028f, 0.024f, -0.025f, 0.017f, -0.022f, 0.008f, -0.019f, -0.002f, -0.015f, -0.012f, -0.005f, -0.020f, -0.004f, -0.013f, 0.003f, -0.023f, 0.011f, -0.033f, 0.013f, -0.040f, 0.010f, -0.045f },          // pace 1.114 m/s, heading 89.1, at most 8 cm
            ["Axe_WalkBack"] = new[] { 0.045f, -0.040f, 0.040f, -0.029f, 0.033f, -0.019f, 0.026f, -0.011f, 0.019f, -0.003f, 0.009f, 0.003f, -0.001f, 0.002f, -0.004f, -0.002f, -0.003f, -0.003f, -0.001f, 0.002f, -0.011f, 0.007f, -0.019f, 0.011f, -0.026f, 0.017f, -0.033f, 0.021f, -0.029f, 0.029f, -0.027f, 0.033f, -0.026f, 0.036f, -0.029f, 0.036f, -0.032f, 0.034f, -0.036f, 0.038f, -0.030f, 0.035f, -0.023f, 0.028f, -0.019f, 0.022f, -0.012f, 0.014f, -0.002f, -0.008f, 0.008f, -0.022f, 0.011f, -0.025f, 0.018f, -0.031f, 0.028f, -0.038f, 0.037f, -0.044f, 0.043f, -0.047f, 0.046f, -0.046f },          // pace 0.951 m/s, heading 178.1, at most 11 cm
            ["Axe_WalkLeft"] = new[] { -0.033f, -0.033f, -0.019f, -0.035f, -0.009f, -0.035f, -0.007f, -0.034f, -0.006f, -0.033f, -0.008f, -0.028f, -0.010f, -0.022f, -0.011f, -0.014f, -0.011f, -0.008f, -0.010f, -0.006f, -0.012f, 0.002f, -0.014f, 0.011f, -0.016f, 0.018f, -0.017f, 0.026f, -0.015f, 0.031f, -0.009f, 0.034f, -0.002f, 0.036f, 0.006f, 0.037f, 0.012f, 0.037f, 0.018f, 0.035f, 0.023f, 0.034f, 0.025f, 0.029f, 0.024f, 0.023f, 0.025f, 0.016f, 0.027f, 0.008f, 0.027f, 0.001f, 0.028f, -0.007f, 0.021f, -0.016f, 0.012f, -0.022f, 0.001f, -0.026f, -0.013f, -0.029f, -0.029f, -0.031f },          // pace 0.999 m/s, heading -90.4, at most 9 cm
        };

        // The loop's row, or null (asked once for each loop when a body is given a set).
        public static float[] Lurch(string clip) => LurchOn && clip != null && LurchTable.TryGetValue(clip, out var t) && t.Length == LurchPoints * 2 ? t : null;

        public static float LurchAcross = 1f;           // how much of the lurch across the way the loop travels is given back (1: all of it; the part along the way always is)

        // The body's place at `u` (0..1) of the loop that travels `heading` degrees to the right of ahead.
        public static Vector2 LurchAt(float[] t, float u, float heading)
        {
            Vector2 v = LurchAt(t, u);
            if (LurchAcross == 1f) return v;
            float h = heading * Mathf.Deg2Rad; Vector2 way = new Vector2(Mathf.Sin(h), Mathf.Cos(h));
            float along = Vector2.Dot(v, way);
            return way * along + (v - way * along) * LurchAcross;
        }

        public static Vector2 LurchAt(float[] t, float u)
        {
            float f = Mathf.Repeat(u, 1f) * LurchPoints;
            int a = (int)f; if (a >= LurchPoints) a = 0;
            int b = a + 1 == LurchPoints ? 0 : a + 1;
            float k = f - a;
            return new Vector2(t[a * 2] + (t[b * 2] - t[a * 2]) * k, t[a * 2 + 1] + (t[b * 2 + 1] - t[a * 2 + 1]) * k);
        }
    }
}
