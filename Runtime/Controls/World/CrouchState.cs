using Ancient.Rts;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // The crouch on foot (moved from Ancient Empires' CommanderController.Traversal and .AnimSwaps into Saecula Core 0.23.0, the same body calls in the same order): whether he crouches, the clips that take
    // him down and up (the Mobility Pack's stand-to-crouch and back, with the MoCap set: AnimSwaps.Mocap), the idle crouch standing and the creep on the move (eight sneak loops by the way he goes against
    // the way he faces, with the MoCap set). The caller reads its own key (FounderButtons.Crouch), decides when a sprint or a roll stands him up, slows its own pace (TraversalRules.CrouchSpeedMult) and
    // sinks its own camera (TraversalRules.EaseDrop).
    public sealed class CrouchState
    {
        public bool On { get; private set; }
        public string Clip;                         // the loop the crouch plays now (null: none yet)
        public int SneakDir = -1;                   // the sneak loop's way (AnimSwaps.SneakDir), -1 for none
        public bool Leaving;                        // the stand-up clip is playing (the pose is not ended over it)
        public string SneakNow => SneakDir >= 0 ? AnimSwaps.SneakClip(SneakDir) : null;

        // Crouch or stand. True when it changed.
        public bool Set(bool on, HumanoidBody body)
        {
            if (On == on) return false;
            On = on;
            if (AnimSwaps.Mocap) Ends(on, body);          // (the stand-to-crouch and back)
            if (!on) { if (body != null && Clip != null && !(AnimSwaps.Mocap && Leaving)) body.PoseEnd(0.35f); Clip = null; SneakDir = -1; }
            return true;
        }

        void Ends(bool on, HumanoidBody body)
        {
            Leaving = false;
            if (body == null) return;
            string name = on ? AnimSwaps.ToCrouch : AnimSwaps.FromCrouch;
            var clip = HumanoidBody.Clip(name);
            if (clip == null) return;
            if (!on && (Clip == null || !body.InPose)) return;
            if (body.Play(name, Mathf.Min(clip.length, 0.9f), false, 0f, 1f)) Leaving = !on;
        }

        // The sneak loop for a creep at `velocity` (flat) by a man facing `forward`.
        string SneakWant(string plain, Vector3 velocity, Vector3 forward)
        {
            if (plain != "Crouch_Fwd_Loop") { SneakDir = -1; return "Crouch_Idle_Loop"; }
            Vector3 vel = velocity; vel.y = 0f;
            float ang = vel.sqrMagnitude > 0.01f ? Vector3.SignedAngle(forward, vel, Vector3.up) : 0f;
            SneakDir = AnimSwaps.SneakDir(ang, SneakDir);
            return AnimSwaps.SneakClip(SneakDir);
        }

        // Every frame (late, after the walk) with the frame's pace `v` (metres a second), the velocity and the facing: the crouch's pose, the idle crouch standing still and the creeping loop on the move.
        public void Pose(HumanoidBody body, float v, Vector3 velocity, Vector3 forward)
        {
            if (body == null) return;
            if (!On) return;
            string want = (Clip == "Crouch_Fwd_Loop" ? v > 0.3f : v > 0.7f) ? "Crouch_Fwd_Loop" : "Crouch_Idle_Loop";
            if (AnimSwaps.Mocap) want = SneakWant(want, velocity, forward);          // (the eight-way sneak of the Mobility Pack)
            bool mine = body.InPose && body.PoseClip == Clip;
            if (mine && want == Clip) return;
            if (body.Acting && !mine) return;                                // a blow, a stroke or a drink is playing: the pose comes back after
            if (body.PoseLoopMoving(want)) Clip = want;
        }
    }
}
