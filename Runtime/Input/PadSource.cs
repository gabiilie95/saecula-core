using System;
using UnityEngine;

namespace Saecula.Core.Pads
{
    // Where the pad reader (PadInput) and the action map (GameInput) get their raw device state. Ancient Empires is on Unity's classic Input Manager (LegacyPadSource, the default:
    // every call is the UnityEngine.Input call it replaced, so nothing changes there). A game on the new Input System package (Subura) sets PadSource.Now to its own source, which answers
    // the same questions: key codes (JoystickButton0..19 are the pad's buttons), the mouse, and the axis names PadLX, PadLY, PadRX, PadRY, PadLT, PadRT, PadDX, PadDY, Horizontal, Vertical, Mouse X, Mouse Y.
    public interface IPadSource
    {
        bool GetKey(KeyCode k);
        bool GetKeyDown(KeyCode k);
        bool GetMouseButton(int b);
        bool GetMouseButtonDown(int b);
        float GetAxisRaw(string axis);
        bool AnyKeyDown { get; }
        Vector2 MouseScroll { get; }
        string[] JoystickNames();
    }

    public sealed class LegacyPadSource : IPadSource
    {
        public bool GetKey(KeyCode k) => Input.GetKey(k);
        public bool GetKeyDown(KeyCode k) => Input.GetKeyDown(k);
        public bool GetMouseButton(int b) => Input.GetMouseButton(b);
        public bool GetMouseButtonDown(int b) => Input.GetMouseButtonDown(b);
        public float GetAxisRaw(string axis) => Input.GetAxisRaw(axis);
        public bool AnyKeyDown => Input.anyKeyDown;
        public Vector2 MouseScroll => Input.mouseScrollDelta;
        public string[] JoystickNames() => Input.GetJoystickNames();
    }

    public static class PadSource
    {
        static IPadSource now = new LegacyPadSource();
        public static IPadSource Now { get { return now; } set { now = value ?? new LegacyPadSource(); } }
    }

    // What the pad reader asks its game. Unset: no menu holds the pad, the army's ring does not, the pointer is the engine's, and the mode is kept under "ancient.pad".
    public static class PadHooks
    {
        public static Func<bool> NavigatingNow;                       // a window or menu is steered by the pad (Ancient Empires: PadGui.Navigating)
        public static Func<bool> OwnsDpadNow;                         // the army's ring on foot holds the D-pad and the face buttons (Ancient Empires: FootOrders.PadOwnsDpad)
        public static Func<Vector3> MouseNow;                         // the pointer in window pixels (Ancient Empires: PointerSpace.Mouse, the second-monitor fix)
        public static string PrefKey = "ancient.pad";                 // the PlayerPrefs key of Options > Controller (Subura sets its own)

        public static bool Navigating() => NavigatingNow != null && NavigatingNow();
        public static bool OwnsDpad() => OwnsDpadNow != null && OwnsDpadNow();
        public static Vector3 MousePosition() => MouseNow != null ? MouseNow() : (Vector3)MouseFallback();
        static Vector3 MouseFallback() { try { return Input.mousePosition; } catch (InvalidOperationException) { return Vector3.zero; } }
    }
}
