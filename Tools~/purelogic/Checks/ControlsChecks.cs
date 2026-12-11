using System;
using Ancient.Combat;
using Ancient.Data;
using Saecula.Core.Controls;
using UnityEngine;

namespace Saecula.PureChecks
{
    // Runtime/Controls: the shared on-foot controls (the intent, the motor's parts, the motor a game without a controller of its own uses).
    static class ControlsChecks
    {
        static FounderIntent Keys(float x, float y, float yaw = 0f, FounderButtons held = FounderButtons.None, FounderButtons pressed = FounderButtons.None) =>
            new FounderIntent { move = new Vector2(x, y), lookYaw = yaw, held = held, pressed = pressed, weaponSlot = -1 };

        static OnFootMotor Run(OnFootMotor m, FounderIntent i, float seconds, ref float now, float dt = 1f / 60f)
        {
            for (float t = 0f; t < seconds; t += dt) { now += dt; m.Tick(i, dt, now); i.pressed = FounderButtons.None; }
            return m;
        }

        [Area("controls")]
        static void Run()
        {
            bool inertiaWas = LeaderInertia.On;
            try
            {
                LeaderInertia.On = true;
                // the intent
                var i = Keys(0f, 1f, 0f, FounderButtons.Sprint, FounderButtons.Walk);
                Check.That(i.Held(FounderButtons.Sprint) && i.Pressed(FounderButtons.Walk) && !i.Held(FounderButtons.Guard), "the intent's buttons read back");
                Check.That((uint)FounderButtons.Crouch == 1u << 19 && (uint)FounderButtons.Ability6 == 1u << 22 && (uint)FounderButtons.Release == 1u << 18, "the button bits are the wire's (unchanged by the move)");
                var fixedIn = new FixedOnFootInput { Now = Keys(0f, 1f, 0f, FounderButtons.None, FounderButtons.Jump) };
                Check.That(fixedIn.Read(0.016f).Pressed(FounderButtons.Jump) && !fixedIn.Read(0.016f).Pressed(FounderButtons.Jump), "a fixed source's press is for one read");

                // the wish's direction follows the view
                Check.That((OnFootMotor.WishDir(new Vector2(0f, 1f), 0f) - Vector3.forward).magnitude < 1e-5f, "forward at yaw 0 is +z");
                Check.That((OnFootMotor.WishDir(new Vector2(0f, 1f), 90f) - Vector3.right).magnitude < 1e-5f, "forward at yaw 90 is +x (as Quaternion.Euler(0, 90, 0))");
                Check.That((OnFootMotor.WishDir(new Vector2(1f, 0f), 90f) - Vector3.back).magnitude < 1e-5f, "right at yaw 90 is -z");
                Check.That(Math.Abs(OnFootMotor.WishDir(new Vector2(1f, 1f), 30f).magnitude - 1f) < 1e-5f, "a diagonal is no faster");

                // the motor's paces
                float now = 0f;
                var m = Run(new OnFootMotor(), Keys(0f, 1f), 2f, ref now);
                float jog = LeaderPaces.On ? LeaderPaces.Jog : LeaderPaces.OldWalk;
                Check.That(Math.Abs(m.Velocity.magnitude - jog) < 0.05f, $"held forward, he reaches the jog ({m.Velocity.magnitude:F2} of {jog})");
                Check.That(Math.Abs(m.Yaw) < 0.5f, "and faces where he goes");
                var light = new OnFootMotor(); var heavy = new OnFootMotor(); heavy.SetGear(WeaponKind.Gladius, ArmorKind.Plate, HelmetKind.GreatHelm, ShieldKind.Rect);
                float n1 = 0f, n2 = 0f;
                Run(light, Keys(0f, 1f), 0.15f, ref n1); Run(heavy, Keys(0f, 1f), 0.15f, ref n2);
                Check.That(heavy.Load > light.Load && heavy.Velocity.magnitude < light.Velocity.magnitude, "a heavy kit gets up to speed slower");
                now = 0f; var w = Run(new OnFootMotor(), Keys(0f, 1f, 0f, FounderButtons.None, FounderButtons.Walk), 2f, ref now);
                Check.That(w.walking && Math.Abs(w.Velocity.magnitude - OnFootMotor.CalmWalk) < 0.05f, "the walk key holds him to the calm walk");
                now = 0f; var s = Run(new OnFootMotor(), Keys(0f, 1f, 0f, FounderButtons.Sprint), 0.6f, ref now);
                Check.That(!LeaderPaces.On || s.Velocity.magnitude > LeaderPaces.Run, $"the sprint starts with its burst ({s.Velocity.magnitude:F2})");
                Run(s, Keys(0f, 1f, 0f, FounderButtons.Sprint), 2f, ref now);
                Check.That(!LeaderPaces.On || Math.Abs(s.Velocity.magnitude - LeaderPaces.Run) < 0.1f, $"then eases to the run ({s.Velocity.magnitude:F2})");
                Run(s, Keys(0f, 0f), 0.05f, ref now);
                Check.That(s.Skids == 1 && s.Skid.on, "a sprint let go skids");
                Run(s, Keys(0f, 0f), 3f, ref now);
                Check.That(s.Velocity.magnitude < 0.01f && !s.Skid.on, "and stops");

                // turning, the legs and the cut
                now = 0f; var t = Run(new OnFootMotor(), Keys(0f, 1f), 2f, ref now);
                Run(t, Keys(1f, 0f), 1f / 60f, ref now);
                Check.That(t.Yaw > 0f && t.Yaw < 90f, $"a turn takes time ({t.Yaw:F1} degrees after a frame)");
                Run(t, Keys(1f, 0f), 1f, ref now);
                Check.That(Math.Abs(Mathf.DeltaAngle(t.Yaw, 90f)) < 0.5f, "and ends facing the new way");
                now = 0f; var c = Run(new OnFootMotor(), Keys(0f, 1f, 0f, FounderButtons.Sprint), 1f, ref now);
                Run(c, Keys(0f, -1f, 0f, FounderButtons.Sprint), 1f / 60f, ref now);
                Check.That(c.Plants == 1 && c.Bump > 0f, "a hard cut at a sprint plants him");
                bool back = false;
                float legs = LegsRule.Turn(Vector3.forward, Vector3.right, ref back, out float rel);
                Check.That(!back && Math.Abs(rel - 90f) < 1e-3f && Math.Abs(legs - Mathf.Clamp(90f * LeaderInertia.LegsScale, -LeaderInertia.LegsMost, LeaderInertia.LegsMost)) < 1e-3f, "a step across turns the legs");
                legs = LegsRule.Turn(Vector3.forward, new Vector3(0.2f, 0f, -1f), ref back, out rel);
                Check.That(back && Math.Abs(legs) < 20f, "a step back is a step backwards, legs near the front");
                legs = LegsRule.Turn(Vector3.forward, new Vector3(1f, 0f, -0.25f), ref back, out rel);
                Check.That(back, "with some hysteresis (still backwards a little under 104 degrees)");

                // the landing, the lean
                now = 0f; var l = Run(new OnFootMotor(), Keys(0f, 1f), 2f, ref now);
                float before = l.Velocity.magnitude, k = l.Landed(12f, now);
                Check.That(k > 0f && l.Velocity.magnitude < before && l.Landings == 1 && l.Land.Mult(now) < 1f, "a hard landing staggers him and costs pace");
                Check.That(l.Landed(2f, now) == 0f, "a soft one does not");
                Check.That(l.Land.Mult(now + 5f) == 1f && l.Land.Bow(now + 5f, 1f) == 0f, "the stagger wears off");
                now = 0f; var p = new OnFootMotor(); p.Tick(Keys(0f, 0f), 1f / 60f, now);
                Run(p, Keys(0f, 1f), 0.1f, ref now);
                Check.That(p.Lean.forward > 0.5f, $"pushing off leans him forward ({p.Lean.forward:F2})");
                Run(p, Keys(0f, 0f), 0.25f, ref now);
                Check.That(p.Lean.forward < 0f, $"stopping leans him back ({p.Lean.forward:F2})");
                LeaderInertia.On = false;
                var o = new SpineLean();
                Check.That(!o.Step(false, false, Vector3.forward, Vector3.forward, Vector3.right, LandStagger.Fresh, 1f, 0f, 0.016f), "off and upright: the lean has nothing to do");

                // the sprint ramp with the MoCap set builds up from his pace
                var r = SprintRamp.Fresh;
                float a = r.Tick(true, 0.1f, 3f, 3.6f, true, 6f, 2f);
                Check.That(Math.Abs(a - 3.8f) < 1e-4f, $"the MoCap run builds up from where he is ({a:F2})");
                Check.That(r.Tick(false, 0.1f, 3f, 3.6f, true, 6f, 2f) == LeaderPaces.Run, "let go: the run's pace is asked");

                // the cancel rules came along unchanged
                Check.That(CancelRules.GuardFrom(true, true, -1f, 0.35f) == CancelRules.GuardFromLight && CancelRules.RollCancels(true, true, 0.1f) && !CancelRules.RollCancels(true, false, 0.1f), "the quick cancels read as before");
            }
            finally { LeaderInertia.On = inertiaWas; }
        }
    }
}
