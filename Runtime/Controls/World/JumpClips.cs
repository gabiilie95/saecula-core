using Ancient.Rts;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // The jump on the MoCap Online clips (moved from Ancient Empires' CommanderController.MocapJump into Saecula Core 0.23.0, the same choices and times; ANCIENT_MOCAP_SET). The controller carries the body
    // (its own jump speed and gravity); this only picks and times the pose. Running (over 1.5 m/s): the jogging jump in three parts for the foot he leaves on, forward, or to the side when he goes more than
    // 60 degrees off the way he faces: the takeoff at the push, the air loop held while he is off the ground, the landing on touchdown (or MocapSet.LandLead seconds before it, predicted). Standing: the hop.
    public sealed class JumpClips
    {
        public int Phase;                    // 0 none, 1 takeoff, 2 air, 3 landing
        float at, took;
        public float LandUntil;              // the landing clip plays until then (the caller halves its own landing bow meanwhile)
        string air, land;

        // The plain jump when the set does not take it (moved from Ancient Empires' BodyVisuals.PlayJump, same sums): the Mixamo jump plays from just before its takeoff to just after its landing, timed so
        // its feet leave and meet the ground with the controller's (`airTime` seconds off the ground), its own rise taken out (the hips stay where they are; the legs tuck up under them). No clip: a roll.
        static readonly Vector3 PlainWindow = new Vector3(0.33f, 0.35f, 0.68f);       // from, takeoff, to (fractions of Loco_Jump)
        const float PlainLanding = 0.60f;
        public static void Plain(HumanoidBody body, float airTime)
        {
            if (body == null) return;
            var clip = HumanoidBody.Clip("Loco_Jump");
            if (clip == null) { body.Play("Roll", 0.6f); return; }
            float speed = (PlainLanding - PlainWindow.y) * clip.length / Mathf.Max(0.2f, airTime);
            float length = (PlainWindow.z - PlainWindow.x) * clip.length / speed;
            body.PlayInPlace("Loco_Jump", length, PlainWindow.x, PlainWindow.z);
        }

        // Why the set did not take a jump, for Player.log (once per jump).
        static bool Skipped(string why) { Debug.Log("MOCAPJUMP: skipped, " + why); return false; }

        // At the push: true when the set's clips took the jump. `velocity` flat, `forward` his facing, `airTime` the jump's seconds in the air on the level, `now` the clock.
        public bool Begin(HumanoidBody body, Vector3 velocity, Vector3 forward, float airTime, float now)
        {
            if (!MocapSet.Active) return false;          // (the set is off: the old jump, nothing to say)
            if (body == null) return Skipped("no body");
            Vector3 v = velocity; v.y = 0f;
            float sp = v.magnitude;
            Phase = 0; LandUntil = 0f;
            float ang = Vector3.SignedAngle(forward, v, Vector3.up);
            string gait = sp < 1.5f ? "S" : Mathf.Abs(ang) > 60f && Mathf.Abs(ang) < 120f ? (ang > 0f ? "R" : "L") : "F";
            bool leftPlanted = Mathf.Repeat(body.StepPhase, 1f) < 0.5f;
            string foot = leftPlanted == MocapSet.LuWhenLeftPlanted ? "LU" : "RU";
            string start = gait == "S" ? MocapSet.StandJump("Start") : MocapSet.JumpClip(gait, foot, "Start"), a = gait == "S" ? MocapSet.StandJump("Air") : MocapSet.JumpClip(gait, foot, "Air"), l = gait == "S" ? MocapSet.StandJump("Land") : MocapSet.JumpClip(gait, foot, "Land");
            var sc = HumanoidBody.Clip(start);
            if (sc == null) return Skipped("clip not loaded: " + start);
            if (HumanoidBody.Clip(a) == null) return Skipped("clip not loaded: " + a);
            if (HumanoidBody.Clip(l) == null) return Skipped("clip not loaded: " + l);
            float secs = Mathf.Min(sc.length, Mathf.Max(0.15f, airTime * 0.4f));          // (the takeoff is played to the speed of the push: the controller is already rising)
            if (!body.PlayJumpStart(start, secs)) return Skipped("the action layer refused " + start);
            Phase = 1; at = now + secs; land = l; air = a; took = now;
            Debug.Log("MOCAPJUMP: takeoff " + start + " / air " + a + " / land " + l + " (speed " + sp.ToString("0.0") + ", air " + airTime.ToString("0.00") + " s)");
            return true;
        }

        // True when the next Tick (same arguments) reads the height over the ground: in the air phase (or entering it this frame), falling, not yet touched down.
        public bool WantsHeight(bool grounded, float verticalSpeed, float now) => (Phase == 2 || (Phase == 1 && now >= at)) && verticalSpeed < 0f && !(grounded && verticalSpeed <= 0.5f && now >= took + 0.2f);

        // Every frame before the jump key is read. `stop`: the jump is over whatever it was (dead, on a ladder, climbing, swimming). `grounded`: the controller is on the ground (enabled and grounded).
        // `height`: metres over the ground below him (NaN when unknown; asked only when WantsHeight). `gravity`: metres a second squared, positive.
        public void Tick(HumanoidBody body, bool stop, bool grounded, float verticalSpeed, float height, float gravity, float now)
        {
            if (Phase == 0) return;
            if (body == null || stop) { Phase = 0; body?.JumpRelease(0.2f); return; }
            bool down = grounded && verticalSpeed <= 0.5f && now >= took + 0.2f;          // (touched down: not the first frames of the push, when the controller may still say grounded)
            if (Phase == 1 && now >= at)
            {
                if (!down) body.PlayAirLoop(air);
                Phase = 2;
            }
            bool soon = false;          // the landing clip starts in the air (MocapSet.LandLead): played that long before the predicted touchdown, from the height over the ground and the fall's speed
            if (Phase == 2 && !down && verticalSpeed < 0f)
            {
                float h = height, sFall = -verticalSpeed;
                if (h > 0f) soon = (-sFall + Mathf.Sqrt(sFall * sFall + 2f * gravity * h)) / gravity <= MocapSet.LandLead;
            }
            if (Phase == 2 && (down || soon))
            {
                var clip = HumanoidBody.Clip(land);
                float secs = clip != null ? Mathf.Min(clip.length, 0.5f) : 0.3f;
                body.PlayInPlace(land, secs, 0f, 1f);
                LandUntil = now + secs; Phase = 3; at = now + secs;
            }
            else if (Phase == 3 && now >= at) Phase = 0;
        }
    }
}
