namespace Ancient.Rts
{
    // Decides, with no engine in it, when the UI Toolkit panel's own pointer route has gone dead (UitkPointerBridge asks; the pure-logic area `uitkpointer` checks). The route is the EventSystem
    // handing pointer events to the panel; with the window on another monitor it can stop (display numbers that disagree, a pointer Unity places "elsewhere") while the menu still draws right.
    // Native pointer events arrive whenever the pointer moves over something the panel picks, so a pointer that moves or presses over such an element for a few frames in a row with no native event
    // for a moment is a dead route. A native event at any time puts it right again.
    public sealed class UitkPointerWatch
    {
        public const float QuietSeconds = 0.35f;     // no native event for this long counts as quiet
        public const int FramesNeeded = 3;           // this many suspicious frames in a row

        float lastNative = -1000f;
        int streak;
        public bool Dead { get; private set; }

        // A native pointer event arrived. consistent: its position is where Input.mousePosition says the pointer is. An event at another place proves nothing (the route is alive but wrong:
        // a click would land on another button), so it counts as quiet.
        public void Native(float now, bool consistent = true) { if (!consistent) return; lastNative = now; streak = 0; Dead = false; }

        // Is a native event's panel position where the pointer is (panel units; a frame of movement and rounding are allowed for).
        public static bool Consistent(float eventX, float eventY, float wantX, float wantY, float tolerance = 6f)
        { float dx = eventX - wantX, dy = eventY - wantY; return dx * dx + dy * dy <= tolerance * tolerance; }

        // One frame. moved: the pointer moved or a button changed this frame. overUi: the panel picks an element under the pointer. Returns Dead.
        public bool Frame(float now, bool moved, bool overUi)
        {
            if (!overUi) { streak = 0; return Dead; }
            if (!moved) return Dead;
            if (now - lastNative > QuietSeconds) { if (++streak >= FramesNeeded) Dead = true; }
            else streak = 0;
            return Dead;
        }
    }
}
