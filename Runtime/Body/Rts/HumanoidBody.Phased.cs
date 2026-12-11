using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // Two things the leader's blows ask of a body (docs/MELEE_FEEL.md):
    //  * a blow played in PHASES: the clip's raise and strike run to the contact over the move's anticipation (slow to start, quick into the contact), and its follow-through over the
    //    recovery (quick away from the contact, settling). One constant speed (Play) cannot show a short, sharp anticipation and a long, heavy recovery from one clip.
    //  * a LOCAL clock: the body's own time runs at LocalTime of the world's, so the two fighters of a blow can be held still (0) or played slowly (0.35) for a moment while the rest of the
    //    world goes on. It is the animation of the body alone (nothing of the simulation, the snapshots, or Time.timeScale).
    public partial class HumanoidBody
    {
        public static float PhasedFadeIn = Ancient.Combat.ResponseTable.BlowIn, PhasedCross = Ancient.Combat.ResponseTable.BlowCross;          // a blow's layer comes in and takes over from the last quickly: its anticipation is short

        // The body's own clock, as a share of the world's (1 is normal, 0 is held still). Set by Combat/ImpactFreeze.cs; always 1 outside a fight the leader is in.
        public float LocalTime { get; private set; } = 1f;

        public void SetLocalTime(float scale)
        {
            scale = Mathf.Clamp(scale, 0f, 1.5f);          // (above 1 only for the catch-up after an impact hold: Combat/ImpactFreeze.cs)
            if (Mathf.Approximately(scale, LocalTime)) return;
            LocalTime = scale;
            if (graph.IsValid()) layers.SetSpeed(scale);                      // the loops of the legs and the clips of the actions, all of them, run at this share of their speed
        }

        // Plays `clipName` from `from` through `contact` to `to` (fractions of the clip): `anticipation` seconds from `from` to the contact (`easeIn` above 1 starts slowly and arrives quickly),
        // `recovery` seconds from the contact to `to` (`easeOut` above 1 leaves the contact quickly and settles). The contact is at `anticipation` seconds exactly (on this body's clock).
        public bool PlayPhased(string clipName, float from, float contact, float to, float anticipation, float recovery, float easeIn, float easeOut, bool rightArmOnly = false)
        {
            phasedNoBody = MovingBlowNoBody();
            if (!Play(clipName, Mathf.Max(0.05f, anticipation + recovery), false, from, to, rightArmOnly)) { phasedNoBody = false; return false; }
            bool inFull = fullCh.index.TryGetValue(clipName, out int fi);
            var ch = inFull && fullCh.Active && fullCh.current >= 0 && fullCh.current / 2 == fi ? fullCh : upperCh;          // (the layer Play put it in: a clip the own jab's can be in both)
            var clip = Clip(clipName);
            ch.phased = true; ch.pHold = false; ch.pT = 0f; ch.pA = Mathf.Max(0.01f, anticipation); ch.pR = Mathf.Max(0.01f, recovery);
            ch.pLen = clip.length;
            ch.pFrom = Mathf.Clamp01(from) * clip.length; ch.pContact = Mathf.Clamp(contact, from, to) * clip.length; ch.pTo = Mathf.Clamp01(to) * clip.length;
            ch.pEaseIn = Mathf.Max(0.2f, easeIn); ch.pEaseOut = Mathf.Max(0.2f, easeOut);
            ch.slots[ch.current].SetSpeed(0);                                // the time is set by TickPhased, a frame at a time
            return true;
        }

        // Where in the clip (seconds) a phased action is now.
        static float PhasedTime(Channel ch)
        {
            float t = ch.pT;
            if (t < ch.pA) return Mathf.Lerp(ch.pFrom, ch.pContact, Mathf.Pow(Mathf.Clamp01(t / ch.pA), ch.pEaseIn));
            float v = Mathf.Clamp01((t - ch.pA) / ch.pR);
            return Mathf.Lerp(ch.pContact, ch.pTo, 1f - Mathf.Pow(1f - v, ch.pEaseOut));
        }

        // Every frame the phased channel is ticked (dt is already this body's own).
        static void TickPhased(Channel ch, AnimationClipPlayable p, float dt)
        {
            if (!ch.pHold) ch.pT += dt;
            p.SetTime(PhasedTime(ch));
        }

        // The phased blow playing now held still where it is (the raise stopped at the top while the click is still down), or let go on to its contact. Nothing when none plays.
        public void HoldPhased(bool on)
        {
            var ch = upperCh != null && upperCh.Active && upperCh.phased ? upperCh : fullCh != null && fullCh.Active && fullCh.phased ? fullCh : null;
            if (ch != null) ch.pHold = on;
        }

        // Where in its clip (0..1) the phased action is now; -1 when none plays (for the picture runs, which measure where the blade is against the clip).
        public float PhasedClipFraction
        {
            get
            {
                var ch = upperCh != null && upperCh.Active && upperCh.phased ? upperCh : fullCh != null && fullCh.Active && fullCh.phased ? fullCh : null;
                return ch == null ? -1f : PhasedTime(ch) / Mathf.Max(0.01f, ch.pLen);
            }
        }

        // Seconds into a phased action, and its contact moment (for tests and the lab); -1 when the channel plays no phased action.
        public float PhasedElapsed => upperCh != null && upperCh.Active && upperCh.phased ? upperCh.pT : fullCh != null && fullCh.Active && fullCh.phased ? fullCh.pT : -1f;
    }
}
