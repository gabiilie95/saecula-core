using System;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // Getting on and off the leader's horse takes a moment (leader animation pass, docs/plans/leader-mount-ease.md; owner decided 2026-12-07: eased in code, no clips, the horse no longer jumps to him).
    // Before: the key put him in the saddle in one frame (the thighs turned 55 to 72 degrees in a frame, audit run 2) and the horse that stood up to 3.5 m off vanished and appeared under him; getting
    // down put the horse 1.5 m to his right in the same frame. Now, with the switch on:
    //   * up: the horse walks the last steps to his side and turns to face his way (LeaderHorse.Present), he swings up onto it where it stands (he goes to the horse, the horse stays), the legs
    //     come astride in the second half of the climb;
    //   * down: the horse stays exactly where he rode it, he comes down on its near side and the legs come from astride in the first half.
    // The pure numbers are here (no engine); the leader's side is CommanderController.MountEase.cs, the horse's LeaderHorse.Present.cs, the legs HumanoidBody.RideSeat.cs.
    // A hurried dismount (swimming, a room, death) is at once, as before. ANCIENT_MOUNT_EASE=0: at once, as before.
    public static class LeaderMountEase
    {
        public static bool On = Switches.Bool("ANCIENT_MOUNT_EASE", true, false);          // on in play, off in a batch run unless 1 (the section `leadermount` reads him two frames after the key)

        public const float Side = 0.85f;            // he stands this far from the horse's middle, at its flank
        public const float UpSeconds = 0.85f;       // the climb
        public const float DownSeconds = 0.75f;     // the way down
        public const float Hop = 0.16f;             // his hips pass this far over the seat's height at the top of the swing
        public const float Lean = 16f;              // the trunk tips forward this many degrees in the middle of it
        public const float PresentWalk = 1.8f;      // the horse's pace to his side, m/s
        public const float PresentTurn = 200f;      // and its turn, degrees a second
        public const float PresentSeconds = 5f;     // after this he mounts it where it stands
        public const float PresentNear = 0.3f;      // from here it sidles onto the spot and squares up
        public const float HipSlew = 0.9f;          // a change of the pose under him reaches his hips this fast at most while he climbs, m/s
        public const float CancelMove = 0.6f;       // he walked off while it came: no mount

        public static float Clamp01(float t) => t < 0f ? 0f : t > 1f ? 1f : t;
        public static float Smooth(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>How far along the ground from where he stood to the horse (up), or from the horse to where he will stand (down): 0 to 1, eased at both ends.</summary>
        public static float Across(float t) => Smooth(t);

        /// <summary>His height over the ground as a share of the seat's rise (`rise` m), with the hop over the horse's back: up starts at 0 and ends at `rise`; down the reverse.</summary>
        public static float Height(float t, float rise, bool up)
        {
            t = Clamp01(t);
            float s = up ? Smooth(t / 0.8f) : 1f - Smooth((t - 0.2f) / 0.8f);          // (up: he is at the seat's height before he is over it; down: he slides off before he drops)
            return rise * s + Hop * (float)Math.Sin(Math.PI * t);
        }

        /// <summary>The share of the seat's leg pose: up, the legs come astride in the second half; down, they leave it in the first.</summary>
        public static float SeatW(float t, bool up) => up ? Smooth((t - 0.4f) / 0.6f) : 1f - Smooth(t / 0.55f);

        /// <summary>The trunk's forward tip in degrees.</summary>
        public static float LeanAt(float t) => Lean * (float)Math.Sin(Math.PI * Clamp01(t));

        /// <summary>Which flank he mounts from: the side of him the horse already stands on (+1 the horse is to his right, so he is at its left; -1 the other), so it never walks through him.</summary>
        public static int SideOf(float rightDot) => rightDot >= 0f ? 1 : -1;

        /// <summary>The horse's pace on its way to his side: the walk, held back while it faces away from the spot (`facing` = cosine of the angle to it), so it turns round rather than circling.</summary>
        public static float PresentSpeed(float facing, float dist) => dist <= PresentNear ? 0f : PresentWalk * Clamp01(facing);
    }
}
