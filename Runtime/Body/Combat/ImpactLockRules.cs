using UnityEngine;

namespace Ancient.Combat
{
    // The rules of the impact lock (Combat/ImpactLock.cs, ANCIENT_IMPACT_LOCK and ANCIENT_CONTACT_REACT), with no engine in them so the pure-logic suite checks them: how long the two bodies of a
    // blow that connected are held by the weapon's weight, whether the hand drags through or rebounds, how far the struck body is shoved, and which side of him the blow came from.
    public enum LockWeight { Fist, Dagger, OneHand, Spear, Axe, TwoHand }
    public enum LockMaterial { Flesh, Shield, Metal, Parry }
    public enum BlowSide { Front, Back, Left, Right }

    public static class ImpactLockRules
    {
        public const float Cap = AttackTable.LockCap, Floor = AttackTable.LockFloor;                       // seconds: a hold is never longer than 100 ms, a block's never shorter than 40 ms
        public static float[] HoldSeconds = (float[])AttackTable.LockHold.Clone();          // by LockWeight: a dagger short, an axe or a two-hander long
        public const float HeavyMult = AttackTable.LockHeavyMult, BlockMult = AttackTable.LockBlockMult;                 // a heavy blow a fifth longer (still under the cap); a block shorter and sharper
        public static float[] ShoveMetres = (float[])AttackTable.LockShove.Clone();               // the struck body's shove along the blow, at full strength; cosmetic, the bones only
        public const float ShoveCap = AttackTable.LockShoveCap, DragMetres = AttackTable.LockDrag, ReboundMetres = AttackTable.LockRebound, TwistDegrees = AttackTable.LockTwist;

        // Seconds the two bodies are held for a blow of this weight on this material (0 for nothing: no switch is read here).
        public static float Hold(LockWeight w, bool heavy, LockMaterial m, float mult = 1f)
        {
            float s = HoldSeconds[(int)w] * (heavy ? HeavyMult : 1f) * mult;           // (mult: the leader's blow tempo, Combat/BlowTempo.cs; the caps below still hold)
            if (m == LockMaterial.Shield) s *= BlockMult;
            else if (m == LockMaterial.Parry) s *= AttackTable.LockParryMult;
            return Mathf.Clamp(s, Floor, Cap);
        }

        // Flesh and cloth let the blade through (the hand DRAGS on along the blow); a shield, mail or bronze and a weapon turn it (the arm REBOUNDS).
        public static bool Rebounds(LockMaterial m) => m != LockMaterial.Flesh;

        public static LockMaterial MaterialOf(bool blocked, bool parried, bool armoured) => parried ? LockMaterial.Parry : blocked ? LockMaterial.Shield : armoured ? LockMaterial.Metal : LockMaterial.Flesh;

        // How far the struck body is shoved, by the weapon and the blow's strength 0..1 (a block takes a third of it: the shield stands).
        public static float Shove(LockWeight w, float strength, LockMaterial m)
        {
            float s = ShoveMetres[(int)w] * Mathf.Clamp01(strength) * (m == LockMaterial.Shield || m == LockMaterial.Parry ? AttackTable.LockShoveBlocked : 1f);
            return Mathf.Min(ShoveCap, s);
        }

        // Which side of the struck body the blow came from, by its travel in his own frame (x to his right, z his forward): travelling toward his back came from the front.
        public static BlowSide SideOf(float travelRight, float travelForward)
        {
            if (Mathf.Abs(travelForward) >= Mathf.Abs(travelRight)) return travelForward <= 0f ? BlowSide.Front : BlowSide.Back;
            return travelRight > 0f ? BlowSide.Left : BlowSide.Right;          // (travelling to his right means it struck his left)
        }

        // The chest's twist toward the one who struck, degrees about the vertical: nothing for a blow straight from the front or the back, most for one from the side.
        public static float Twist(float travelRight, float strength) => -TwistDegrees * Mathf.Clamp(travelRight, -1f, 1f) * Mathf.Clamp01(strength);

        // The attacker's hand after the hold, 0..1 through its `span` seconds: how far along the blow's line it is (drag: on through, to the full; rebound: back and out, a half sine) and how much of
        // the pin still holds the arm (whole at the start, gone by the end).
        public static float HandOffset(float u, bool rebound, float metres)
        {
            u = Mathf.Clamp01(u);
            return rebound ? -metres * Mathf.Sin(u * Mathf.PI * 0.85f) : metres * (1f - (1f - u) * (1f - u));
        }
        public static float PinWeight(float u) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((u - 0.35f) / 0.65f));
    }
}
