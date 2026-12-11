using System.Collections.Generic;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The firearm and bayonet clips of the Gunpowder and Musket ages (docs/GUNPOWDER_AGES.md section 10): Mixamo downloads kept in a Resources folder of their own beside the other
    // Mixamo clips (Assets/ThirdParty/Mixamo/Resources/MixamoGuns/<name>.fbx, private repository only, see THIRD_PARTY.md). They are imported and registered, nothing plays them yet:
    // no unit, animator state or move uses a name below. A later task looks one up with `HumanoidBody.Clip(GunClips.FiringRifle)` (or `GunClips.Get`).
    // They are NOT loaded with the other Mixamo clips when the first body is made (5.7 MB of animation data, tens of milliseconds, in a game where nobody carries a firearm):
    // `Ensure()` loads the folder once into the same lookup, and `HumanoidBody.Clip(name)` calls it the first time it is asked for a name that lives there, so a user of a clip
    // only asks for it by name. A game that wants no hitch at the first musketeer calls `Ensure()` ahead (the match start or the age arrival), not mid-fight.
    // Stab_Bayonet is the one name of the table that is not in the folder: it is the older file in Mixamo/ (the spear thrusts use it), loaded as ever.
    // Imported as the other Mixamo clips are (Humanoid, the clip named after its file, height and turning baked into the pose, the travel left in the root which the
    // game ignores); the clips marked `loop` also carry the loop flag (Editor/ThirdPartyImport.cs asks `IsLoop`).
    // The rifle is held about 50 degrees to the LEFT of the body's forward in the Basic Shooter clips (the shooter's stance: about 25 in the rifle run, 65 to 70 in the strafes; measured from the
    // right hand to the left hand on the game's bodies), so a user of the clips turns the body towards its mark as `BowRig` turns the archers. The Pro Rifle clips (the aiming idle, the eight
    // walks and eight runs, the six deaths) are in section 10.1 of the doc with their own numbers.
    public static class GunClips
    {
        public const string FiringRifle = "Rifle_Fire";                 // the recoil: nine frames
        public const string Reloading = "Rifle_Reload";                 // a hundred frames; the game's reload time is its own number (AmmoTuning), the clip is played faster or in part
        public const string AimIdle = "Rifle_AimIdle";                  // the rifle at the shoulder, breathing
        public const string Run = "Rifle_Run";
        public const string Walk = "Rifle_Walk";
        public const string StrafeLeft = "Rifle_StrafeLeft";            // at a walk
        public const string StrafeRight = "Rifle_StrafeRight";
        public const string RunStrafeLeft = "Rifle_RunStrafeLeft";      // at a run
        public const string RunStrafeRight = "Rifle_RunStrafeRight";
        public const string TossGrenade = "Rifle_TossGrenade";          // a hand grenade, for the later grenadier
        public const string Hit = "Rifle_Hit";                          // a reaction to a wound with the rifle in the hands
        public const string BayonetStab = "Stab_Bayonet";               // the owner's staged Bayonet_Stab is the same animation as the Stab_Bayonet already in the project: this name is that clip
        public const string SlashAdvance = "Slash_Advance";             // a slash with a step forward: dragoons, officers
        public const string RiflePunch = "Rifle_Punch";                 // the butt stroke

        // From the Pro Rifle Pack (added by feature/gunpowder-clips-2). The walks and runs go the way their (Mixamo) name says.
        public const string IdleAiming = "Rifle_IdleAiming";            // another aiming idle (2.1 s; not Rifle_AimIdle of the Basic pack, 3.07 s)
        public const string WalkForward = "Rifle_WalkForward";
        public const string WalkForwardLeft = "Rifle_WalkForwardLeft";
        public const string WalkForwardRight = "Rifle_WalkForwardRight";
        public const string WalkLeft = "Rifle_WalkLeft";
        public const string WalkRight = "Rifle_WalkRight";
        public const string WalkBackward = "Rifle_WalkBackward";
        public const string WalkBackwardLeft = "Rifle_WalkBackwardLeft";
        public const string WalkBackwardRight = "Rifle_WalkBackwardRight";
        public const string RunForward = "Rifle_RunForward";
        public const string RunForwardLeft = "Rifle_RunForwardLeft";
        public const string RunForwardRight = "Rifle_RunForwardRight";
        public const string RunLeft = "Rifle_RunLeft";
        public const string RunRight = "Rifle_RunRight";
        public const string RunBackward = "Rifle_RunBackward";
        public const string RunBackwardLeft = "Rifle_RunBackwardLeft";
        public const string RunBackwardRight = "Rifle_RunBackwardRight";
        public const string DeathFront = "Rifle_DeathFront";            // shot from the front
        public const string DeathBack = "Rifle_DeathBack";
        public const string DeathRight = "Rifle_DeathRight";
        public const string DeathFrontHead = "Rifle_DeathFrontHead";    // a headshot from the front
        public const string DeathBackHead = "Rifle_DeathBackHead";
        public const string DeathCrouchHead = "Rifle_DeathCrouchHead";  // a headshot from the front, crouching

        // The Resources folder of the lazy clips (the other Mixamo clips are in "Mixamo": Resources.LoadAll("Mixamo") does not reach this one).
        public const string Folder = "MixamoGuns";

        public struct Info
        {
            public string name;
            public float seconds;       // the clip's length as Mixamo made it (30 frames a second)
            public bool loop;
            public bool down;           // the body ends on the ground (a death): its hips go low
            public float heading;       // the way a walk, run or strafe is named to travel, in degrees from where the rifle points (0 ahead, 90 to the right, 180 back), or NoHeading
            public Info(string name, float seconds, bool loop, bool down = false, float heading = NoHeading) { this.name = name; this.seconds = seconds; this.loop = loop; this.down = down; this.heading = heading; }
        }
        public const float NoHeading = float.NaN;

        // The clips and the length each is expected to have (the smoke section `gunclips` checks the import against this table).
        public static readonly Info[] All =
        {
            new Info(FiringRifle, 8f / 30f, false),
            new Info(Reloading, 99f / 30f, false),
            new Info(AimIdle, 92f / 30f, true),
            new Info(Run, 21f / 30f, true, false, 0f),
            new Info(Walk, 41f / 30f, true, false, 0f),
            new Info(StrafeLeft, 29f / 30f, true, false, -90f),
            new Info(StrafeRight, 43f / 30f, true, false, 90f),
            new Info(RunStrafeLeft, 16f / 30f, true, false, -90f),
            new Info(RunStrafeRight, 20f / 30f, true, false, 90f),
            new Info(TossGrenade, 96f / 30f, false),
            new Info(Hit, 13f / 30f, false),
            new Info(BayonetStab, 98f / 30f, false),
            new Info(SlashAdvance, 75f / 30f, false),
            new Info(RiflePunch, 83f / 30f, false),
            // the Pro Rifle Pack
            new Info(IdleAiming, 63f / 30f, true),
            new Info(WalkForward, 30f / 30f, true, false, 0f),
            new Info(WalkForwardRight, 30f / 30f, true, false, 45f),
            new Info(WalkRight, 30f / 30f, true, false, 90f),
            new Info(WalkBackwardRight, 30f / 30f, true, false, 135f),
            new Info(WalkBackward, 29f / 30f, true, false, 180f),
            new Info(WalkBackwardLeft, 30f / 30f, true, false, -135f),
            new Info(WalkLeft, 30f / 30f, true, false, -90f),
            new Info(WalkForwardLeft, 30f / 30f, true, false, -45f),
            new Info(RunForward, 15f / 30f, true, false, 0f),
            new Info(RunForwardRight, 15f / 30f, true, false, 45f),
            new Info(RunRight, 15f / 30f, true, false, 90f),
            new Info(RunBackwardRight, 15f / 30f, true, false, 135f),
            new Info(RunBackward, 15f / 30f, true, false, 180f),
            new Info(RunBackwardLeft, 15f / 30f, true, false, -135f),
            new Info(RunLeft, 15f / 30f, true, false, -90f),
            new Info(RunForwardLeft, 15f / 30f, true, false, -45f),
            new Info(DeathFront, 103f / 30f, false, true),
            new Info(DeathBack, 89f / 30f, false, true),
            new Info(DeathRight, 99f / 30f, false, true),
            new Info(DeathFrontHead, 85f / 30f, false, true),
            new Info(DeathBackHead, 111f / 30f, false, true),
            new Info(DeathCrouchHead, 57f / 30f, false, true),
        };

        // Does this clip loop (the importer sets the flag from it)?
        public static bool IsLoop(string clipName)
        {
            foreach (var i in All) if (i.name == clipName) return i.loop;
            return false;
        }

        public static AnimationClip Get(string clipName) => HumanoidBody.Clip(clipName);

        static HashSet<string> inFolder;

        // Is this a clip of the lazy folder (a name of the table other than the older Stab_Bayonet)? The lookup asks only when a name is not found.
        public static bool InGunFolder(string clipName)
        {
            if (inFolder == null)
            {
                inFolder = new HashSet<string>();
                foreach (var i in All) if (i.name != BayonetStab) inFolder.Add(i.name);
            }
            return inFolder.Contains(clipName);
        }

        public static bool Loaded { get; private set; }
        public static int Loads { get; private set; }               // how many times the folder was read (once; the smoke section checks)

        // Loads the folder into the lookup of HumanoidBody.Clip once (about 55 ms in the editor, the first time only; later calls return at once).
        public static void Ensure()
        {
            if (Loaded) return;
            Loaded = true;
            Loads++;
            using (CoreWatch.Watch("load the gun animations", 40)) HumanoidBody.AddClips(Folder);
        }

#if UNITY_EDITOR
        // Back to the state before the first firearm clip was asked for (the smoke section `gunclips` checks the lazy load from there).
        internal static void ForgetForTests()
        {
            var names = new List<string>();
            foreach (var i in All) if (InGunFolder(i.name)) names.Add(i.name);
            HumanoidBody.ForgetClips(names);
            Loaded = false;
            Loads = 0;
        }
#endif

        // The clips of the table that are not in the project.
        public static List<string> Missing()
        {
            var missing = new List<string>();
            foreach (var i in All) if (HumanoidBody.Clip(i.name) == null) missing.Add(i.name);
            return missing;
        }
    }
}
