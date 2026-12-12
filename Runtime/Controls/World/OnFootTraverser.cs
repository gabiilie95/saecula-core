using Ancient.Combat;
using Ancient.Rts;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // The rest of the on-foot locomotion for a game whose walker is a CharacterController driven by OnFootMotor (Subura): the crouch and the sneak, the climb, the vault, the step up and the drop on Space,
    // the jump on the MoCap set's clips, the landing weight by the drop, and the hill underfoot. Built from the same parts Ancient Empires' CommanderController calls (LedgeProbe, TraverseMove, CrouchState,
    // JumpClips, SlopeMeter, LandDrop; rules TraversalRules), so the two games crouch, climb and vault alike by construction. No switch here: the game's own (Subura: SUBURA_SHARED_TRAVERSAL) and the
    // shared ones the parts read (ANCIENT_PACK_SWAPS, ANCIENT_MOCAP_SET, ANCIENT_FOOT_STEPS, ANCIENT_LAND_WEIGHT through the game's switch table).
    //
    // A frame of the walker:  Tick (before its motor; true: a move has the body, skip the walk)  ->  its motor and its own jump (JumpBegin at the push)  ->  its CharacterController.Move  ->
    // Landed on touchdown  ->  Late (the crouch's pose, the hill, the camera's drop).
    public sealed class OnFootTraverser
    {
        public static bool LandWeightOn = Saecula.Core.Settings.Switches.Bool("ANCIENT_LAND_WEIGHT", true, false);
        public static float SlopeSeconds = 0.5f;

        public readonly LedgeProbe Probe = new LedgeProbe();
        public readonly TraverseMove Move = new TraverseMove();
        public readonly CrouchState Crouch = new CrouchState();
        public readonly JumpClips Jump = new JumpClips();
        public SlopeMeter Slope = SlopeMeter.Fresh;

        public TravKind Hint { get; private set; }            // the ledge in front of him now (asked four times a second), for the prompt
        public float CameraDrop;                              // metres the third-person camera's focus has sunk (TraversalRules.EaseDrop)
        public int Traversals, HardLandings, Stumbles;        // for the tests
        public float LastDrop { get; private set; }
        float grace, hintAt, groundY = float.NaN;

        public bool Crouching => Crouch.On;
        public bool Traversing => Move.On;
        public string Prompt => Hint != TravKind.None ? TraversalRules.Hint(Hint) : null;
        // The walk's pace as a share: creeping is slower, uphill a little.
        public float PaceMult => (Crouch.On ? TraversalRules.CrouchSpeedMult : 1f) * Slope.Pace;

        // Before the walker's motor. `busy`: he may not move (talking, a cut scene). `inHub`: no water refuses a ledge. True while a climb or a vault has the body (the walker skips its walk and its gravity).
        public bool Tick(in FounderIntent i, Transform tr, CharacterController cc, HumanoidBody body, OnFootMotor motor, float dt, float now, bool busy, bool inHub = true)
        {
            if (Move.On)
            {
                if (Move.Step(dt, tr))
                {
                    Move.On = false; grace = now + 0.35f;
                    cc.enabled = false; tr.position = Move.To; cc.enabled = true;
                    motor?.Teleported(tr.eulerAngles.y);
                }
                Hint = TravKind.None;
                return true;
            }
            bool free = cc != null && cc.enabled;
            Vector2 axes = i.typing || busy ? Vector2.zero : i.move;

            // crouch: the key toggles; a sprint stands him up (talking or a window open leaves it as it is)
            if (!free) Crouch.Set(false, body);
            else if (!i.typing && !busy)
            {
                if (i.Pressed(FounderButtons.Crouch)) Crouch.Set(!Crouch.On, body);
                else if (Crouch.On && i.Held(FounderButtons.Sprint) && axes.sqrMagnitude > 0.04f) Crouch.Set(false, body);
            }

            if (!free || busy || now < grace || !cc.isGrounded) { Hint = TravKind.None; return false; }

            // the hint: ask the world at four a second (a ledge right in front of him, the way he faces or walks)
            Vector3 dir = OnFootMotor.WishDir(axes, i.lookYaw);
            if (dir.sqrMagnitude < 0.25f) dir = tr.forward;
            bool want = !i.typing && !busy && i.Pressed(FounderButtons.Jump);
            if (want || now >= hintAt)
            {
                hintAt = now + 0.25f;
                var b = tr.position;
                var k = Probe.Probe(b, tr.forward, dir, inHub, out var landing, out var top);
                if (want && k == TravKind.None && AnimSwaps.On) k = Probe.Swap(b, tr.forward, dir, axes.sqrMagnitude > 0.04f, ref landing, ref top);          // (a small step up, a controlled drop)
                Hint = k == TravKind.Step || k == TravKind.Drop ? TravKind.None : k;
                if (want && k != TravKind.None) { Begin(k, landing, top, tr, cc, body, motor); return true; }
            }
            return false;
        }

        void Begin(TravKind kind, Vector3 landing, float top, Transform tr, CharacterController cc, HumanoidBody body, OnFootMotor motor)
        {
            Traversals++;
            Crouch.Set(false, body);
            Move.Begin(kind, tr.position, landing, top, Probe.Dir);
            cc.enabled = false;
            if (motor != null) motor.Velocity = Vector3.zero;
            tr.rotation = Quaternion.LookRotation(Move.Dir, Vector3.up);
            Move.Pose(body);
            Hint = TravKind.None;
            Debug.Log($"TRAVERSE: {kind} over {top:0.00} m ({Move.Dur:0.00} s, clip {TraverseMove.Clip(kind)})");
        }

        // At the jump's push (the walker gave him his upward speed): the MoCap set's takeoff, air and landing, else the plain Mixamo jump (as Ancient Empires' leader). True when the set took it.
        public bool JumpBegin(HumanoidBody body, Vector3 velocity, Vector3 forward, float airTime, float now)
        {
            Crouch.Set(false, body);
            if (Jump.Begin(body, velocity, forward, airTime, now)) return true;
            JumpClips.Plain(body, airTime);
            return false;
        }

        // Every frame before the walker reads its jump key: the jump's clips carried through the air. `vy` the walker's vertical speed, `gravity` positive.
        public void JumpTick(HumanoidBody body, Transform tr, bool grounded, float vy, float gravity, float now, bool stop = false)
        {
            float h = float.NaN;
            if (Jump.WantsHeight(grounded, vy, now)) { var p = tr.position; float g = OnFootWorld.HeightBelow(p.x, p.y + 0.1f, p.z); if (!float.IsNaN(g)) h = p.y - g; }
            Jump.Tick(body, stop || Move.On, grounded, vy, h, gravity, now);
        }

        // Before the walker's CharacterController.Move: where the ground is while he stands on it (for the height of a drop).
        public void NoteGround(bool grounded, float y) { if (grounded) groundY = y; }

        // On touchdown (after the motor's own Landed): a drop of a metre or more lands harder. Returns what it was (the walker plays its own thud and shake by it).
        public LandDrop.Kind Landed(OnFootMotor motor, float y, float now)
        {
            float drop = LandDrop.Drop(groundY, y);
            LastDrop = drop;
            if (!LandWeightOn || motor == null || !LeaderInertia.On) return LandDrop.Kind.None;
            var k = LandDrop.Apply(ref motor.Land, drop, motor.Load, now, out float keep, out _);
            if (k == LandDrop.Kind.None) return k;
            motor.Velocity *= keep;
            if (k == LandDrop.Kind.Stumble) Stumbles++; else HardLandings++;
            return k;
        }

        // After the walker moved: the crouch's pose (the idle crouch, the creep, the sneak loops), the hill under him, the camera's drop. `v` the frame's flat pace, `velocity` its flat velocity.
        public void Late(HumanoidBody body, Transform tr, float v, Vector3 velocity, bool grounded, float vy, float dt)
        {
            Crouch.Pose(body, v, velocity, tr.forward);
            CameraDrop = TraversalRules.EaseDrop(CameraDrop, Crouch.On, dt);
            if (!FootSteps.On || dt <= 0f) { Slope.Reset(); if (body != null) body.footSlope = 0f; return; }
            Slope.Tick(tr.position, grounded && !Move.On && vy <= 0.5f, dt, SlopeSeconds);
            if (body != null) body.footSlope = Slope.Deg;
        }
    }
}
