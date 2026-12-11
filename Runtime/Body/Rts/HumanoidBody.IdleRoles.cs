using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // The body's part of the idle picks (Rts/IdleRoles.cs): which standing loop the civil stance rests in, and which variants it plays now and then. BodyVisuals names the role and the unit's number once the body is dressed
    // (BodyVisuals.IdleRole); until then, and for bodies nobody names, it is Loco_Idle and the old random variants.
    public partial class HumanoidBody
    {
        public IdleRole idleRole = IdleRole.CivilMan;
        bool idleRoleSet, idleBaseOn;
        int idleCount;                                          // variants played so far (which of the role's list comes next)
        public string IdleBaseName => loops != null && stanceLoops != null ? loops[stanceLoops[0, 0]].name : null;
        public bool IdleRoleSet => idleRoleSet;

        // The seed of this body's idles: the unit's number once it has one, else the order the body was made in (not shared between machines, but only until the number is known).
        uint IdleSeed
        {
            get
            {
                if (idleWho != 0) return idleWho;
                if (ownSeed == 0) ownSeed = ++bodiesMade;
                return ownSeed;
            }
        }

        // Names the role and the unit's number (0: none yet). Changes the civil stance's standing loop for the base picked from them; the same call with the same values again does nothing.
        public void SetIdleRole(IdleRole role, uint who)
        {
            if (loops == null || stanceLoops == null) return;
            bool picks = IdleRoles.On;
            if (idleRoleSet && role == idleRole && who == idleWho && picks == idleBaseOn) return;
            bool reseed = who != idleWho;
            idleRole = role; idleWho = who; idleRoleSet = true; idleBaseOn = picks;
            if (reseed) { lifeStarted = false; idleCount = 0; nextIdleAt = -1f; }
            string pick = picks ? (FolkBase(role) ?? IdleRoles.BaseFor(role, IdleSeed)) : (Clip("Loco_Idle") != null ? "Loco_Idle" : null);          // (the switch off, or turned off later: the old single idle)
            if (pick == null) return;
            SwapIdleLoop(stanceLoops[0, 0], pick);
        }

        // The playable of an idle loop replaced by another clip's, at its weight and at a moment of its own (a body made before the number was known has stood for a frame or two in the old one).
        void SwapIdleLoop(int slot, string clipName)
        {
            var l = loops[slot];
            if (l.name == clipName || l.moving) return;
            var clip = Clip(clipName);
            if (clip == null) return;
            graph.Disconnect(loco, slot);
            l.p.Destroy();
            l.p = AnimationClipPlayable.Create(graph, clip);
            l.p.SetApplyFootIK(LoopIk);
            l.p.SetTime(IdleRoles.Unit(IdleSeed, 23) * clip.length);
            graph.Connect(l.p, 0, loco, slot);
            loco.SetInputWeight(slot, l.weight);
            l.name = clipName; l.length = clip.length;
        }
    }
}
