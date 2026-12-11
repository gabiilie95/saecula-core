using Ancient.Combat;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // The small states of the on-foot motor that both games share (moved out of Ancient Empires' CommanderController.Inertia, .Movement and .LeaderFeel3 on 2026-12-11, same sums in the same order, so the
    // leader there moves exactly as before). Each one is a value with no engine object in it: a controller keeps one of each and asks it every frame. The numbers are LeaderInertia's and LeaderPaces'.

    // The stagger after a landing (or a stumble, a brace): for `dur` seconds from `until - dur` the pace is lower by `slow` at first, easing out, and the spine bows `dip` degrees, easing out too.
    public struct LandStagger
    {
        public float until, dur, slow, dip;
        public static LandStagger Fresh => new LandStagger { dur = 1f };

        // The share of the stagger still to go (1 at its start, 0 when over).
        public float Left(float now) { float left = until - now; return left <= 0f ? 0f : Mathf.Clamp01(left / dur); }

        // His pace as a share of the asked one.
        public float Mult(float now)
        {
            float left = until - now;
            return left <= 0f ? 1f : 1f - slow * Mathf.Clamp01(left / dur);
        }

        // Degrees the landing bows the spine now (`mult`: a game's own scale, 1 for none), times LeaderInertia.LeanScale.
        public float Bow(float now, float mult)
        {
            float left = until - now;
            return left > 0f ? dip * mult * LeaderInertia.LeanScale * Mathf.Clamp01(left / dur) : 0f;
        }

        public void Set(float now, float seconds, float slowShare, float dipDegrees) { dur = seconds; until = now + seconds; slow = slowShare; dip = dipDegrees; }

        // A landing after a fall of `fell` metres a second with this load: the stagger is set and its strength returned (0: too soft to count, nothing set).
        public float Land(float load01, float fell, float now)
        {
            float k = LeaderInertia.LandStrength(load01, fell);
            if (k <= 0.02f) return 0f;
            dur = LeaderInertia.LandDuration(load01); until = now + dur; slow = LeaderInertia.LandSlow * k;
            dip = LeaderInertia.LandDip * k;
            return k;
        }
    }

    // The skid of a sprint let go: it starts when the keys let go over SkidFrom of the walk, and ends under SkidEnds of it or when a key is down again.
    public struct SkidState
    {
        public bool on;

        // True on the frame a skid begins (the caller counts it and raises its dust).
        public bool Tick(bool letGo, float pace, float walk)
        {
            if (letGo && !on && pace > walk * LeaderInertia.SkidFrom && LeaderInertia.SlideScale > 0f) { on = true; return true; }
            if (on && (!letGo || pace < walk * LeaderInertia.SkidEnds)) on = false;
            return false;
        }
    }

    // The spine's small lean into a push and a turn (degrees: forward positive, back negative; side positive to his right). Eased, so one rough frame does not jerk it.
    public struct SpineLean
    {
        public float forward, side;
        public bool reset;                                     // the next step starts from rest (set after a teleport or a possession)
        Vector3 prev, acc;
        float vf, vs;

        public static SpineLean Fresh => new SpineLean { reset = true };

        // One frame. `on`: LeaderInertia.On; `busy`: dead, climbing, rolling (no lean wanted); `v` the flat velocity; `fwd`, `right` his facing; `land` the landing's stagger, whose bow (times `bowMult`)
        // adds to the forward lean while it lasts. Returns false when there is nothing to do (off and already upright): the caller leaves the body alone then.
        // (The bow is summed here in one expression, exactly as Ancient Empires' TickLean did: Unity's Mono keeps a float expression's middle steps wider than a float, so a bow rounded to a float
        // first and added after differs in the last bit.)
        public bool Step(bool on, bool busy, Vector3 v, Vector3 fwd, Vector3 right, in LandStagger land, float bowMult, float now, float dt)
        {
            if (!on && forward == 0f && side == 0f) return false;
            float tf = 0f, ts = 0f;
            bool still = !on || busy || reset;
            if (!still)
            {
                Vector3 a = (v - prev) / dt;
                acc = Vector3.Lerp(acc, a, 1f - Mathf.Exp(-18f * dt));
                float f = Mathf.Clamp(Vector3.Dot(acc, fwd) / LeaderInertia.LeanRef, -1f, 1f);
                float s = Mathf.Clamp(Vector3.Dot(acc, right) / LeaderInertia.LeanRef, -1f, 1f);
                tf = (f >= 0f ? f * LeaderInertia.LeanForwardMax : f * LeaderInertia.LeanBackMax) * LeaderInertia.LeanScale;
                ts = s * LeaderInertia.LeanSideMax * LeaderInertia.LeanScale;
                float left = land.until - now;
                if (left > 0f) tf += land.dip * bowMult * LeaderInertia.LeanScale * Mathf.Clamp01(left / land.dur);
            }
            else acc = Vector3.zero;
            reset = false;
            prev = v;
            forward = Mathf.SmoothDamp(forward, tf, ref vf, LeaderInertia.LeanSeconds, Mathf.Infinity, dt);
            side = Mathf.SmoothDamp(side, ts, ref vs, LeaderInertia.LeanSeconds, Mathf.Infinity, dt);
            if (!on && Mathf.Abs(forward) < 0.01f && Mathf.Abs(side) < 0.01f) { forward = side = 0f; vf = vs = 0f; }
            return true;
        }
    }

    // The legs follow the way he really moves against the way he faces: a step across turns them, a step more than about a right angle off his facing is a step backwards.
    public static class LegsRule
    {
        // `fwd` his facing, `d` this frame's flat displacement. Returns the legs' turn in degrees (clamped to LegsMost); `back` keeps its state between frames (a little hysteresis); `rel` is the signed
        // angle of the motion off the facing (-180 to 180, positive to the right).
        public static float Turn(Vector3 fwd, Vector3 d, ref bool back, out float rel)
        {
            rel = Vector3.SignedAngle(fwd, d, Vector3.up);
            float a = Mathf.Abs(rel);
            back = back ? a > 80f : a > 100f;
            float yaw = back ? rel - Mathf.Sign(rel) * 180f : rel;
            return Mathf.Clamp(yaw * LeaderInertia.LegsScale, -LeaderInertia.LegsMost, LeaderInertia.LegsMost);
        }

        // The rule is on (the legs follow the motion) with the inertia on and not Legacy, and a legs scale over 0.
        public static bool On => LeaderInertia.On && !LeaderInertia.Legacy && LeaderInertia.LegsScale > 0f;
    }

    // A hard cut (the keys swing round more than CutBumpAngle at a pace over CutBumpFrom) plants him: a bump of the camera, at most once a quarter second.
    public static class CutRule
    {
        // `walk` his normal pace (it scales CutBumpFrom with LeaderPaces), `sprint` his top pace. Returns the bump's share (0 to 1), or -1 for no plant, and stamps `bumpAt` on a plant.
        public static float Plant(Vector3 vel, Vector3 dir, float pace, float walk, float sprint, float now, ref float bumpAt)
        {
            if (LeaderInertia.Legacy || LeaderInertia.CutScale <= 0f || dir.sqrMagnitude < 0.0001f || pace < LeaderInertia.CutBumpFrom * (LeaderPaces.On ? walk / LeaderPaces.OldWalk : 1f) || now < bumpAt + 0.25f) return -1f;
            if (Vector3.Angle(vel, dir) < LeaderInertia.CutBumpAngle) return -1f;
            bumpAt = now;
            return Mathf.Clamp01(pace / Mathf.Max(0.1f, sprint));
        }

        // The camera's bump for a plant of this share.
        public static float Bump(float share) => LeaderInertia.CutBump * LeaderInertia.CutScale * share;
    }

    // The pace the sprint key asks for: a burst at the start of a sprint after the key had been up a while, then the run (LeaderPaces); with the MoCap set, a build-up from where he is to its run.
    public struct SprintRamp
    {
        public float sprintFor, sprintOff, rampPace;
        public bool burstOwed, was;
        public static SprintRamp Fresh => new SprintRamp { sprintOff = 99f };

        // `pace` his speed now, `walk` his normal pace; `mocap`, `mocapRun`, `mocapBuildUp`: HumanoidBody.MocapSet's switch, run and build-up.
        public float Tick(bool sprinting, float dt, float pace, float walk, bool mocap, float mocapRun, float mocapBuildUp)
        {
            if (mocap)
            {
                if (!sprinting) { sprintOff += dt; was = false; return LeaderPaces.Run; }
                if (!was) { was = true; burstOwed = false; sprintFor = 0f; rampPace = Mathf.Clamp(pace, walk, mocapRun); }
                sprintOff = 0f; sprintFor += dt;
                rampPace = Mathf.MoveTowards(rampPace, mocapRun, mocapBuildUp * dt);
                return rampPace;
            }
            if (!sprinting) { sprintOff += dt; was = false; return LeaderPaces.Run; }
            if (!was) { was = true; burstOwed = sprintOff >= LeaderPaces.BurstRearm; sprintFor = 0f; }
            sprintOff = 0f; sprintFor += dt;
            return LeaderPaces.SprintPace(sprintFor, burstOwed);
        }

        // Wind a second the sprint costs now (LeaderPaces.SprintDrain).
        public float Drain => LeaderPaces.SprintDrain(sprintFor, burstOwed);
    }
}
