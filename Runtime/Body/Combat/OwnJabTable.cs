using UnityEngine;

namespace Ancient.Combat
{
    // The numbers of the owner's own jab (Assets/ThirdParty/OwnMocap, Combat/OwnJab.cs): where the three clips are cut from his take, and how the jab is played to a light blow's times. PURE: sums, no engine
    // (tools/purelogic, area `ownjab`). The take is 30 fps; the fifth jab peaks (the hand furthest ahead of the hips) at 13.27 s. The blow's contact is the HOST's timer and does not move: the clip is
    // played so that its peak lands exactly on the contact, the raise to it (RaiseSeconds of the clip) squeezed into the tell and the tail out of it played at up to MaxRecoverySpeed over the recovery.
    public static class OwnJabTable
    {
        public const string GuardClip = "OwnGuard", JabClip = "OwnJab", Jab4Clip = "OwnJab4";
        public const float GuardFrom = 2.7f, GuardTo = 4.7f;          // seconds of the take: a clean guard (looped)
        public const float JabFrom = 12.85f, JabTo = 13.95f;           // the fifth jab, guard to guard
        public const float Jab4From = 10.85f, Jab4To = 11.95f;         // the fourth, a spare
        public const float PeakAt = 13.27f;                            // the fifth jab's greatest reach, seconds of the take

        public const float PeakLocal = PeakAt - JabFrom;               // 0.42 s into the clip
        public const float RaiseSeconds = AttackTable.JabRaiseSeconds;                       // how much of the jab's way out is played before the contact (the hand goes out in 0.27 to 0.43 s)
        public const float MaxRecoverySpeed = AttackTable.JabMaxRecoverySpeed;                    // the tail is played at most this many times its own speed
        public const float LightThrustRecoveryMult = AttackTable.JabLightThrustRecoveryMult;            // the gap before the next light blow: the gladius' light thrust (the owner's jab and the Roman thrust alike) recovers this much slower (owner, 2026-11-20: 'spammy'); the tell is unchanged
        public const float TellMax = AttackTable.JabTellMax;                            // MeleeFeel.LightAnticipationMax: the tell never longer

        public const float PlayRate = AttackTable.JabPlayRate;                            // methodical: the raise is played at this share of the captured speed (owner 2026-11-21: 'jabs look the same, slow it down a bit')
        public const float LungeShare = 0.5f;                          // the procedural step into the jab, against a light blow's

        // The blade is turned along the thrust (Combat/OwnJabAim.cs): the captured wrist points the carried sword across the body (the owner held no sword), so after the clip the hand is turned until the blade
        // lies along the body's forward, a little down. Weight 0..1 at `t` seconds from the click: in over the tell, full at the contact and for AimHold after it, out over AimFade (within the recovery).
        public const float AimPitch = 8f, AimHold = 0.10f, AimFade = 0.35f;
        public static float AimWeight(float t, float tell, float recovery)
        {
            if (t < 0f) return 0f;
            if (t < tell) { float x = Mathf.Clamp01(t / Mathf.Max(0.01f, tell)); return x * x * (3f - 2f * x); }
            float into = t - tell - AimHold;
            if (into <= 0f) return 1f;
            float fade = Mathf.Clamp(Mathf.Max(0.05f, recovery - AimHold), 0.05f, AimFade);
            float y = Mathf.Clamp01(into / fade);
            return 1f - y * y * (3f - 2f * y);
        }

        // The jab's tell at a tempo factor: today's squeeze (the base move's, 0 here) at 1, the raise at PlayRate of its own speed once the tempo is methodical.
        public static float TellAt(float pace) => pace <= 1.001f ? 0f : MethodicalTell;

        // The own jab's own pace at Methodical (owner 2026-11-21: "in between, about 0.8 s"): 0.3 s to the contact and 0.5 s out of it; the other blows keep the tempo's 1.35. Brisk is unchanged.
        public const float MethodicalTell = AttackTable.JabMethodicalTell, MethodicalRecovery = AttackTable.JabMethodicalRecovery;

        // The window of the jab in a clip `len` seconds long for a recovery of `recovery` seconds: (from, contact, to) as fractions of the clip, as Combat/BodyVisuals.BlowWindow gives them.
        public static Vector3 Window(float len, float recovery)
        {
            len = Mathf.Max(0.1f, len);
            float tail = Mathf.Max(0f, len - PeakLocal);
            float played = Mathf.Min(tail, Mathf.Max(0.05f, recovery) * MaxRecoverySpeed);
            return new Vector3(Mathf.Max(0f, PeakLocal - RaiseSeconds) / len, PeakLocal / len, (PeakLocal + played) / len);
        }

        // How many times its own speed the raise is played for a tell of `a` seconds, and the tail for a recovery of `r` seconds.
        public static float RaiseSpeed(float a) => Mathf.Min(PeakLocal, RaiseSeconds) / Mathf.Max(0.01f, a);
        public static float RecoverySpeed(float len, float r) { var w = Window(len, r); return (w.z - w.y) * len / Mathf.Max(0.01f, r); }

        // Where in the clip (seconds) the blow is `t` seconds after the click, for the phased play of HumanoidBody.PlayPhased: the same curve (`easeIn`, `easeOut`).
        public static float ClipSecondsAt(float t, float a, float r, float len, float easeIn, float easeOut)
        {
            var w = Window(len, r);
            float from = w.x * len, contact = w.y * len, to = w.z * len;
            if (t < a) return Mathf.Lerp(from, contact, Mathf.Pow(Mathf.Clamp01(t / Mathf.Max(0.01f, a)), Mathf.Max(0.2f, easeIn)));
            float v = Mathf.Clamp01((t - a) / Mathf.Max(0.01f, r));
            return Mathf.Lerp(contact, to, 1f - Mathf.Pow(1f - v, Mathf.Max(0.2f, easeOut)));
        }
    }
}
