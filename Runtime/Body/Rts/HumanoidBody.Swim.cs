using UnityEngine;

namespace Ancient.Rts
{
    // A swimmer: the looped swimming clips (Rts/EverydayClips.cs, pack Swim) over the whole body, as a pose, switched between the stroke and treading water. The leader's controller asks (CommanderController.Swim).
    public partial class HumanoidBody
    {
        // Loops this swimming clip as the body's whole-body pose (crossfading from the other one). False when the clip is not in the library.
        public bool SwimPose(string clipName)
        {
            if (fullCh == null || !graph.IsValid()) return false;
            if (InPose && PoseClip == clipName) return true;
            if (!Play(clipName, 0f)) return false;
            fullCh.loop = true;
            return true;
        }

        public bool Swimming => InPose && (PoseClip == "Swim_Loop" || PoseClip == "Swim_Tread");

        // The swimming pose lets go over `seconds` (he stands in the shallows, or the climb out takes over).
        public void SwimEnd(float seconds = 0.35f) { if (Swimming) PoseEnd(seconds); }
    }
}
