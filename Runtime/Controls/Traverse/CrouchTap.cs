namespace Ancient.Combat
{
    // Moved from Ancient Empires (Combat/CrouchTap.cs) into Saecula Core 0.23.0 with names and namespace kept.
    // The crouch key is Left Ctrl, which is also the modifier of Ctrl+digit (control groups), Ctrl+G (squads), Ctrl+C, Ctrl+P, Ctrl+click and Ctrl+wheel. So crouch is a TAP: the key goes down and up within
    // TapWindow with nothing else pressed (no other key, no mouse button, no wheel) in between. Pure logic, one call a frame; the engine reads are in LocalFounderInput.
    public sealed class CrouchTap
    {
        public const float TapWindow = 0.35f;
        bool down; float since;

        // keyDown / keyUp: the crouch key's edges this frame; keyHeld: held now; other: anything else was pressed this frame (a key, a button, the wheel). True on the frame of the release that makes a tap.
        public bool Tick(bool keyDown, bool keyUp, bool keyHeld, bool other, float now)
        {
            if (keyDown) { down = true; since = now; }
            else if (down && other) down = false;          // used as a modifier: this press is no tap
            if (!keyHeld && !keyUp) { down = false; return false; }
            if (keyUp)
            {
                bool tap = down && now - since <= TapWindow;
                down = false;
                return tap;
            }
            return false;
        }

        public void Reset() { down = false; }
    }
}
