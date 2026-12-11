using UnityEngine;

namespace Ancient.Rts
{
    // How fast the legs' loops are played against their own pace (job sp1, the owner 2026-11-23: "sprint needs to be slowed down a bit, animation looks bad running that fast"): the speed the
    // blend of the moving loops keeps its feet to (stride x cycles a second at playback rate 1) and the body's real pace over it. 1 is the loops at their natural pace, 1.2 a fifth too fast. For the sections and the pictures.
    public partial class HumanoidBody
    {
#if UNITY_EDITOR
        public float LoopPlayRate(out float naturalMps)
        {
            float scale = StrideScale, strideSum = 0f, freqSum = 0f, mw = 0f;
            foreach (var l in loops) { if (!l.moving || l.weight <= 0f) continue; strideSum += l.weight * PaceOf(l) * scale * l.length; freqSum += l.weight / l.length; mw += l.weight; }
            naturalMps = mw > 0.001f ? strideSum / mw * (freqSum / mw) : 0f;
            return naturalMps > 0.01f ? cadenceSpeed / naturalMps : 0f;
        }
#endif
    }
}
