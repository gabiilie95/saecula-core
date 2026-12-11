using Ancient.Data;
using UnityEngine;

namespace Ancient.Combat
{
    // How a man holds his shield standing (the owner, 2026-11-20: "idle with sword and shield needs work on the shield holding"). PURE: the places of the board's middle, in the body's frame at scale 1
    // (x to the right, y up, z forward), by the shield's size; HumanoidBody.Readiness puts them to work. The old Relaxed pose took the grip as low as the arm goes and then hung the board 0.42 m BELOW the hand,
    // so the rim lay on the ground and the board swung off the hand. Now the hand is on the grip at the hip, the forearm hangs, and the board stands upright on it:
    //   Relaxed  the grip at the hip, the forearm straight down with the elbow a little bent, the board upright at his left side, face out, a little ahead of the leg, its rim a hand or two off the ground;
    //   Alert    the board comes up and forward, the grip at the waist, its face to the front (to the threat), its top edge at the shoulder.
    public static class ShieldHold
    {
        public const float RimClear = 0.18f, ReachFloorY = 0.78f, ShoulderTopY = 1.50f, AlertYMin = 0.90f, AlertYMax = 1.08f;       // metres at scale 1
        public const float RelaxedX = -0.30f, RelaxedZ = 0.10f, AlertX = -0.22f, AlertZ = 0.28f;

        // Half the board's height (UnitArt's boards: the scutum 1.16 m, the Celtic oval 1.12, the aspis 0.92, the parma 0.88, the round 0.66, the caetra 0.52, the kite 1.15).
        public static float HalfHeight(ShieldKind k)
        {
            switch (k)
            {
                case ShieldKind.Oval: return 0.58f;
                case ShieldKind.Rect: return 0.53f;
                case ShieldKind.CelticOval: return 0.56f;
                case ShieldKind.Kite: return 0.575f;
                case ShieldKind.Aspis: return 0.46f;
                case ShieldKind.Parma: return 0.44f;
                case ShieldKind.Round: return 0.33f;
                case ShieldKind.Caetra: return 0.26f;
                default: return 0.4f;
            }
        }

        // The middle's height at ease: the rim a hand or two off the ground, but the grip never lower than the arm reaches from the shoulder (a small board is held at the hip).
        public static float RelaxedY(ShieldKind k) => Mathf.Max(ReachFloorY, RimClear + HalfHeight(k));
        public static float AlertY(ShieldKind k) => Mathf.Clamp(ShoulderTopY - HalfHeight(k), AlertYMin, AlertYMax);
        public static Vector3 RelaxedAt(ShieldKind k) => new Vector3(RelaxedX, RelaxedY(k), RelaxedZ);
        public static Vector3 AlertAt(ShieldKind k) => new Vector3(AlertX, AlertY(k), AlertZ);
        public static float RimHeight(ShieldKind k, float middleY) => middleY - HalfHeight(k);
        public static float TopHeight(ShieldKind k, float middleY) => middleY + HalfHeight(k);
    }
}
