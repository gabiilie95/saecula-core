using System;
using Ancient.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // What the shared UI Toolkit kit (Saecula Core, Runtime/UI: the host, the theme, windows, builders) asks of its game: each game fills these at start-up (Ancient Empires: Rts/Uitk/UitkHooksRts.cs;
    // Subura: People/SuburaHost.cs). Unset, the kit works alone with plain defaults: scale 1, no pad, the legacy mouse, colours with no painted frames.
    public static class UitkHooks
    {
        public static Func<float> UserScale;                                   // the player's interface size (1: the 1280 x 720 layout's own)
        public static Func<bool> HideChrome;                                   // hide the chrome layer now (a cinematic)
        public static Func<IPanel, float> TipFloor;                            // the lowest panel y a tooltip may reach (a dock's top edge), or NaN for the panel's bottom
        public static Func<Vector3> Mouse;                                     // the pointer in window pixels, y up (Input.mousePosition, corrected)
        public static Func<bool> MouseLeftHeld;                                // the left button is down (the click bridge)
        public static Func<bool> PadActive;                                    // the pad drives the menus now (the mouse was not touched since)
        public static Action<bool> PadBusy;                                    // the menus have the pad: the game's own pad actions wait
        public static Func<int> PadMove;                                       // a D-pad press this frame: 0 none, 1 up, 2 down, 3 left, 4 right
        public static Func<FactionId, ArtKind, Texture2D> Art;                 // a people's painted frame of this kind (null: colours only)
        public static string InputModuleType = "UnityEngine.EventSystems.StandaloneInputModule, UnityEngine.UI";          // the event system's input module (Subura: the Input System's)

        internal static float Scale() => UserScale != null ? UserScale() : 1f;
        internal static Vector3 MouseNow() => Mouse != null ? Mouse() : Input.mousePosition;
        internal static bool LeftHeld() => MouseLeftHeld != null ? MouseLeftHeld() : Input.GetMouseButton(0);
        internal static bool Pad() => PadActive != null && PadActive();
        internal static int PadDir() => PadMove != null ? PadMove() : 0;
    }
}
