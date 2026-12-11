using UnityEngine;
using UnityEngine.Playables;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A body that nobody drives any more still plays out what it was given. A soldier killed in the field is the case that matters: his unit
    // stops updating the moment he dies, so the fade that brings his death in never ran and he died standing. If nothing called Move in the
    // last frame and the body has something to finish (an action, or legs still moving), it moves itself, standing still.
    public partial class HumanoidBody
    {
        int drivenFrame = -10;

        void Update()
        {
            using var __perf = CoreMarks.BodyUpdate.Auto();
            if (!graph.IsValid() || drivenFrame >= Time.frameCount - 1) return;
            if (!AnyAction && smoothSpeed <= 0f) return;                   // standing and idle: nothing to play out
            if (AnimLod.On || lodSliced) LodRelease();                     // (the graph runs, the time goes on: Rts/HumanoidBody.Lod.cs)
            Advance(0f, Time.deltaTime, false);
        }

        // For tests: whether a body is being driven by its unit, or is playing out on its own.
        public bool Driven => drivenFrame >= Time.frameCount - 1;
    }
}
