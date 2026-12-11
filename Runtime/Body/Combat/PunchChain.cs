using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // The sheathed leader's punches as a boxer throws them (owner, 2026-11-20: "fix punching animations"). PURE: which fist, how far out it is at a moment, where it goes (tools/purelogic, area `punchchain`).
    // The first punch of a run is the lead jab (left), the next the rear cross (right), and so on; a pause longer than ChainGap starts again with the jab. The fist is out at its full reach exactly at the
    // contact (the host's timer: LeaderPunch.Anticipation), comes back over ReturnSeconds, and the guard (fists up at the chin, the elbows in: HumanoidBody.FistGuard) stays up for GuardHold after.
    // The slots for a future capture: clips named PunchJab and PunchCross, when present, are played instead of the code layer (BodyVisuals.Punch).
    public static class PunchChain
    {
        public const string JabClip = "PunchJab", CrossClip = "PunchCross";          // (the slots for a filmed take)
        public const string UalJab = "Punch_Jab", UalCross = "Punch_Cross";          // (the library's own: Quaternius UAL, AnimationLibrary_Unity_Standard)
        public static bool UseLibrary = Switches.Raw("ANCIENT_PUNCH_CLIPS") != "0";          // 0: the procedural fist layer alone (the first version)
        public static float ChainGap = 1.1f;              // seconds after a punch's end within which the next click is the other hand
        public static float ReturnSeconds = 0.20f;        // the fist from full reach back to the guard
        public static float GuardHold = 0.7f;             // the guard stays up this long after the recovery
        // The fists' middles in the body's frame at scale 1 (x right, y up, z forward): at full reach, level with the shoulder, the arm all but straight (the solver stops it at the arm's length).
        public static readonly Vector3 JabAt = new Vector3(-0.13f, 1.46f, 0.78f), CrossAt = new Vector3(0.09f, 1.44f, 0.80f);

        public static int HandOf(int count) => (count & 1) == 0 ? 0 : 1;          // 0: left jab, 1: right cross
        public static int NextCount(int count, float sinceEnd) => sinceEnd > ChainGap ? 0 : count + 1;

        // How far the punching fist is from its guard towards full reach, 0 to 1, `t` seconds after the click for a punch whose contact is at `a` and recovery `r`: out fast (ease-out) to be at 1 AT the contact, back over ReturnSeconds.
        public static float Reach(float t, float a, float r)
        {
            a = Mathf.Max(0.02f, a);
            if (t <= 0f) return 0f;
            if (t < a) { float u = t / a; return 1f - (1f - u) * (1f - u); }
            float back = Mathf.Min(Mathf.Max(0.05f, r), ReturnSeconds);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - a) / back));
        }

        public static float GuardUntil(float clickAt, float a, float r) => clickAt + a + r + GuardHold;
    }
}
