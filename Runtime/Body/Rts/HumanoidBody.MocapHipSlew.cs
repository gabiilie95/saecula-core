using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The hips' whip in a turn-about (leader animation pass, docs/plans/leader-anim-audit.md; measured by the shot set `leaderaudit`, 2026-12-07).
    // HumanoidBody.MocapIk turns the thighs' line to the way he goes (ApplyMocapIkHips) and followed its goal within a frame (a 4 ms ease). The goal itself jumps when the way he goes swings past the
    // limit or the `backward` flag changes (the travel is then read turned by 180 degrees): jogging forward and then back, the hips fell 84 degrees behind the body over six frames and came round
    // 99.5 degrees in ONE frame (both thighs 62); setting off backwards, 59 degrees in a frame. Now the turn that is put on may change by at most HipSlewRate degrees a second: the same whip takes
    // a quarter of a second. The capture's own hip twist changes by one to three degrees a frame and is not held back by it.
    // Off with ANCIENT_MOCAP_HIP_SLEW=0: the turn follows its goal at once, as before.
    public partial class HumanoidBody
    {
        public static bool HipSlewOn = Switches.Bool("ANCIENT_MOCAP_HIP_SLEW", true, false);          // on in play, off in a batch run unless 1 (the sections that measure the hips against the travel were tuned on the old follow)
        public static float HipSlewRate = 420f;          // degrees a second (7 a frame at 60)

        float MiHipSlew(float was, float want, float dt) => HipSlewOn ? Mathf.MoveTowards(was, want, HipSlewRate * Mathf.Max(0f, dt)) : want;
    }
}
