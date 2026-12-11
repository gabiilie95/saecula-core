using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The shield on the back sits flat on the back, with any load strapped on over it, and a rider can sling his shield too (the owner, 2026-12-08: "the shield needs to go on the back, resources can be
    // on top of shield"; "we also need to allow shield on back when riding horse"). Before, the load (LoadRig) took the back and the slung board was pushed out behind it by the load's depth and the cloak's gap,
    // so a carrier's scutum floated about half a metre behind him; and a rider's shield was never slung (HumanoidBody.Guard: `!mounted`), so a sheathed rider still held it out by the horse's neck.
    // Now the board keeps its own slot on the back whatever he carries, and the pack (LoadRig.Over) is moved out by how far the board's face stands behind the pack's plane, by the share the board is slung.
    // On horseback the sheathed pose (R) slings it as on foot, the slot a little higher so the board's foot rides above the horse's croup. ANCIENT_SHIELD_UNDER_LOAD=0 / ANCIENT_RIDER_SHIELD_BACK=0: as before.
    public partial class HumanoidBody
    {
        public static bool ShieldUnderLoad = Switches.Bool("ANCIENT_SHIELD_UNDER_LOAD", true, false);
        public static bool RiderShieldBack = Switches.Bool("ANCIENT_RIDER_SHIELD_BACK", true, false);
        // How far in front of the board's middle its outer face (and the boss) stands, for the pack laid on it (metres at full size).
        public static float ShieldFaceDepth = 0.05f;
        // With the load off it, the board is drawn this much closer to the back than the old slot (metres at full size; ANCIENT_SHIELD_SNUG tunes it, 0: the old slot).
        public static float ShieldSnug = float.TryParse(Switches.Raw("ANCIENT_SHIELD_SNUG"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sn) ? sn : 0.04f;
        // The rider's slot on the back against the walker's: up, so the board's foot clears the croup behind the saddle, and a little further out (body units). ANCIENT_RIDER_BACK="dy,dz" tunes it.
        public static Vector3 RiderBackShift = RiderBackFromEnv(new Vector3(0f, 0.12f, -0.03f));

        static Vector3 RiderBackFromEnv(Vector3 fallback)
        {
            var s = Switches.Raw("ANCIENT_RIDER_BACK");
            if (string.IsNullOrEmpty(s)) return fallback;
            var p = s.Split(',');
            if (p.Length != 2) return fallback;
            var inv = System.Globalization.CultureInfo.InvariantCulture; var st = System.Globalization.NumberStyles.Float;
            return float.TryParse(p[0], st, inv, out float dy) && float.TryParse(p[1], st, inv, out float dz) ? new Vector3(0f, dy, dz) : fallback;
        }

        public IBackLoad backLoad;                                 // the pack on this body's back (RtsUnit.ShowLoad sets it when the rig is made)
        public float LoadOverDepth { get; private set; }         // for the tests: how far the pack is moved out over the board this frame (metres at full size)

        // On horseback: is the shield wanted on the back? Only in the sheathed pose (the weapon is away); the work and the load rules are for a man on foot.
        bool RiderBackWanted() => RiderShieldBack && shieldStowForced;

        bool ShieldSlingWanted() => !mounted ? StowWanted() : RiderBackWanted();          // (StowWanted keeps its timers; it is not asked on horseback, as before)

        // Where on the back, against the slot (BackSlot): the people's own bias, the load's push (only with the switch off), the rider's lift.
        Vector3 ShieldBackOffset()
        {
            var v = shieldBackBias;
            if (!ShieldUnderLoad) v.z -= shieldPackDepth;
            else v.z += ShieldSnug;                                  // (the load no longer between: a little nearer the back)
            if (mounted && RiderShieldBack) v += RiderBackShift;
            return v;
        }

        // Every frame once the board's back weight is known: the pack goes out over the board by the share it is slung, and comes back to the back as the board goes to the arm.
        void LoadOverShield()
        {
            if (backLoad == null) { LoadOverDepth = 0f; return; }
            float d = 0f;
            if (ShieldUnderLoad && shieldBackW > 0f && guardShield != null && !shieldDropped)
            {
                float face = ShieldBackAt.z + ShieldBackOffset().z - ShieldFaceDepth;          // (the board's outer face, behind the body's middle: negative)
                d = Mathf.Max(0f, backLoad.PlaneZ - face) * Mathf.SmoothStep(0f, 1f, shieldBackW);
            }
            LoadOverDepth = d;
            backLoad.Over(d);
        }
    }
}
