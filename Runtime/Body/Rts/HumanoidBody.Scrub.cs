using UnityEngine;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // A whole-body clip held at a time somebody else chooses each frame (the leader's filmed mount, CommanderController.MountClip.cs: forwards going up, backwards coming down). It is an action of
    // the whole-body layer like any other (HumanoidBody.Actions), held, with its own clock stopped; anything else played over it takes the layer, and ScrubTo says so.
    public partial class HumanoidBody
    {
        /// <summary>Starts `clipName` on the whole body, held at `at01` of its length. False: the clip is not there or not a whole-body action.</summary>
        public bool PlayScrub(string clipName, float at01)
        {
            if (fullCh == null || !fullCh.index.ContainsKey(clipName)) return false;
            if (!Play(clipName, 0f, true, 0f, 1f)) return false;
            return ScrubTo(clipName, at01);
        }

        /// <summary>Moves the held clip to `at01` of its length. False: it is no longer the whole body's action (a wound, a death took the layer).</summary>
        public bool ScrubTo(string clipName, float at01)
        {
            if (fullCh == null || !fullCh.Active || fullCh.current < 0 || !fullCh.index.TryGetValue(clipName, out int i) || fullCh.current / 2 != i) return false;
            var p = fullCh.slots[fullCh.current];
            if (p.IsNull() || !p.IsValid()) return false;
            p.SetTime(Mathf.Clamp01(at01) * Mathf.Max(0f, fullCh.endTime - 0.002f));
            p.Pause();
            fullCh.hold = true;
            return true;
        }

        /// <summary>Lets the held clip go over `seconds` (nothing if something else has the layer).</summary>
        public void EndScrub(string clipName, float seconds)
        {
            if (fullCh == null || !fullCh.Active || fullCh.current < 0 || !fullCh.index.TryGetValue(clipName, out int i) || fullCh.current / 2 != i) return;
            CutShort(true, seconds);
        }

        /// <summary>A standing man's hips over his feet, in the world's metres.</summary>
        public float StandHipsWorld => (standHips > 0f ? standHips : 0.95f) * transform.lossyScale.y;
    }
}
