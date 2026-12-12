using Ancient.Data;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // What OnFootFighter asks of the game about the man who fights (Saecula Core 0.28.0; Subura's walker answers it, Ancient Empires' leader keeps its own controller for now and shares the rules:
    // MoveSet, ComboChain, MeleeFeel, BlowTempo, CombatTuning, LeaderPunch, BlowClips). Nothing here knows the game's soldiers, teams or wounds: the game finds and hurts its own foes.
    public interface IOnFootFighter
    {
        WeaponKind Weapon { get; }            // in hand; WeaponKind.None: the fists
        FactionId People { get; }             // whose moves (a people's own finisher)
        float AttackCooldown { get; }         // the swing time the move table scales by (Ancient Empires' Consul with the short sword: 0.54)
        float Reach { get; }                  // metres the weapon reaches from his middle (a blow's move adds its own)
        float BaseDamage { get; }             // a light blow of 1 is this much
        bool Spend(float wind);               // takes the wind for a move; false: not enough (the move is not made)
        // The foe nearest his aim: within `range` metres and `cone` degrees of `yaw`. False: none.
        bool Foe(Vector3 from, float yaw, float range, float cone, out Vector3 at);
        // The blow lands: every foe within `range` and in front (cosine at least `minDot`) is struck. Returns how many.
        int Strike(Vector3 from, Vector3 forward, float range, float minDot, float damage, float knock, float stagger, bool heavy);
    }
}
