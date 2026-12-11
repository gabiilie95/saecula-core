using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ancient.Rts
{
    // The on-foot stack's window on the game that runs it (docs/plans/body-seams.md; extraction step 1 of the shared package,
    // saecula-core Documentation~/EXTRACTION.md). HumanoidBody and the rules it reads ask the game ONLY through these: the land,
    // which colliders the feet and hands ignore, the leader on foot, the first-person eyes, the sounds of steps, the online lock.
    // Ancient Empires fills them at start (Rts/OnFootHostRts.cs); a game that fills nothing gets a flat world with no leader,
    // no first person and no sounds. This file names no type of the RTS game: it moves into the shared package as it is.
    // Off switch: none needed (no behaviour of its own; ANCIENT_ONFOOT_HOST=0 makes the Rts wiring leave the defaults, for tests).
    public static class OnFootHost
    {
        // ---- the world
        public static Func<bool> LandActive = () => false;                                  // Land.Active
        public static Func<float, float, float> LandHeight = (x, z) => 0f;                   // Land.Height
        public static Func<Collider, bool> FeetIgnore = c => false;                          // a tree's bole, a bridge's rail (CameraClear.IsTree, BridgeRail)
        public static Func<Collider, bool> IsCreature = c => false;                          // a man, a horse or a mule (a Combatant above the collider)
        public static Action<List<Vector3>> CollectPeople = list => { };                     // where the visible people stand (AnimLod's nearest)

        // ---- the people the body looks at
        public static Func<IOnFootLeader> Leader = () => null;                               // the leader on foot whose view this machine shows
        public static Func<Transform> PlayerHero = () => null;                               // the local player's hero, on foot or not

        // ---- the eyes (the first-person camera; null: no first person)
        public static IBodyEyes Eyes;

        // ---- the clips
        public static Func<string, Vector3> BlowWindow = clip => new Vector3(0f, 0.4f, 1f);       // a combat clip's window (from, contact, to): BodyVisuals.WindowOf

        // ---- the gear and the sounds
        public static Func<string, bool> IsShieldFace = name => false;                       // a renderer that is a shield's painted face (EquipRome.IsFace)
        public static Func<bool, float> GripAlong = left => left ? 0.62f : 0.62f;            // HumanoidDress.AlongOf
        public static Func<bool, float> GripDepth = left => 0.028f;                          // HumanoidDress.DepthOf
        public static Func<HumanoidBody, Component> ArmourOwner = b => null;                 // the man this body is (found once, kept by the body) ...
        public static Func<Component, string> ArmourStepSet = owner => null;                 // ... and "step.cloth", "step.lth" or "step.metal" by his armour now
        public static Action<HumanoidBody, float, float> Hoof;                               // a rider's horse: its hoofbeats (speed, dt)
        public static Action<HumanoidBody, float, float, float> FootPlanted;                 // a heel came down (phase before, now, speed)

        // ---- the match
        public static Func<bool> OnlineLocked = () => false;                                 // online or versus: local dials do not apply

        // The figure is this tall in its file relative to the game's people (HumanoidDress.HeightScale reads this).
        public const float DressHeightScale = 0.94f;
    }

    // What the body needs of the leader on foot (CommanderController in Ancient Empires).
    public interface IOnFootLeader
    {
        bool LeaderAlive { get; }
        bool isActiveAndEnabled { get; }
        Transform transform { get; }
        float Pace { get; }
        bool WeaponAway { get; }
        HumanoidBody Body { get; }
        void PlayAction(string clip, float seconds);
    }

    // What the body needs of the first-person camera (FirstPersonCamera, ThirdPersonCamera, FirstPersonHead in Ancient Empires).
    public interface IBodyEyes
    {
        bool Active { get; }
        bool ClearOn { get; }
        bool ArcsOn { get; }
        float Near { get; }
        float Pitch { get; }
        float Yaw { get; }
        float SwayYaw { get; }
        float SwayPitch { get; }
        bool IsEyesOf(HumanoidBody b);                                    // the rig is on this body
        bool Eyes(HumanoidBody b, out Vector3 eye, out Vector3 fwd);
        Vector3 EyeRaw();                                                 // the eye as the head puts it now, turned by the view's yaw
        void PostLens(Transform lens, HumanoidBody b, float dt);
    }

    // A load on the back (LoadRig): where it hangs and how far a slung shield under it pushes it out.
    public interface IBackLoad
    {
        float PlaneZ { get; }
        void Over(float depth);
    }

    // Something that poses the body after the animator (RagdollFall).
    public interface IBodyLatePose
    {
        void LatePose();
    }
}
