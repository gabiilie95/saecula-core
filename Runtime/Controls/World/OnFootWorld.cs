using System;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // What the shared on-foot moves (LedgeProbe, TraverseMove, JumpClips, OnFootTraverser) ask of the game's world. Each hook is optional: a game with no terrain of its own (Subura's colliders only)
    // leaves them unset and the colliders answer alone. Ancient Empires sets them in Core/CoreHostRts.cs (its terrain's height, its water, its bridges' decks, its Combatants).
    public static class OnFootWorld
    {
        // What a ledge can be: not the "Ignore Raycast" layer (Ancient Empires' camera hulls are on it), not the interface layer.
        public const int ReachMask = ~((1 << 2) | (1 << 5));

        // The ground's height at (x, z) when no collider was hit (a terrain read from data); unset: unknown.
        public static Func<float, float, float> GroundHeight;
        // The water's depth at (x, z) in metres; unset: no water.
        public static Func<float, float, float> WaterDepth;
        // A bridge's deck at (x, z) (walked over the deepest water); unset: none.
        public static Func<float, float, bool> OnDeck;
        // A collider that is a person, not a wall (a man in the way is not climbed). Unset: only a CharacterController is a person.
        public static Func<Collider, bool> IsPerson;

        public static bool Person(Collider c) => IsPerson != null ? IsPerson(c) : c is CharacterController;
        public static float Water(float x, float z) => WaterDepth != null ? WaterDepth(x, z) : 0f;
        public static bool Deck(float x, float z) => OnDeck != null && OnDeck(x, z);

        // The height under (x, z) from the hook, or a ray down from `fromY` through the colliders (NaN when nothing is within `reach`).
        public static float HeightBelow(float x, float fromY, float z, float reach = 50f)
        {
            if (GroundHeight != null) return GroundHeight(x, z);
            return Physics.Raycast(new Vector3(x, fromY, z), Vector3.down, out var h, reach, ReachMask, QueryTriggerInteraction.Ignore) ? h.point.y : float.NaN;
        }
    }
}
