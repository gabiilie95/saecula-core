using System;
using Ancient.Rts;
using UnityEngine;

namespace Ancient.Core
{
    // What the shared footsteps (Footfalls) ask of their game: the sound itself, the ground, the leader's weight, whether a pack is on. Unset, the footsteps are silent.
    // Ancient Empires fills these in Rts/FootfallHostRts.cs; a game with no weight system leaves Heel and Load unset (every heel is then heard like a plain walker's).
    public static class FootfallHooks
    {
        public delegate void BodyLoad(HumanoidBody body, out float load, out float armour);
        public delegate void StepVoice(Vector3 at, StepGround ground, float volume, float pitch, float speed, float load, float armour);

        // A heel of `body` came down at `speed`: do what the game does for every heel (Ancient Empires: the leader's heel nods the camera) and say whether to go on (false: sound is off).
        public static Func<HumanoidBody, float, bool> Heel;
        // The load of the body carries (-1 for none) and the weight of its armour (-1 for none), for the game's own thud and pitch.
        public static BodyLoad Load;
        // Is the ground at (x, z) frozen water (the game plays its own tick there instead)?
        public static Func<float, float, bool> OnIce;
        // Which ground lies under a place (the road, a bridge's deck, the season, the rain).
        public static Func<Vector3, StepGround> Ground;
        // Play one heard heel: `volume` and `pitch` are the shared sums (pitch 0 = none asked); the game adds its own weight, picks its cue and plays it.
        public static StepVoice Voice;
    }
}
