using UnityEngine;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // A pose that is kept up until it is ended: sitting, talking, a hand raised, kneeling (the clips of the Quaternius library the body already plays; TownClips). It is an idle variant that does not end
    // by itself: it is eased in and out slowly, and moving off ends it, as any idle variant. TownLife starts and ends them (Rts/RtsUnit.Ambient.cs).
    public partial class HumanoidBody
    {
        // Loops a whole-body clip until `PoseEnd` (or the body walks off). False when the clip is not in the library. `atOnce`: the pose is the body's from the first frame it is drawn, with no ease-in
        // (a figure put in a room for show, BuildingInterior.ModelledLife: it was seen to stand up out of its seat for 0.45 s); the ease-out when it ends is unchanged.
        public bool PoseLoop(string clipName, bool atOnce = false)
        {
            if (!PlayIdle(clipName)) return false;
            fullCh.loop = true;
            if (atOnce) { fullCh.weight = 1f; layers.SetInputWeight(fullCh.layer, 1f); }
            return true;
        }

        // The pose lets go over `seconds`.
        public void PoseEnd(float seconds = 0.4f)
        {
            if (fullCh == null || !fullCh.Active || !fullCh.loop) return;
            fullCh.loop = false;
            fullCh.left = Mathf.Min(fullCh.left, seconds);
        }

        // Is a looped pose on now?
        public bool InPose => fullCh != null && fullCh.Active && fullCh.loop;

        // Which clip a pose is, or null.
        public string PoseClip { get { if (!InPose) return null; return ActionClip(true, out _); } }

        // A pose's clip runs round: its time goes back to the start at the end, its action never runs out.
        void KeepPose(Channel ch)
        {
            if (ch.current < 0) return;
            ch.left = Mathf.Max(ch.left, 1f);
            var p = ch.slots[ch.current];
            double t = p.GetTime();
            if (t >= ch.endTime - 0.001f) p.SetTime(System.Math.Max(0.0, t - ch.endTime));
        }
    }
}
