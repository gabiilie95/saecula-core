using UnityEngine;

namespace Ancient.Rts
{
    // A press that is a little early still counts (jump just before landing, a swing just before the last one has recovered), and a jump a little late
    // still counts (just after walking off a ledge). Moved from Ancient Empires' Rts/Feedback.cs into Saecula Core 0.28.0 (name and namespace kept).
    public struct Grace
    {
        float pressedAt, groundedAt;
        public void Press(float now) { pressedAt = now; }
        public void Grounded(float now) { groundedAt = now; }
        public bool Pressed(float now, float window) => now - pressedAt <= window;
        public bool WasGrounded(float now, float window) => now - groundedAt <= window;
        public void Consume() { pressedAt = -99f; }
        public static Grace New() => new Grace { pressedAt = -99f, groundedAt = -99f };
    }
}
