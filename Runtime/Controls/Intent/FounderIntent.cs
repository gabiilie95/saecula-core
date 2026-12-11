using UnityEngine;

namespace Ancient.Combat
{
    // One frame of "what the player on foot is told to do" (moved from Ancient Empires' Combat/FounderInput.cs, 2026-12-11, names and bits unchanged: the wire's FounderStateFrame packs these bits).
    // A body reads ONLY this; where it comes from is the game's business (Ancient Empires: IFounderInput and its keyboard, scripted and recording sources; Subura: Saecula.Core.Controls.IOnFootInput).
    [System.Flags]
    public enum FounderButtons : uint
    {
        None = 0,
        // in `held`: the button is down. In `pressed`: it went down this frame (or, from a source that keeps a press until the body has taken it, it has not been taken yet)
        Attack = 1u << 0,             // the left mouse button / right trigger
        Guard = 1u << 1,              // the right mouse button / left trigger: the shield up
        Steady = 1u << 2,             // the same button, for the missile: hold the aim steady
        Sprint = 1u << 3,
        // only in `pressed`
        Heavy = 1u << 4,              // Q / RB: the heavy blow
        Jump = 1u << 5,
        Roll = 1u << 6,               // the dodge
        Use = 1u << 7,                // F / X: the nearest interactable (a door, a ladder, a store, a person to talk to)
        Missile = 1u << 8,            // E / Y: the missile weapon out or away
        Walk = 1u << 9,               // Z: the calm walk or the run
        Sheathe = 1u << 10,           // R: the weapon away or taken up
        WeaponNext = 1u << 11,        // with the missile out: the next weapon (Q / RB)
        WeaponSlot = 1u << 12,        // with the missile out: the weapon in `weaponSlot`
        Stance = 1u << 13,            // Alt + Z: the next stance of the sword set
        Cancel = 1u << 14,            // Esc: lets a drawn bow down
        Ability1 = 1u << 15,          // 1, 2, 3 (a game gives them its own meaning)
        Ability2 = 1u << 16,
        Ability3 = 1u << 17,
        Release = 1u << 18,           // Tab: back to the overview (Ancient Empires)
        Ability4 = 1u << 20, Ability5 = 1u << 21, Ability6 = 1u << 22,          // keys 4, 5, 6: local only, not on Ancient Empires' wire
        Crouch = 1u << 19,            // the crouch key (local only: not one of the 19 buttons of the wire)
    }

    public struct FounderIntent
    {
        public Vector2 move;                    // -1..1: x right, y forward, relative to the view
        public float lookYaw;                   // degrees: the way the view faces
        public FounderButtons held, pressed;
        public int weaponSlot;                  // with `WeaponSlot` pressed: 0 to 2 (the keys 4 to 6)
        public bool hasAim;                     // the sight's ray: where the lens is and which way it looks
        public Vector3 aimOrigin, aimDir;
        public bool typing;                     // a text box holds the keys
        public bool scripted;                   // the walking keys are a test's: a key press of the keyboard does not let go of a ladder then

        public bool Held(FounderButtons b) => (held & b) != 0;
        public bool Pressed(FounderButtons b) => (pressed & b) != 0;
    }
}
