using Ancient.Combat;
using Ancient.Data;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // The on-foot motor for a game that has no controller of its own yet (Subura): the intent in, the velocity, facing, legs and lean out, with Ancient Empires' leader's walking feel: the same paces
    // (LeaderPaces: the jog, the run with its burst, the calm walk on the walk key), the same weight (LeaderInertia: the load slows the start, the stop and the turn; a sprint let go skids; a cut plants;
    // a landing staggers), the same legs and spine. No engine object: the caller moves its own body by `Velocity` (a CharacterController, a transform) and tells the motor when it lands.
    // Ancient Empires' CommanderController keeps its own Update (blows, guard, mount, ladders) and calls the same parts (OnFootParts.cs), so the two walk alike by construction.
    public sealed class OnFootMotor
    {
        public const float CalmWalk = 1.6f;                       // m/s: the walk key's pace (KEEP EQUAL to Ancient Empires' CommanderController.WalkPace; its pure area `onfootcontrols` checks it)

        public float walkSpeed = LeaderPaces.On ? LeaderPaces.Jog : LeaderPaces.OldWalk;
        public float sprintSpeed = LeaderPaces.On ? LeaderPaces.Burst : LeaderPaces.OldSprint;
        public float gearSpeedMult = 1f;
        public bool walking;                                      // the walk key's state (toggled by FounderButtons.Walk)
        public float paceMult = 1f;                               // the game's other slowings this frame (OnFootTraverser.PaceMult: a crouch's creep, a hill); 1 for none

        public Vector3 Velocity;                                  // flat, metres a second
        public float Yaw;                                         // the way he faces, degrees
        public float Legs;                                        // the legs' turn off the facing, degrees (HumanoidBody.legsFollow reads it as the stride's yaw)
        public bool LegsBack;                                     // the legs step backwards
        public bool Sprinting { get; private set; }
        public float Bump { get; private set; }                   // a camera bump asked this frame (a cut's plant, a landing): 0 for none
        public int Skids, Plants, Landings;                       // for the tests

        public SpineLean Lean = SpineLean.Fresh;
        public LandStagger Land = LandStagger.Fresh;
        public SkidState Skid;
        public SprintRamp Sprint = SprintRamp.Fresh;
        float load01, bumpAt = -10f;

        public float Load => load01;
        public Vector3 Forward => new Vector3(Mathf.Sin(Yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(Yaw * Mathf.Deg2Rad));
        public Vector3 Right => new Vector3(Mathf.Cos(Yaw * Mathf.Deg2Rad), 0f, -Mathf.Sin(Yaw * Mathf.Deg2Rad));

        // What he carries (LeaderInertia's table): a tunic and nothing in hand is about 0.04.
        public void SetGear(WeaponKind weapon, ArmorKind armor, HelmetKind helmet, ShieldKind shield) { load01 = LeaderInertia.Load01(weapon, armor, helmet, shield); }
        public void SetLoad(float share) { load01 = Mathf.Clamp(share, 0f, 1.25f); }

        // The way the keys point in the world: `move` relative to the view yawed `lookYaw` (as Quaternion.Euler(0, lookYaw, 0) * (x, 0, y)), at most 1 long.
        public static Vector3 WishDir(Vector2 move, float lookYaw)
        {
            float r = lookYaw * Mathf.Deg2Rad, sn = Mathf.Sin(r), cs = Mathf.Cos(r);
            var d = new Vector3(move.x * cs + move.y * sn, 0f, -move.x * sn + move.y * cs);
            return d.sqrMagnitude > 1f ? d.normalized : d;
        }

        // The pace the keys ask for, before the weight: the sprint's (with its burst), the jog, or the calm walk.
        float AskedPace(Vector3 dir, in FounderIntent i, float dt, bool mocap, float mocapRun, float mocapBuildUp)
        {
            Sprinting = !i.typing && i.Held(FounderButtons.Sprint) && dir.sqrMagnitude > 0.01f;
            float sprintBase = sprintSpeed;
            if (LeaderPaces.On && sprintSpeed == LeaderPaces.Burst) sprintBase = Sprint.Tick(Sprinting, dt, Velocity.magnitude, walkSpeed, mocap, mocapRun, mocapBuildUp);
            float speed = (Sprinting ? sprintBase : walkSpeed) * gearSpeedMult;
            return walking && !Sprinting ? Mathf.Min(speed, CalmWalk * gearSpeedMult) : speed;
        }

        // One frame. `now` the game's clock; `busy`: he may not walk (talking, a cut scene): the keys count as let go. `mocap*`: HumanoidBody.MocapSet (Active, RunSpeed, BuildUp) when the game uses it.
        public void Tick(in FounderIntent i, float dt, float now, bool busy = false, bool mocap = false, float mocapRun = 0f, float mocapBuildUp = 0f)
        {
            Bump = 0f;
            if (dt <= 0f) return;
            if (!i.typing && i.Pressed(FounderButtons.Walk)) walking = !walking;
            Vector3 dir = busy || i.typing ? Vector3.zero : WishDir(i.move, i.lookYaw);
            float speed = AskedPace(dir, i, dt, mocap, mocapRun, mocapBuildUp);
            if (paceMult != 1f) speed *= paceMult;

            if (LeaderInertia.On)
            {
                float share = CutRule.Plant(Velocity, dir, Velocity.magnitude, walkSpeed, sprintSpeed, now, ref bumpAt);
                if (share >= 0f) { Plants++; Bump = CutRule.Bump(share); }
                float cm = Velocity.magnitude, walk = walkSpeed * gearSpeedMult;
                bool letGo = dir.sqrMagnitude < 0.0001f;
                speed *= Land.Mult(now);
                if (Skid.Tick(letGo, cm, walk)) Skids++;
                Velocity = LeaderInertia.Approach(Velocity, dir * speed, load01, dt, Skid.on);
            }
            else
            {
                Vector3 goal = dir * speed;
                Velocity = Vector3.MoveTowards(Velocity, goal, (goal.sqrMagnitude < Velocity.sqrMagnitude ? LeaderInertia.OldDecel : LeaderInertia.OldAccel) * dt);
            }

            if (dir.sqrMagnitude > 0.01f)
            {
                float want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float turn = LeaderInertia.On ? LeaderInertia.OldTurn * LeaderInertia.TurnMult(load01) : LeaderInertia.OldTurn;
                turn *= LeaderInertia.CutTurnMult(Vector3.Angle(Forward, dir), Velocity.magnitude, walkSpeed * gearSpeedMult);
                Yaw = Mathf.MoveTowardsAngle(Yaw, want, turn * dt);
            }

            float v = Velocity.magnitude;
            if (!LegsRule.On || busy) { Legs = 0f; LegsBack = false; }
            else if (v < LeaderInertia.LegsMinSpeed) Legs = 0f;
            else Legs = LegsRule.Turn(Forward, Velocity, ref LegsBack, out _);

            Lean.Step(LeaderInertia.On, busy, Velocity, Forward, Right, Land, 1f, now, dt);
        }

        // He landed after a fall of `fell` metres a second (positive): the stagger, the lost pace, a bump. Returns the landing's strength (0: too soft).
        public float Landed(float fell, float now)
        {
            if (!LeaderInertia.On) return 0f;
            float k = Land.Land(load01, fell, now);
            if (k <= 0f) return 0f;
            Landings++;
            Velocity *= 1f - LeaderInertia.LandAbsorb * k;
            Bump = Mathf.Max(Bump, 0.02f + 0.06f * k);
            return k;
        }

        // Put him somewhere new (a door, a load): no velocity, no lean carried over.
        public void Teleported(float yaw) { Velocity = Vector3.zero; Yaw = yaw; Lean.reset = true; Skid.on = false; Legs = 0f; LegsBack = false; }
    }
}
