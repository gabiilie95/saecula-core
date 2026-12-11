using UnityEngine;

namespace Ancient.Rts
{
    // A stop on its feet. The motor stops a body dead, and the legs blend from the stride into the standing pose in a fifth of a second: the foot that was planted in the
    // stride (behind or ahead of where the stance has it) glides along the ground to its place under the body, 20 to 90 cm in all (AnimationLab's startstop section). A man
    // who stops keeps the foot that is down where it is, brings the other up to it, and then steps the first to its place (a short step, lifted off the ground). Each foot that
    // was planted when the body stopped is held at its place (a two-bone solve on the leg, after the animator) while the stance settles, then moves to where the stance has it
    // in a step over a quarter of a second. Moving off cancels it (over a tenth of a second); a foot out of reach of its place is held as near as it reaches.
    public partial class HumanoidBody
    {
        public static bool StopStepOn = true;
        public static float StopHold = Ancient.Combat.ResponseTable.StopHold, StopStepTime = Ancient.Combat.ResponseTable.StopStep, StopStepLift = 0.06f, StopPlanted = 0.035f, StopMovingAbove = 1.0f, StopStoppedBelow = 0.5f;

        sealed class StopFoot { public bool held, wasDown, arc; public Vector3 place, lastDown, ball, lastBall; public float w, delay, sole; }
        readonly StopFoot stopL = new StopFoot(), stopR = new StopFoot();
        float stopT;
        bool stopWasMoving;
        public bool StopHeld => stopL.held || stopR.held;

        void ApplyStopStep()
        {
            if (!StopStepOn || mounted || InWork || !GroundKnown || !FindLegs() || BlowStepHoldsFeet || SsHoldsFeet) { stopL.held = stopR.held = false; stopL.arc = stopR.arc = false; stopWasMoving = false; return; }          // (a blow's step has the feet: HumanoidBody.BlowStep)
            float v = cadenceSpeed;
            float s = ScaleY;
            if (v > StopMovingAbove)
            {
                stopWasMoving = true;
                Note(stopL, true, ankleL, s); Note(stopR, false, ankleR, s);
                if (stopL.held || stopR.held) { Release(stopL); Release(stopR); }
                return;
            }
            StopNoteSlow(v, s);          // see HumanoidBody.StopFresh
            if (stopWasMoving && v < StopStoppedBelow)
            {
                stopWasMoving = false;
                stopT = 0f;
                Hold(stopL); Hold(stopR);
                if (!L2Leader) L2StopBegin();          // (the two feet one after the other, the foot in the air down in an arc: below)
            }
            if (!stopL.held && !stopR.held && !stopL.arc && !stopR.arc) return;
            if (v > StopMovingAbove * 0.8f) { Release(stopL); Release(stopR); stopL.arc = stopR.arc = false; }       // off again before it was done: let go
            stopT += Time.deltaTime;
            if (stopT > StopHoldNow + StopStepTime + Mathf.Max(stopL.delay, stopR.delay)) { stopL.held = stopR.held = false; stopL.arc = stopR.arc = false; return; }
            if (!L2Leader)
            {
                // (locomotion pass 2: the stance stands on straight legs, so a foot held a hand's breadth from where the stance has it is out of the leg's reach and was dragged in toward the hip, 4 to 5 cm;
                // the hips come down by what the leg lacks, a centimetre or two, and the foot stays)
                float drop = Mathf.Min(Mathf.Max(L2StopLack(stopL, hipL, kneeL, ankleL), L2StopLack(stopR, hipR, kneeR, ankleR)), L2StopDropMax * s);
                if (drop > 0.0005f && (hipsT != null || (hipsT = Bone(HumanBodyBones.Hips)) != null)) hipsT.position += Vector3.down * drop;
            }
            Place(stopL, hipL, kneeL, ankleL, s); Place(stopR, hipR, kneeR, ankleR, s);
            if (stopL.arc) L2StopArc(stopL, hipL, kneeL, ankleL, s);
            if (stopR.arc) L2StopArc(stopR, hipR, kneeR, ankleR, s);
        }

        // Locomotion pass 2 (HumanoidBody.Loco2): the planted foot is held for as long as the stance takes to settle; two planted feet step to their places one after the other (they
        // lifted together: a little hop); the foot that was in the air when he stopped, which glided low over the ground to its place, comes down in an arc.
        public static float L2StopArcLift = 0.06f, L2StopStagger = 0.75f, L2StopDropMax = 0.08f, L2StopPlanted = 0.045f;

        // Where a held foot's ankle is wanted this frame (the ball of the foot where it was, then stepping to where the stance has it), and how far the hips must come down for the leg to reach it.
        Vector3 L2StopTarget(StopFoot f, Transform ankle)
        {
            Vector3 anim = ankle.position, place = f.place;
            var toes = f == stopL ? toesL : toesR;
            if (toes != null) { Vector3 off = anim - toes.position; place = new Vector3(f.ball.x + off.x, anim.y, f.ball.z + off.z); }
            float hold = StopHoldNow + f.delay;
            if (stopT <= hold) return new Vector3(place.x, anim.y, place.z);
            float u = Mathf.Clamp01((stopT - hold) / StopStepTime), e = u * u * (3f - 2f * u);
            return new Vector3(Mathf.Lerp(place.x, anim.x, e), anim.y, Mathf.Lerp(place.z, anim.z, e));
        }

        void L2StopFoot(StopFoot f, bool left, Transform ankle, Transform toes)
        {
            float h = SoleHeight(left);
            if (h == float.MaxValue || toes == null) return;
            f.sole = h - FloorAt(ankle.position);
            f.held = f.sole < L2StopPlanted * ScaleY;
            if (f.held) { f.place = ankle.position; f.ball = toes.position; f.w = 1f; }
        }

