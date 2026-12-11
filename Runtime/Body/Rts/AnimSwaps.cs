using System.Collections.Generic;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The easy swaps of clips from the packs the owner already has (docs/plans, the survey of 2026-11-21): the crossbow's shot and reload from the Mixamo rifle clips, the formal walk of guards,
    // officers and priests, a nod and a shake of the head, the archers' quick volley, the kneel and the dressing of a man who raises a fallen one, and the leader's vault, drop and step. Each
    // place keeps its old path and takes the new clip only while `On` (ANCIENT_PACK_SWAPS: on in the game, off in a batch run unless it is 1, so the older smoke sections still see the old clips).
    // Animation is local to a machine: nothing here is saved or sent.
    public static class AnimSwaps
    {
        public static bool On = Switches.Bool("ANCIENT_PACK_SWAPS", true, false);

        // The clips, by the name the body knows them (HumanoidBody.Clip).
        public const string CrossbowFire = "Rifle_Fire", CrossbowReload = "Rifle_Reload", CrossbowAim = "Rifle_AimIdle";          // (Mixamo guns, Rts/GunClips.cs)
        public const string FormalWalk = "Walk_Formal_Loop";                                                                        // (Quaternius library 1)
        public const string Nod = "Yes", Shake = "Idle_No_Loop", Volley = "Bow_RapidShoot_Loop", DropDown = "GetOffWall_2m", StepUp = "StepUp";          // (library 2)
        public const string KneelFix = "Fixing_Kneeling", Dressing = "Bandage_Loop";
        public const string Vault = "SafetyVault", Roll = "Ninja1_Combat_Forward_Roll_v1";                                         // (library 2's source, the demo pack: only when imported)

        // ---- Part B: Mobility Pro clips through the MoCap set (Rts/HumanoidBody.MocapSet.cs; the files are in Assets/ThirdParty/MocapOnline): the leader's eight-way sneak, the stand-to-crouch and back, the talkers' conversation
        // loops and a death that falls the way the blow came. They need the set on as well as the switch.
        public static bool Mocap => On && MocapSet.Active;
        const string MobP = "MOB1_";
        static readonly string[] SneakNames = { "F", "FR", "R", "BR_BkPd", "B", "BL_BkPd", "L", "FL" };
        static readonly float[] SneakHeadings = { 0f, 30f, 55f, 155f, 180f, -155f, -50f, -30f };          // (the way each loop travels against the way he faces: the walk ring's, the crouch loops are the same family)
        public const string ToCrouch = MobP + "Stand_Relaxed_To_Crouch_IPC", FromCrouch = MobP + "Crouch_To_Stand_Relaxed_IPC";
        public static string SneakClip(int dir) => MobP + "CrouchWalk_" + SneakNames[dir] + "_Loop_IPC";
        public static IEnumerable<string> SneakClips() { for (int i = 0; i < 8; i++) yield return SneakClip(i); }
        public static bool IsTransition(string clip) => clip == ToCrouch || clip == FromCrouch;
        public static bool IsSneak(string clip) { for (int i = 0; i < 8; i++) if (SneakClip(i) == clip) return true; return false; }
        // The loop for a way of going: the eight directions by the angle (degrees, 0 ahead, to the right positive) between the way he goes and the way he faces; the one he is in is kept inside 14 degrees of its own heading.
        public static int SneakDir(float angle, int current)
        {
            if (current >= 0 && Mathf.Abs(Mathf.DeltaAngle(angle, SneakHeadings[current])) < 14f) return current;
            int best = 0; float bd = 999f;
            for (int i = 0; i < 8; i++) { float d = Mathf.Abs(Mathf.DeltaAngle(angle, SneakHeadings[i])); if (d < bd) { bd = d; best = i; } }
            return best;
        }
        // The Mobility Pro death for a blow travelling along `blow` (flat) at a body facing `forward`: a blow from behind throws him forward (Death_F falls on its face: judged by where the head goes, smoke ANIMSW2 and the pictures), from the front back (B), a blow travelling to his right throws him right (R), to his left, left (L).
        public static string DeathFor(Vector3 forward, Vector3 blow)
        {
            forward.y = 0f; blow.y = 0f;
            if (forward.sqrMagnitude < 1e-4f || blow.sqrMagnitude < 1e-4f) return null;
            forward.Normalize(); blow.Normalize();
            float along = Vector3.Dot(blow, forward), side = Vector3.Dot(blow, Vector3.Cross(Vector3.up, forward));
            if (Mathf.Abs(along) >= Mathf.Abs(side)) return along > 0f ? MocapSet.Deaths[0] : MocapSet.Deaths[1];
            return side > 0f ? MocapSet.Deaths[3] : MocapSet.Deaths[2];
        }
        public static string TalkFor(uint seed) => MocapSet.Talks[(int)(IdleRoles.Unit(seed, 77) * MocapSet.Talks.Length) % MocapSet.Talks.Length];
        // The names the set's file list and action layers need for these.
        public static void AddMocapFiles(HashSet<string> files, HashSet<string> whole)
        {
            foreach (var n in SneakClips()) { files.Add(n); whole.Add(n); }
            files.Add(ToCrouch); files.Add(FromCrouch); whole.Add(ToCrouch); whole.Add(FromCrouch);
        }

        // A man fires faster than this (seconds between shots) and the quick volley's clip is his.
        public const float QuickCooldown = 1.1f;

        // Clips that join every body's action layers when the switch is on (listed without loading). Yes, Bandage_Loop and the others of library 2 are listed by Ual2Clips already or here.
        static readonly string[] Actions = { CrossbowFire, CrossbowReload, CrossbowAim, Nod, Shake, Volley, KneelFix, Dressing, DropDown, StepUp, Vault };
        // Those among them that stand on their own feet (the whole-body layer).
        static readonly string[] Whole = { KneelFix, DropDown, StepUp, Vault };

        // The one clip of library 2's source that the trimmed file does not have (a second small export, tools/blender/ual2_trim_export.py ... SafetyVault): read the first time it is asked for, as the other libraries are.
        public const string MovesFolder = "Quaternius/Animations/AnimationLibrary2_Unity_Moves";
        public static bool Has(string clipName) => On && clipName == Vault;
        public static bool MovesLoaded { get; private set; }
        public static void EnsureMoves()
        {
            if (MovesLoaded) return;
            MovesLoaded = true;
            HumanoidBody.AddClips(MovesFolder);
        }

        public static void AddActions(List<string> all)
        {
            if (!On) return;
            foreach (var n in Actions) if (!all.Contains(n)) all.Add(n);
            if (MocapSet.Active) { foreach (var n in SneakClips()) if (!all.Contains(n)) all.Add(n); all.Add(ToCrouch); all.Add(FromCrouch); }
        }

        static HashSet<string> whole;
        public static bool WholeBody(string clip)
        {
            if (!On) return false;
            if (IsTransition(clip) || IsSneak(clip)) return true;
            if (whole == null) whole = new HashSet<string>(Whole);
            return whole.Contains(clip);
        }
    }
}
