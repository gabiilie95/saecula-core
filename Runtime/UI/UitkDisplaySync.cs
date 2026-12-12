using UnityEngine;
using UnityEngine.UIElements;
using Saecula.Core.Settings;

namespace Ancient.Rts
{
    // ANCIENT_UITK_DISPLAY_SYNC: a runtime panel only takes a pointer that Unity says is on the panel's own display (PanelSettings.targetDisplay, 0). With several monitors Unity works out the pointer's display
    // from Display.RelativeMouseAt; when the game window sits on a monitor other than the main one (rc24: "I moved it to the second display and the menu does not click"), that answer can name another
    // display, and every pointer event is then dropped: the menu draws right and nothing answers. Here the panel's target display follows the display Unity reports for the pointer. Off: fixed at 0, as before.
    public static class UitkDisplaySync
    {
        public static bool On = Switches.Bool("ANCIENT_UITK_DISPLAY_SYNC", true, true);

        static int PickFrom(Vector3 r, int count, int current) { return UitkDisplayPick.Pick(r.x, r.y, r.z, count, current); }

        static int lastLogged = -1;
        static float nextLog;

        static void LogInactive(int want)
        {
            if (Time.unscaledTime < nextLog) return;
            nextLog = Time.unscaledTime + 5f;
            Debug.Log("UITKINPUT: the pointer is on display " + want + ", which is not active, so the panel stays on its own display (UitkPointerBridge covers a dead pointer route)");
        }

        // Called every frame from UitkHost.Update. Returns the display the panel now targets.
        public static int Sync(PanelSettings settings)
        {
            if (settings == null) return 0;
            if (!On || Application.isBatchMode) return settings.targetDisplay;
            var displays = Display.displays;
            if (displays == null || displays.Length < 2) return settings.targetDisplay;     // one display: nothing can differ
            int want = PickFrom(Display.RelativeMouseAt(UitkHooks.MouseNow()), displays.Length, settings.targetDisplay);
            if (want != settings.targetDisplay && !displays[want].active) { LogInactive(want); return settings.targetDisplay; }     // (a display Unity never activated has no render size: following it would break the panel's own coordinates)
            if (want != settings.targetDisplay)
            {
                if (Time.unscaledTime >= nextLog || want != lastLogged)
                {
                    nextLog = Time.unscaledTime + 5f; lastLogged = want;
                    Debug.Log("UITKINPUT: the pointer is on display " + want + " (the panel targeted " + settings.targetDisplay + "; " + displays.Length + " displays, window " + Screen.width + "x" + Screen.height + "); the panel follows it");
                }
                settings.targetDisplay = want;
            }
            return want;
        }
    }
}
