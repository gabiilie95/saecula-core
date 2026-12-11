using UnityEngine;

namespace Ancient.Rts
{
    // A whole-body loop kept up while the body MOVES (the children's hoop and tag, Rts/ChildrenGames.cs): PoseLoop is an idle variant, which moving off cuts short (TickIdles); this one is a loop that runs on
    // until PoseEnd, whatever the speed. The clip is in place (no root motion): whoever moves the body does it.
    public partial class HumanoidBody
    {
        public bool PoseLoopMoving(string clipName)
        {
            if (!PoseLoop(clipName)) return false;
            idlePlaying = false;          // (not an idle variant: moving off does not ease it out)
            return true;
        }
    }
}
