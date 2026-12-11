using System.Collections.Generic;
using Ancient.Core;
using Ancient.Data;
using Ancient.Rts;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // The owner's own jab (Assets/ThirdParty/OwnMocap; numbers in Combat/OwnJabTable.cs): with a gladius in the hand and a shield on the arm the leader's LIGHT blow (the first of the chain) is the jab the
    // owner filmed of himself. On in play, off in a batch run (ANCIENT_OWN_JAB). Only the clip changes: the blow is the base move's copy, so the damage, the knock, the reach, the lunge, the tell
    // (never over MeleeFeel.LightAnticipationMax, the move is a light one) and the recovery are the game's and the host's contact does not move; the clip is played so that its peak is the contact
    // (BodyVisuals.PlayBlow asks `TryWindow`). It is cosmetic and local: nothing goes on the wire. With the switch off one boolean compare in BeginLight.
    public static class OwnJab
    {
        public static bool On = Switches.Bool("ANCIENT_OWN_JAB", true, false);

        public static bool IsJabKind(WeaponKind k) => k == WeaponKind.Gladius;

        // Is the jab the light blow now: the switch, the feel on, a gladius in the hand (not put away), with or without a shield (owner 2026-11-21: one jab everywhere), no other sword set chosen, and the clip imported.
        public static bool Active(WeaponKind held, bool away, bool shield = true) => On && MeleeFeel.On && IsJabKind(held) && !away && !Ual2Sword.Active(held) && Ready();

        // One line in the player log the first time the jab plays, and once a session why it was left out (the first reason found), so a build that does not show it says why.
        static bool playedLogged, skipLogged;
        public static void LogPlayed() { if (playedLogged) return; playedLogged = true; Debug.Log("OWNJAB: the own jab plays as the light blow"); }
        public static void LogSkip(int index, WeaponKind held, bool away, bool shield, bool inInventory = false, bool onBody = false)
        {
            if (skipLogged || !On) return;
            string why = !MeleeFeel.On ? "MeleeFeel is off" : index != 0 ? null : !IsJabKind(held) ? "weapon kind is " + held : away ? "weapon is put away" : Ual2Sword.Active(held) ? "UAL2 sword set in play" : !Ready() ? "clip OwnJab not found (not imported?)" : null;
            if (why == null) return;
            skipLogged = true; Debug.Log("OWNJAB: skipped, " + why);
        }

        static bool? ready;
        public static bool Ready()
        {
            if (ready == null) ready = HumanoidBody.Clip(OwnJabTable.JabClip) != null;
            return ready.Value;
        }

        // The base move's copy that plays the jab (made once for each base move).
        static readonly Dictionary<Move, Move> made = new Dictionary<Move, Move>();
        public static Move Of(Move b)
        {
            if (b == null) return null;
            if (!made.TryGetValue(b, out var m))
            {
                m = b.Copy();
                m.name = "ownjab"; m.clip = OwnJabTable.JabClip; m.recClip = null; m.keyed = false; m.twoHanded = false; m.thrust = false; m.leftArm = false; m.second = null;
                m.light = true; m.aMax = Mathf.Min(m.aMax, OwnJabTable.TellMax); m.a = Mathf.Min(m.a, m.aMax);
                m.poseFrom = 0f; m.lunge *= OwnJabTable.LungeShare;                                            // the whole raise is played (the window starts where the hand starts out)
                made[b] = m;
            }
            return m;
        }

        public static bool IsOwn(Move m) => m != null && m.clip == OwnJabTable.JabClip && m.name == "ownjab";

        // The window of a move of the jab for a recovery of `recovery` seconds (BodyVisuals.PlayBlow).
        public static bool TryWindow(Move m, float recovery, out Vector3 w)
        {
            w = default;
            if (!IsOwn(m)) return false;
            var c = HumanoidBody.Clip(OwnJabTable.JabClip);
            if (c == null) return false;
            w = OwnJabTable.Window(c.length, recovery);
            return true;
        }
    }
}
