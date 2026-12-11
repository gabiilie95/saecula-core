using UnityEngine;

namespace Ancient.Rts
{
    // The UAL2 clips on the body (Rts/Ual2Clips.cs). Work by hand with a clip of the library (a farm's sowing and watering, fishing) is a whole-body action held on its last frame between two plays: the clips
    // end as they start, so the next one cross-fades from a pose that is already theirs and the body never drops to the standing pose between them. It lets go when the plays stop coming (the
    // work ended) or the body walks off, and only ever lets go of its own clip (a hit or a death that took the layer over is not cut short).
    public partial class HumanoidBody
    {
        string ual2Clip;                                         // the clip being held, null when none
        float ual2Until;

        // Plays `clipName` over `seconds` as work by hand; the next play is expected within `linger` seconds of this one ending, or the work is taken to have stopped.
        public bool PlayWorkClip(string clipName, float seconds, float linger = 0.5f)
        {
            if (mounted || !(Ual2Clips.Has(clipName) || EverydayClips.Has(clipName))) return false;          // (or a stroke of the farming pack: Rts/EverydayClips.cs)
            if (!Play(clipName, seconds, true)) return false;
            ual2Clip = clipName;
            ual2Until = Time.time + seconds + linger;
            return true;
        }

        public bool Ual2Working => ual2Clip != null;
        public bool IsMounted => mounted;

        // The clips of a drawn bow and of its release (the rig turns the body into the shot while one of them plays): the Mixamo pair and the UAL2 notch, aim and shoot.
        public static bool BowDrawClip(string c) => c == "Bow_Draw" || c == "Bow_Notch" || c == "Bow_Aim_Neutral" || c == "Bow_Aim_Up" || c == "Bow_Aim_Down";
        public static bool BowReleaseClip(string c) => c == "Bow_Recoil" || c == "Bow_Shoot";

        // Called each frame from Move: the work ends when no further play came, or the body has been walking for three frames.
        void TickUal2Work()
        {
            if (ual2Clip == null) return;
            if (ActionClip(true, out _) != ual2Clip) { ual2Clip = null; return; }                // (something else took the layer)
            if (movingFor >= 3 || Time.time > ual2Until) EndUal2Work(movingFor >= 3 ? 0.2f : FadeOut);
        }

        public void EndUal2Work(float seconds)
        {
            if (ual2Clip == null) return;
            if (ActionClip(true, out _) == ual2Clip) CutShort(true, seconds);
            ual2Clip = null;
        }
    }
}
