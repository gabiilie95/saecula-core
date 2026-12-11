using System;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // The leader gets on and off his horse with a filmed rider's motion (owner 2026-12-07: "Export the rider clips", from the Unreal pack he owns; Assets/ThirdParty/Hivemind, a tracked placeholder:
    // docs/placeholders.md). PURE: the names, the lengths and the path of the rider's hips read off the two clips (tools: Blender, 25 samples a clip), no engine.
    // The clips were made on the pack's own horse (seat 0.66 m over a standing man's hips, he stands 0.55 to 0.61 m from its middle); ours is another size, so the clip gives the POSE and the
    // SHAPE of the path (how far across, how far up, at each moment) and the game puts the hips on that path between where he stands and where our seat is (CommanderController.MountClip.cs).
    // The pack's dismounts are the same motions as its mounts: the way down plays the mount backwards.
    //   up:    [the horse at his flank] he turns to it (LeadIn, the clip's first frame comes in), the clip, then Tail: the clip gives way to the rider's own seat;
    //   down:  Tail first (the seat gives way to the clip's last frame), then the clip backwards; he is on foot when it ends.
    // ANCIENT_MOUNT_CLIP, on in play. Off, or the clips not there: the code-made mount (ANCIENT_MOUNT_EASE), as before.
    public static class LeaderMountClip
    {
        public static bool On = Switches.Bool("ANCIENT_MOUNT_CLIP", true, false);

        public const string Folder = "HorseRider";
        public const string Left = "A_Rider_MountUP_Left", Right = "A_Rider_MountUP_Right";          // (from the horse's left, from its right)
        public static readonly string[] All = { Left, Right };
        public const float LeftSeconds = 1.883f, RightSeconds = 1.625f;          // the clips' own lengths
        public const float Speed = 1.25f;           // played this much faster
        public const float LeadIn = 0.2f;           // standing, the clip's first frame comes in before he climbs
        public const float Tail = 0.3f;             // the clip and the rider's own seat change over

        public static bool Has(string clip) => clip == Left || clip == Right;
        public static string ClipFor(bool fromLeft) => fromLeft ? Left : Right;
        public static float ClipSeconds(bool fromLeft) => (fromLeft ? LeftSeconds : RightSeconds) / Speed;
        /// <summary>The whole way up, or down, in seconds (the lead-in on the ground before the way up is not in it).</summary>
        public static float TotalSeconds(bool fromLeft) => ClipSeconds(fromLeft) + Tail;

        // The hips through each clip, 25 samples evenly from its start to its end. Across: 1 where he stands, 0 over the horse's middle (over 1: he leans out before he swings up).
        // Up: 0 at a standing man's hips, 1 in the seat (over 1: the hop over the horse's back).
        static readonly float[] LeftAcross = { 1.000f, 1.043f, 1.140f, 1.246f, 1.315f, 1.344f, 1.351f, 1.324f, 1.220f, 1.120f, 1.108f, 1.150f, 1.048f, 0.867f, 0.683f, 0.531f, 0.399f, 0.292f, 0.210f, 0.141f, 0.086f, 0.042f, 0.015f, 0.002f, 0.000f };
        static readonly float[] LeftUp = { 0.000f, -0.005f, -0.017f, -0.031f, -0.041f, -0.051f, -0.057f, -0.027f, 0.121f, 0.331f, 0.571f, 0.894f, 1.049f, 1.113f, 1.150f, 1.145f, 1.108f, 1.073f, 1.050f, 1.031f, 1.016f, 1.006f, 1.002f, 1.000f, 1.000f };
        static readonly float[] RightAcross = { 1.000f, 1.016f, 1.050f, 1.088f, 1.109f, 1.085f, 0.994f, 0.897f, 0.844f, 0.823f, 0.755f, 0.663f, 0.599f, 0.507f, 0.312f, 0.226f, 0.178f, 0.084f, -0.022f, -0.079f, -0.076f, -0.064f, -0.047f, -0.021f, 0.000f };
        static readonly float[] RightUp = { 0.000f, 0.001f, 0.002f, 0.004f, 0.005f, 0.064f, 0.280f, 0.535f, 0.767f, 0.957f, 1.002f, 1.011f, 1.040f, 1.058f, 1.039f, 1.033f, 1.030f, 1.019f, 1.005f, 0.996f, 1.000f, 1.009f, 1.020f, 1.017f, 1.000f };

        static float Sample(float[] a, float u)
        {
            u = LeaderMountEase.Clamp01(u) * (a.Length - 1);
            int i = (int)u; if (i >= a.Length - 1) return a[a.Length - 1];
            return a[i] + (a[i + 1] - a[i]) * (u - i);
        }
        /// <summary>How far from the horse's middle his hips are, as a share of where he stands (`u`: 0 to 1 through the clip).</summary>
        public static float Across(bool fromLeft, float u) => Sample(fromLeft ? LeftAcross : RightAcross, u);
        /// <summary>How high his hips are, as a share of the rise from a standing man's hips to the seat.</summary>
        public static float Up(bool fromLeft, float u) => Sample(fromLeft ? LeftUp : RightUp, u);

        /// <summary>Where in the clip he is (0 its start, on the ground; 1 its end, in the seat), `seconds` into the way up or down.</summary>
        public static float ClipAt(float seconds, bool fromLeft, bool up)
        {
            float c = ClipSeconds(fromLeft);
            return up ? LeaderMountEase.Clamp01(seconds / c) : 1f - LeaderMountEase.Clamp01((seconds - Tail) / c);
        }
        /// <summary>The share of the rider's own seat (legs, the back's bob): none through the clip, all of it at the saddle end of the tail.</summary>
        public static float SeatShare(float seconds, bool fromLeft, bool up)
            => up ? LeaderMountEase.Smooth((seconds - ClipSeconds(fromLeft)) / Tail) : 1f - LeaderMountEase.Smooth(seconds / Tail);
    }
}
