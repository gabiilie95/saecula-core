using Saecula.Core.Pads;
using UnityEngine;

namespace Ancient.Combat
{
    // The Xbox-style controller, through Unity's classic Input Manager (no package needed). Sticks, triggers and the d-pad are the axes "Pad*" in
    // ProjectSettings/InputManager.asset; the face and shoulder buttons are JoystickButton0..9. The numbers are Windows' XInput layout (the
    // platform the game ships on); other platforms number triggers and the right stick differently (see docs/CONTROLLER.md).
    // Anything that goes wrong reading the axes (a missing Input Manager entry) switches the pad off with one log line instead of throwing every frame.
    public static class PadInput
    {
        public const float Dead = 0.2f, TriggerOn = 0.5f;
        public const float LookDegreesPerSecond = 150f;

        // Options > Controller: Auto (the pad works while one is plugged in; the default), On (always), Off (never; the mouse and keyboard only). A batch run (the tests) is On, as before.
        public enum Mode { Auto, On, Off }
        static string PrefKey => PadHooks.PrefKey;
        static Mode mode = Mode.Auto; static bool modeRead;
        public static Mode Setting
        {
            get
            {
                if (!modeRead) { modeRead = true; try { mode = Application.isBatchMode ? Mode.On : (Mode)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 2); } catch { mode = Mode.Auto; } }
                return mode;
            }
            set
            {
                mode = value; modeRead = true;
                if (!Application.isBatchMode) { try { PlayerPrefs.SetInt(PrefKey, (int)value); PlayerPrefs.Save(); } catch { } }
            }
        }
        public static void CycleSetting() { Setting = (Mode)(((int)Setting + 1) % 3); }

        public static bool Enabled { get { var m = Setting; return m == Mode.On || (m == Mode.Auto && Connected); } }

