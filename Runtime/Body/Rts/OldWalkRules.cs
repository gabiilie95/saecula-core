using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // How far an old townsperson is bent while he walks (ANCIENT_OLD_WALK; docs/plans/npc-lean-old-walk.md, the audit's finding T2), with no engine in it. Standing, the old are in the Village Life stooped
    // idle (Rts/TownsfolkHabits.cs: the hips pitched about 26 degrees and the chest bent on, measured from the clip's curves); walking they had the plain walk with only the bearing's own 5 to 10 degrees
    // (HumanoidBody.Folk), which read as upright beside it. Here the walk's bend is a share (WalkShare) of a standing reference: StandRefDeg for a man the clip stoops, a little more or less by his own
    // stoop; it holds up to a brisk walk and fades out toward a run. A man no clip stoops (the pack not in the project) keeps his own stoop walking, as before, and only gains the fade in place of the cut.
    public static class OldWalkRules
    {
        public static bool On = Switches.Bool("ANCIENT_OLD_WALK", true, false);

        public static float StandRefDeg = 28f;                 // degrees on the spine and chest that stand for the stooped idle's bend (the hips cannot be pitched under walking legs)
        public static float WalkShare = 0.7f;                  // of the standing reference, at a walk
        public static float WalkFull = 1.9f, RunAt = 3.0f;     // m/s of cadence: the whole share up to the villagers' fastest walk (VillagerWalkRules.WalkTop), none from here
        public static float Ease = 0.3f;                       // seconds: the bend follows a change of pace
        public const float OldCut = 2.2f;                      // m/s: where the bearing was cut for everybody (HumanoidBody.Folk), and still is with the switch off

        // The standing reference for a man whose own stoop is `stoop` degrees (old: 5 to 10).
        public static float StandRef(float stoop, bool clipStands) => clipStands ? StandRefDeg * Mathf.Lerp(0.85f, 1.15f, Mathf.InverseLerp(5f, 10f, stoop)) : stoop;

        // 1 up to a brisk walk, 0 from a run.
        public static float RunFade(float cadence) => 1f - Mathf.Clamp01(Mathf.InverseLerp(WalkFull, RunAt, cadence));

        // The share of the standing reference at a pace (standing itself is the clip's, or the bearing's own: 1).
        public static float Share(float cadence, bool clipStands) => (clipStands ? WalkShare : 1f) * RunFade(cadence);

        // Degrees of bend on the move.
        public static float Bend(float stoop, bool clipStands, float cadence) => stoop <= 0f ? 0f : StandRef(stoop, clipStands) * Share(cadence, clipStands);
    }
}
