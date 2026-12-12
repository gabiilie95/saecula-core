using Ancient.Combat;
using Ancient.Rts;
using Saecula.Core.Controls;
using UnityEngine;

namespace Saecula.PureChecks
{
    // Runtime/Controls/Traverse and Rules/LandDrop (0.23.0): the climb, vault and crouch rules moved from Ancient Empires (TraversalRules, CrouchTap), and the landing weight by the drop. Ancient Empires still
    // runs its own checks of the first two (Dev/TraversalPureChecks.cs, tools/purelogic Checks/CrouchTap.cs) against this package's files.
    static class TraverseChecks
    {
        static bool Close(float a, float b, float e = 1e-5f) => Mathf.Abs(a - b) <= e;

        [Area("traverse")]
        static void Run()
        {
            // which ledge is what
            Check.That(TraversalRules.Classify(0.4f, true, out var why) == TravKind.None && why == TravRefusal.TooLow, "a kerb under the walked step is no ledge");
            Check.That(TraversalRules.Classify(1.0f, true, out _) == TravKind.Vault, "a thin wall of a metre is vaulted");
            Check.That(TraversalRules.Classify(1.0f, false, out _) == TravKind.Climb1, "a deep block of a metre is climbed (short)");
            Check.That(TraversalRules.Classify(2.0f, false, out _) == TravKind.Climb2, "two metres is the long climb");
            Check.That(TraversalRules.Classify(2.5f, false, out why) == TravKind.None && why == TravRefusal.TooHigh, "two and a half metres is refused");
            Check.That(TraversalRules.Clip(TravKind.Climb2) == "ClimbUp_2m" && TraversalRules.Clip(TravKind.Step) == "StepUp" && TraversalRules.Clip(TravKind.Drop) == "GetOffWall_2m", "the clips by kind");
            Check.That(TraversalRules.Hint(TravKind.Vault) == "Space: vault over" && TraversalRules.Hint(TravKind.Step) == null, "the hints: only a vault and the climbs are announced");

            // the path the body is carried along
            Check.That(Close(TraversalRules.Rise(TravKind.Climb1, 0f), 0f) && Close(TraversalRules.Rise(TravKind.Climb1, 1f), 1f) && Close(TraversalRules.Forward(TravKind.Climb2, 0.4f), 0f), "a climb pulls up before it goes over");
            Check.That(Close(TraversalRules.VaultY(0.5f, 1f), 1f + TraversalRules.VaultClearance) && Close(TraversalRules.VaultY(1f, 1f), 0f, 1e-4f), "the vault clears the top at its middle and lands level");

            // the crouch
            Check.That(TraversalRules.CrouchSpeedMult < 0.7f && TraversalRules.TailRange(20f, true) < 20f && TraversalRules.TailRange(20f, false) == 20f, "a crouch is slower and harder to see");
            float drop = 0f; for (int k = 0; k < 120; k++) drop = TraversalRules.EaseDrop(drop, true, 1f / 60f);
            Check.That(Close(drop, TraversalRules.CameraDrop, 0.01f), "the camera sinks the crouch's drop in two seconds");
            var tap = new CrouchTap();
            Check.That(!tap.Tick(true, false, true, false, 0f) && tap.Tick(false, true, false, false, 0.2f), "a quick press and release is a tap");
            Check.That(!tap.Tick(true, false, true, false, 1f) && !tap.Tick(false, false, true, true, 1.05f) && !tap.Tick(false, true, false, false, 1.1f), "Ctrl used as a modifier is no tap");
            Check.That(!tap.Tick(true, false, true, false, 2f) && !tap.Tick(false, true, false, false, 2.5f), "a long hold is no tap");

            // the landing by the drop
            bool inertia = LeaderInertia.On;
            try
            {
                LeaderInertia.On = true;
                var land = LandStagger.Fresh;
                Check.That(LandDrop.Drop(float.NaN, 3f) == 0f && Close(LandDrop.Drop(5f, 3f), 2f), "the drop is from where he stood (none when unknown)");
                Check.That(LandDrop.Apply(ref land, 0.6f, 0.2f, 10f, out float keep, out _) == LandDrop.Kind.None && keep == 1f && land.Mult(10f) == 1f, "a hop is no hard landing");
                var k = LandDrop.Apply(ref land, 1.5f, 0f, 10f, out keep, out float heavy);
                Check.That(k == LandDrop.Kind.Hard && Close(keep, 0.4f) && Close(heavy, 0.7f) && Close(land.dur, 0.25f * 0.7f) && land.Mult(10f) < 0.2f, "a metre and a half lands hard: a short loss of pace");
                k = LandDrop.Apply(ref land, 3f, 1f, 20f, out keep, out heavy);
                Check.That(k == LandDrop.Kind.Stumble && Close(keep, 0.2f) && Close(heavy, 1.3f) && Close(land.dur, 0.6f * 1.3f) && land.Mult(20f) == 0f, "three metres with a full load is a stumble");
            }
            finally { LeaderInertia.On = inertia; }
        }
    }
}
