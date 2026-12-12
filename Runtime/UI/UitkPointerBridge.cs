using UnityEngine;
using UnityEngine.UIElements;
using Saecula.Core.Settings;

namespace Ancient.Rts
{
    // ANCIENT_UITK_POINTER_BRIDGE: the safety net under the second-monitor click bug (owner, 2026-12-01: "moving the game to another screen makes the UI unclickable"). UitkDisplaySync cannot help where Unity
    // reports a single display (Linux), so this does not depend on any display number: it watches whether the panel still gets pointer events from the EventSystem (UitkPointerWatch). While the pointer sits
    // over a UI Toolkit element, moves or presses and the panel hears nothing, the left button is fed to the panel here: a touch-type pointer (id 2, the primary touch, which UI Toolkit also turns into
    // the compatibility mouse events) at the panel position of UitkHooks.MouseNow(). A native event puts the route back at once. Left button, hover and drag only (no wheel, no right button).
    // Every state change logs one `UITKINPUT:` line with the numbers a second-monitor failure needs (Player.log). Off: nothing is fed.
    public static class UitkPointerBridge
    {
        public static bool On = Switches.Bool("ANCIENT_UITK_POINTER_BRIDGE", true, true);
        public static readonly UitkPointerWatch Watch = new UitkPointerWatch();
        public static int Fed;                              // events fed so far (a test reads it)
        public static bool ForceDead;                       // a test says the route is dead

        static IPanel hooked;
        static Vector2 lastMouse;
        static bool wasDown, fedDown;
        static bool wasDead, wrongLogged;
        static Vector2Int lastWin; static Vector2Int lastSize; static float lastDpi = -1f;

        static void OnNative(EventBase e)
        {
            var pe = e as IPointerEvent;
            if (pe != null && pe.pointerId != PointerId.mousePointerId) return;          // (our own touch-type events are not native)
            bool ok = true;
            if (pe != null && hooked != null)
            {
                var m = UitkHooks.MouseNow();
                var want = RuntimePanelUtils.ScreenToPanel(hooked, new Vector2(m.x, Screen.height - m.y));
                ok = UitkPointerWatch.Consistent(pe.position.x, pe.position.y, want.x, want.y);
                if (!ok && !wrongLogged) { wrongLogged = true; Debug.Log("UITKINPUT: a native pointer event is at " + pe.position + " but the mouse is at panel " + want + " (" + Describe(m) + "): the bridge takes over"); }
            }
            Watch.Native(Time.unscaledTime, ok);
            // While the bridge feeds the panel, the engine's own mouse events (dead or at the wrong place) must not also act.
            if (wasDead && !ok) e.StopImmediatePropagation();
        }

        static void Hook(IPanel panel)
        {
            if (hooked == panel || panel == null) return;
            hooked = panel;
            var t = panel.visualTree;
            t.RegisterCallback<PointerMoveEvent>(OnNative, TrickleDown.TrickleDown);
            t.RegisterCallback<PointerDownEvent>(OnNative, TrickleDown.TrickleDown);
            t.RegisterCallback<PointerUpEvent>(OnNative, TrickleDown.TrickleDown);
            t.RegisterCallback<PointerOverEvent>(OnNative, TrickleDown.TrickleDown);
            t.RegisterCallback<PointerEnterEvent>(OnNative, TrickleDown.TrickleDown);
        }

        // Called every frame from UitkHost.Update.
        public static void Tick(UitkHost host)
        {
            if (!On || host == null || host.Root == null || Application.isBatchMode) return;
            var panel = host.Root.panel;
            if (panel == null) return;
            Hook(panel);
            LogWindow();

            Vector2 mouse = UitkHooks.MouseNow();
            bool down = UitkHooks.LeftHeld();
            bool moved = (mouse - lastMouse).sqrMagnitude > 0.25f || down != wasDown;
            bool usable = Application.isFocused && UnityEngine.Cursor.lockState != CursorLockMode.Locked;
            bool over = usable && host.PickName(mouse) != null;
            bool dead = Watch.Frame(Time.unscaledTime, moved, over) || ForceDead;
            if (dead != wasDead)
            {
                wasDead = dead; if (!dead) wrongLogged = false;
                Debug.Log("UITKINPUT: the panel " + (dead ? "stopped" : "is back to") + " hearing the pointer" + (dead ? "; the bridge feeds it" : "") + " (" + Describe(mouse) + ")");
            }

            if (dead && usable)
            {
                var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(mouse.x, Screen.height - mouse.y));
                if (down && !wasDown && over) { Feed(panel, TouchPhase.Began, p, lastMouse); fedDown = true; }
                else if (down && fedDown && moved) Feed(panel, TouchPhase.Moved, p, lastMouse);
                else if (!down && wasDown && fedDown) { Feed(panel, TouchPhase.Ended, p, lastMouse); fedDown = false; }
                else if (!down && moved && over) Feed(panel, TouchPhase.Moved, p, lastMouse);
            }
            else if (fedDown && !down) fedDown = false;
            lastMouse = mouse; wasDown = down;
        }

        static void Feed(IPanel panel, TouchPhase phase, Vector2 panelPos, Vector2 prevMouse)
        {
            var touch = new Touch { fingerId = 0, position = panelPos, rawPosition = panelPos, phase = phase, type = TouchType.Direct, tapCount = 1, pressure = 1f, maximumPossiblePressure = 1f };
            EventBase e;
            switch (phase)
            {
                case TouchPhase.Began: e = PointerDownEvent.GetPooled(touch); break;
                case TouchPhase.Ended: e = PointerUpEvent.GetPooled(touch); break;
                default: e = PointerMoveEvent.GetPooled(touch); break;
            }
            using (e) panel.visualTree.SendEvent(e);
            Fed++;
        }

        // The window moved: forget what the watch learned (it starts fresh on the next frame).
        public static void Reset() { Watch.Native(Time.unscaledTime); wasDead = false; wrongLogged = false; fedDown = false; }

        // A whole click at a panel position (a test's way to ask: the same events the bridge feeds).
        public static void FeedClick(IPanel panel, Vector2 panelPos) { Feed(panel, TouchPhase.Began, panelPos, panelPos); Feed(panel, TouchPhase.Ended, panelPos, panelPos); }

        static string Describe(Vector2 mouse)
        {
            var rel = Display.RelativeMouseAt(new Vector3(mouse.x, mouse.y, 0f));
            return "mouse " + mouse + ", relative " + rel + ", window " + Screen.width + "x" + Screen.height + ", dpi " + Screen.dpi + ", " + (Display.displays != null ? Display.displays.Length : 0) + " display(s), panel target " + (UitkHost.Instance != null && UitkHost.Instance.Settings != null ? UitkHost.Instance.Settings.targetDisplay : -1);
        }

        // One line whenever the window moves or its size or dpi changes: a second-monitor failure then shows which monitor and scale the player had.
        static void LogWindow()
        {
            var win = Screen.mainWindowPosition; var size = new Vector2Int(Screen.width, Screen.height); float dpi = Screen.dpi;
            if (win == lastWin && size == lastSize && Mathf.Approximately(dpi, lastDpi)) return;
            bool first = lastDpi < 0f;
            lastWin = win; lastSize = size; lastDpi = dpi;
            if (first) return;
            var info = Screen.mainWindowDisplayInfo;
            Debug.Log("UITKINPUT: window now at " + win + " size " + size + " dpi " + dpi + " on monitor '" + info.name + "' " + info.width + "x" + info.height + " (" + Describe(UitkHooks.MouseNow()) + ")");
        }
    }
}