        // Is a game controller plugged in? Asked once a second (the list of names is a fresh array). Keyboards and mice that show up as joysticks do not count.
        static bool connected; static string device = ""; static float nextScan;
        public static bool Connected { get { Scan(); return connected; } }
        public static string DeviceName { get { Scan(); return device; } }
        static void Scan()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + 1f;
            connected = false; device = "";
            string[] names;
            try { names = PadSource.Now.JoystickNames(); } catch { return; }
            foreach (var n in names)
            {
                if (string.IsNullOrEmpty(n)) continue;
                string l = n.ToLowerInvariant();
                if (l.Contains("keyboard") || l.Contains("mouse") || l.Contains("touchpad") || l.Contains("trackpad")) continue;
                connected = true; device = n; break;
            }
        }
        public static bool Working { get { Refresh(); return !broken; } }              // false once an Input Manager axis turned out to be missing
        static bool broken;
        static int frame = -1;
        static Vector2 move, look;
        static float lt, rt, ltRest = float.NaN, rtRest = float.NaN;
        static bool ltHeld, rtHeld, ltWas, rtWas;
        static bool ltSeenRest, rtSeenRest, stuckNoted;          // a trigger counts as held only after it was seen at rest (a stuck or uncalibrated axis, a virtual pad of remote-play software, never does)
        static bool dpadUpHeld, dpadDownHeld, dpadLeftHeld, dpadRightHeld, upWas, downWas, leftWas, rightWas;
        static float lastUsed = -999f, mouseAt = -999f;
        static Vector2 lastMouse, prevMove, prevLook;

        // True while a controller has been touched more recently than the mouse and keyboard (the HUD can show button hints, the cursor can hide).
        public static bool Active => DevActive ?? (Enabled && !broken && Time.unscaledTime - lastUsed < 5f && lastUsed >= mouseAt);
        public static bool? DevActive;          // tests and pictures: the pad's words on the prompts (or the keys') whatever is plugged in

        public static Vector2 Move { get { Refresh(); return move; } }
        public static Vector2 Look { get { Refresh(); return look; } }
        public static void DevStuckRight(bool on) { ScriptedRT = on ? true : (bool?)null; if (on) { rtHeld = rtWas = true; rtSeenRest = true; } }          // (the tests: the right trigger reads held for ever, and was already held a frame ago)
        public static bool? ScriptedRT, ScriptedLT;                                    // for tests: while set, the trigger is held or not whatever the axis says
        public static bool TriggerLeftHeld { get { Refresh(); return ltHeld; } }
        public static bool TriggerRightHeld { get { Refresh(); return rtHeld; } }
        public static bool TriggerRightDown { get { Refresh(); return rtHeld && !rtWas; } }
        public static bool TriggerLeftDown { get { Refresh(); return ltHeld && !ltWas; } }
        public static bool DPadUpDown { get { Refresh(); return dpadUpHeld && !upWas; } }
        public static bool DPadDownDown { get { Refresh(); return dpadDownHeld && !downWas; } }
        public static bool DPadLeftDown { get { Refresh(); return dpadLeftHeld && !leftWas; } }
        public static bool DPadRightDown { get { Refresh(); return dpadRightHeld && !rightWas; } }

        // Face and shoulder buttons (Xbox naming).
        public static bool A(bool down) => Button(0, down);
        public static bool B(bool down) => Button(1, down);
        public static bool X(bool down) => Button(2, down);
        public static bool Y(bool down) => Button(3, down);
        public static bool LB(bool down) => Button(4, down);
        public static bool RB(bool down) => Button(5, down);
        public static bool Back(bool down) => Button(6, down);
        public static bool Start(bool down) => Button(7, down);

        static bool Button(int n, bool down)
        {
            if (!Enabled || broken) return false;
            var key = KeyCode.JoystickButton0 + n;
            bool v = down ? PadSource.Now.GetKeyDown(key) : PadSource.Now.GetKey(key);
            if (v) lastUsed = Time.unscaledTime;
            return v;
        }

        // The keyboard key a pad button stands in for, where the game asks by key (Match and the HUD's hotkeys).
        public static bool StandsIn(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.Tab: return Back(true);              // the overview and back
                case KeyCode.Escape: return Start(true) || (PadHooks.Navigating() && B(true));          // the menu / leave; B backs out of a window or a menu
                default: return false;
            }
        }

        // A key of the keyboard went down this frame (anyKeyDown also answers the pad's buttons, which are the joystick keys).
        static bool KeyboardPressed()
        {
            if (!PadSource.Now.AnyKeyDown) return false;
            for (int n = 0; n < 20; n++) if (PadSource.Now.GetKeyDown(KeyCode.JoystickButton0 + n)) return false;
            return true;
        }

        static Vector2 Round(Vector2 v)
        {
            float m = v.magnitude;
            if (m < Dead) return Vector2.zero;
            return v / m * Mathf.Min(1f, (m - Dead) / (1f - Dead));         // a radial dead zone, rescaled so the stick still reaches 1
        }

        static float Trigger(string axis, ref float rest)
        {
            float v = PadSource.Now.GetAxisRaw(axis);
            if (float.IsNaN(rest)) rest = v < -0.5f ? -1f : 0f;          // some drivers rest a trigger at -1: the first reading says which
            return rest < 0f ? (v + 1f) * 0.5f : v;
        }

        // Read the pad once this frame even if no one asked (a menu is up and nothing else is polling it): the first touch makes it the active device.
        public static void Poll()
        {
            Refresh();
            if (Enabled && !broken) for (int n = 0; n < 8; n++) if (PadSource.Now.GetKeyDown(KeyCode.JoystickButton0 + n)) lastUsed = Time.unscaledTime;
        }

        static void Refresh()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            ltWas = ltHeld; rtWas = rtHeld; upWas = dpadUpHeld; downWas = dpadDownHeld; leftWas = dpadLeftHeld; rightWas = dpadRightHeld;
            // The device last used is the one the game answers: the mouse (a button, a move of the cursor, the view turned while the cursor is locked, the wheel) or the keyboard (a key pressed) beat the pad
            if (PadSource.Now.GetMouseButton(0) || PadSource.Now.GetMouseButton(1) || ((Vector2)PadHooks.MousePosition() - lastMouse).sqrMagnitude > 4f
                || Mathf.Abs(PadSource.Now.GetAxisRaw("Mouse X")) + Mathf.Abs(PadSource.Now.GetAxisRaw("Mouse Y")) > 0.02f || PadSource.Now.MouseScroll.y != 0f || KeyboardPressed()) mouseAt = Time.unscaledTime;
            lastMouse = PadHooks.MousePosition();
            if (!Enabled || broken) { move = look = Vector2.zero; ltHeld = rtHeld = dpadUpHeld = dpadDownHeld = dpadLeftHeld = dpadRightHeld = false; return; }
            try
            {
                move = Round(new Vector2(PadSource.Now.GetAxisRaw("PadLX"), PadSource.Now.GetAxisRaw("PadLY")));
                look = Round(new Vector2(PadSource.Now.GetAxisRaw("PadRX"), PadSource.Now.GetAxisRaw("PadRY")));
                lt = Trigger("PadLT", ref ltRest); rt = Trigger("PadRT", ref rtRest);
                if (lt <= TriggerOn) ltSeenRest = true;
                if (rt <= TriggerOn) rtSeenRest = true;
                else if (!rtSeenRest && !stuckNoted && ScriptedRT == null) { stuckNoted = true; Debug.LogWarning("Controller: the right trigger has not been at rest since it was read, so it is ignored until it returns to rest (" + device + ")."); }
                ltHeld = ScriptedLT ?? (ltSeenRest && lt > TriggerOn); rtHeld = ScriptedRT ?? (rtSeenRest && rt > TriggerOn);
                float dx = PadSource.Now.GetAxisRaw("PadDX"), dy = PadSource.Now.GetAxisRaw("PadDY");
                dpadRightHeld = dx > 0.5f; dpadLeftHeld = dx < -0.5f; dpadUpHeld = dy > 0.5f; dpadDownHeld = dy < -0.5f;
                // a stick counts as touched when it is pushed well over or moving, so a stick that drifts a little at rest does not keep the pad "in use"
                if (move.sqrMagnitude > 0.0625f || look.sqrMagnitude > 0.0625f || (move - prevMove).sqrMagnitude > 0.0025f || (look - prevLook).sqrMagnitude > 0.0025f || ltHeld || rtHeld) lastUsed = Time.unscaledTime;
                prevMove = move; prevLook = look;
            }
            catch (System.ArgumentException e)
            {
                broken = true;
                move = look = Vector2.zero;
                Debug.LogWarning("Controller off: an Input Manager axis is missing (" + e.Message + "). See docs/CONTROLLER.md.");
            }
        }
    }

    // What an action means in every device: the mouse and keyboard as always, or the controller. The combat code asks these, not PadSource.Now.
    public static class GameInput
    {
        public static bool? FakeAttackDown, FakeAttackHeld;          // (the tests: the MOUSE button's state for this frame; the pad is still read as it is)
        enum Source { None, Mouse, Pad }
        static Source attackSource;
        public static string DevSource => attackSource.ToString();
        static bool MouseDown => FakeAttackDown ?? PadSource.Now.GetMouseButtonDown(0);
        static bool MouseHeld => FakeAttackHeld ?? PadSource.Now.GetMouseButton(0);
        // A press remembers where it came from: a mouse press is let go by the mouse button alone, a pad press by the trigger alone (a trigger that reads held for ever must not keep a mouse click down).
        static void NoteSource() { if (MouseDown) attackSource = Source.Mouse; else if (PadInput.TriggerRightDown) attackSource = Source.Pad; }
        public static bool AttackDown
        {
            get
            {
                NoteSource();
                return MouseDown || PadInput.TriggerRightDown;
            }
        }
        static int heldFrame = -1; static bool heldNow;          // (asked once a frame: the founder's intent may be read twice in one, and the source's release must not show to the second reader as 'no source')
        public static bool AttackHeld
        {
            get
            {
                if (heldFrame == Time.frameCount) return heldNow;
                heldFrame = Time.frameCount;
                NoteSource();          // (the held button is asked before the press in a frame: the press that began this frame already counts)
                bool m = MouseHeld, p = PadInput.TriggerRightHeld;
                if (attackSource == Source.Mouse) { if (!m) attackSource = Source.None; return heldNow = m; }
                if (attackSource == Source.Pad) { if (!p) attackSource = Source.None; return heldNow = p; }
                return heldNow = m || p;
            }
        }
        public static bool GuardHeld => PadSource.Now.GetMouseButton(1) || PadInput.TriggerLeftHeld;
        // While a building, a road or a menu is in hand the pad's face buttons mean place / cancel, not jump / roll (HeroActions sets this each frame).
        static bool padBusy;
        public static bool PadBusy { get { return padBusy || PadHooks.Navigating() || PadHooks.OwnsDpad(); } set { padBusy = value; } }          // (the army's ring on foot holds the D-pad and the face buttons for a moment: FootOrderPad.cs)
        public static bool JumpDown => PadSource.Now.GetKeyDown(KeyCode.Space) || (!PadBusy && PadInput.A(true));
        public static bool RollDown(KeyCode key) => PadSource.Now.GetKeyDown(key) || (!PadBusy && PadInput.B(true));
        public static bool SprintHeld => PadSource.Now.GetKey(KeyCode.LeftShift) || PadInput.LB(false);
        public static bool InteractDown => PadSource.Now.GetKeyDown(KeyCode.F) || (!PadBusy && PadInput.X(true));
        public static bool MissileToggleDown => PadSource.Now.GetKeyDown(KeyCode.E) || PadInput.Y(true);
        public static bool CrushDown => PadSource.Now.GetKeyDown(KeyCode.Q) || PadInput.RB(true);
        // With the missile stance out the heavy blow's key is free: Q (RB) takes up the next missile weapon, and 4 to 6 the weapon in that place (docs/RANGED_ZONES.md). The mouse wheel is the camera's, and the D-pad the army's ring.
        public static bool ScriptedWeaponNext; public static int ScriptedWeaponSlot = -1;                    // for tests: the key pressed this frame (taken by the first look)
        // (The founder's input reads these without using them up: LocalFounderInput.Read; the body then says it took the press, LocalFounderInput.Took.)
        public static bool WeaponNextPeek => ScriptedWeaponNext || PadSource.Now.GetKeyDown(KeyCode.Q) || PadInput.RB(true);
        public static int WeaponSlotPeek => ScriptedWeaponSlot >= 0 ? ScriptedWeaponSlot : PadSource.Now.GetKeyDown(KeyCode.Alpha4) ? 0 : PadSource.Now.GetKeyDown(KeyCode.Alpha5) ? 1 : PadSource.Now.GetKeyDown(KeyCode.Alpha6) ? 2 : -1;

        // Placing a building, a road, a wall or a bridge on foot.
        public static bool PlaceDown => PadSource.Now.GetMouseButtonDown(0) || PadInput.A(true) || PadInput.TriggerRightDown;
        public static bool PlaceCancelDown => PadSource.Now.GetMouseButtonDown(1) || PadInput.B(true);
        public static bool LineCornerDown => PadInput.X(true);
        public static bool LineLayDown => PadSource.Now.GetKeyDown(KeyCode.Return) || PadSource.Now.GetKeyDown(KeyCode.KeypadEnter) || PadInput.Y(true);
        public static bool TurnRightDown => PadInput.RB(true);
        public static bool TurnLeftDown => PadInput.LB(true);

        // The left stick and WASD together (the classic "Horizontal"/"Vertical" axes already include the stick on most set-ups; this takes the larger).
        public static Vector2 Move()
        {
            var k = new Vector2(PadSource.Now.GetAxisRaw("Horizontal"), PadSource.Now.GetAxisRaw("Vertical"));
            var p = PadInput.Move;
            var v = p.sqrMagnitude > k.sqrMagnitude ? p : k;
            return v.sqrMagnitude > 1f ? v.normalized : v;
        }
    }
}
