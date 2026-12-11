using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The jog of the fighting stance, upright (owner 2026-11-23, "the leader's attacks still look wrong"; docs/plans/anim-diagnosis-2026-11-23.md, cause A). The pack's `IP_strafe_jog_*` ring is a low shield-up
    // rush: in the clip itself the trunk is pitched 42 to 48 degrees at 1.66 m/s, and we played it up to 4.2 m/s, so a man jogging in Combat (which every blow given or taken holds for 4 s) ran folded in two.
    // The pack's plain `IP_jog_*` ring is the same eight ways with the trunk at 21 to 24 degrees. With ANCIENT_COMBAT_JOG_UPRIGHT (default on) the combat set's jogs are that ring, and the set gives way to the
    // stance's own run at 1.25 times the ring's forward pace instead of 4.2 m/s (a loop played more than a quarter over its own pace is a slide, not a jog).
    // Off with ANCIENT_COMBAT_JOG_UPRIGHT=0 (the strafe jogs as they were). Cost: nothing; the same eight loops are mixer inputs, only their names and numbers differ.
    public static partial class YummyPack
    {
        public static bool UprightOn = Switches.Bool("ANCIENT_COMBAT_JOG_UPRIGHT", true, true);
        const string UJ = "IP_jog_";
        // Measured on the game's figure (smoke section yummymeasure, the YUMMY lines; trunk tilt over the clip: forward 22-24, sideways 17-20, backward 3-7 degrees, against the strafe jogs' 34-48): heading, pace m/s at scale 1, where the left heel comes down.
        static readonly float[] UHeading = { 0f, 45f, 90f, 134f, 180f, -135f, -90f, -46f };
        static readonly float[] UPace = { 2.26f, 2.24f, 1.61f, 2.28f, 2.28f, 2.28f, 1.60f, 2.26f };
        static readonly float[] UDown = { 0.75f, 0.75f, 0.32f, 0.04f, 0.04f, 0.04f, 0.45f, 0.75f };
        public static float UprightMaxSpeed => 1.25f * UPace[0];
        static CombatClips.Dir[] UprightRing() => Ring(UJ, "", UHeading, UPace, UDown);
        public static string[] UprightJogNames() { var l = new System.Collections.Generic.List<string>(); foreach (var d in UprightRing()) l.Add(d.name); return l.ToArray(); }
    }
}