        float L2StopLack(StopFoot f, Transform hip, Transform knee, Transform ankle)
        {
            if (!f.held || f.w <= 0f) return 0f;
            Vector3 h = hip.position, t = L2StopTarget(f, ankle);
            float reach = ((knee.position - h).magnitude + (ankle.position - knee.position).magnitude) * 0.997f;
            float dx = t.x - h.x, dz = t.z - h.z, flat2 = dx * dx + dz * dz, dy = h.y - t.y;
            if (flat2 >= reach * reach || dy <= 0f) return 0f;
            return Mathf.Max(0f, dy - Mathf.Sqrt(reach * reach - flat2)) * f.w;
        }
        float StopHoldNow => !L2Leader ? Mathf.Max(StopHold, L2Settle) : StopHold;

        void L2StopBegin()
        {
            // Which feet are down is asked of the pose of this frame (the legs stopped with the body): the old answer is a frame old, and a heel that came down in the last frame of the run was
            // taken for a foot in the air, which then slid a third of a metre back to the stance.
            L2StopFoot(stopL, true, ankleL, toesL); L2StopFoot(stopR, false, ankleR, toesR);
            stopL.delay = 0f; stopR.delay = stopL.held && stopR.held ? StopStepTime * L2StopStagger : 0f;
            stopL.arc = !stopL.held; stopR.arc = !stopR.held;
        }

        // The foot that was in the air when he stopped travels to its place in the stance while the stance settles, up to half a metre: it is kept off the ground the whole way (at least the arc's
        // height over it; the stride's own pose let it down after a third of the way, and it slid the rest).
        void L2StopArc(StopFoot f, Transform hip, Transform knee, Transform ankle, float s)
        {
            float u = stopT / Mathf.Max(0.05f, L2Settle);
            if (u >= 1f) { f.arc = false; return; }
            bool left = f == stopL;
            float air = Mathf.Sin(u * Mathf.PI), sole = SoleHeight(left);
            if (left) l2AirL = Mathf.Max(l2AirL, air); else l2AirR = Mathf.Max(l2AirR, air);
            if (sole == float.MaxValue) return;
            float lift = air * L2StopArcLift * s - (sole - FloorAt(ankle.position));
            if (lift > 0.001f) RaiseLeg(hip, knee, ankle, lift, 0.3f * s);
        }

        // Whether a foot is on the ground this frame, and where (in the last frame of moving it is the foot to be held). Once the body has stopped (its legs are still in the stride for a few
        // frames) it is this frame's sole, as it is; while it moves, the lift's last measure of the sole (HumanoidBody.Ground) with the lift it was given added: the foot is only wanted
        // when the stop comes, and then the frames of the stop have this frame's.
        void Note(StopFoot f, bool left, Transform ankle, float scale)
        {
            float sole;
            if (speedNow <= FeetMoveSpeed) { float h = SoleHeight(left); sole = h == float.MaxValue ? 1f : h - FloorAt(ankle.position); }
            else sole = (left ? clearL : clearR) + Mathf.Min(left ? liftHeldL : liftHeldR, MaxLift * scale);
            f.sole = sole;
            f.wasDown = sole < StopPlanted * scale;
            if (f.wasDown) { f.lastDown = ankle.position; var toes = f == stopL ? toesL : toesR; if (toes != null) f.lastBall = toes.position; }
        }

        void Hold(StopFoot f)
        {
            f.held = f.wasDown; f.place = f.lastDown; f.ball = f.lastBall; f.w = 1f; f.delay = 0f; f.arc = false;
        }

        void Release(StopFoot f) { if (f.held) f.w = Mathf.Min(f.w, 0.99f); }

        void Place(StopFoot f, Transform hip, Transform knee, Transform ankle, float s)
        {
            if (!f.held) return;
            if (f.w < 1f) f.w = Mathf.MoveTowards(f.w, 0f, Time.deltaTime / 0.1f);        // letting go
            if (f.w <= 0f) { f.held = false; return; }
            // The ankle's height is the animation's (the stance's, and the ground lift's); only its place on the ground is held, and in the step it rises and falls.
            Vector3 anim = ankle.position, target;
            float hold = StopHoldNow + f.delay;
            Vector3 place = f.place;
            if (!L2Leader)
            {
                // (locomotion pass 2: it is the ball of the foot that stays where it was, not the ankle: the stride's foot stands on its toes and comes down flat as the stance settles, and with the
                // ankle held the toes crept forward 7 cm along the ground)
                var toes = f == stopL ? toesL : toesR;
                if (toes != null) { Vector3 off = anim - toes.position; place = new Vector3(f.ball.x + off.x, anim.y, f.ball.z + off.z); }
            }
            if (stopT <= hold) target = new Vector3(place.x, anim.y, place.z);
            else
            {
                float u = Mathf.Clamp01((stopT - hold) / StopStepTime), e = u * u * (3f - 2f * u);
                target = new Vector3(Mathf.Lerp(place.x, anim.x, e), anim.y + Mathf.Sin(u * Mathf.PI) * StopStepLift * s, Mathf.Lerp(place.z, anim.z, e));
                if (!L2Leader) { if (f == stopL) l2AirL = Mathf.Max(l2AirL, Mathf.Sin(u * Mathf.PI) * f.w); else l2AirR = Mathf.Max(l2AirR, Mathf.Sin(u * Mathf.PI) * f.w); }          // (the foot IK lets the stepping foot off the ground: it pulled the step flat)
            }
            var keep = ankle.rotation;
            // Out of reach is held as near as the leg reaches (the solve clamps it).
            SolveTwoBone(hip, knee, ankle, target, knee.position + LegsForward * 0.3f * s, f.w);
            ankle.rotation = keep;
        }
    }
}
