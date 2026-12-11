using UnityEngine;

namespace Ancient.Combat
{
    // The rules of the leader's own view in a fight (docs/plans/combat-feel-formations-plan.md section 5.7, stage L5; tools/purelogic, area fphead): plain arithmetic with no engine object in it.
    //   * the keep-out round the eye (a sphere with a short cone in front, as a capsule) and how far a point of the body is inside it;
    //   * the reactions' amplitude above the hips and the kick of the view, with its ease back;
    //   * the weapon's sway behind a turn of the view, and its settling;
    //   * a table per blow of where the weapon hand is at the tell, at the contact and at the end of the recovery, in the eye's frame (x right, y up, z forward, metres at scale 1);
    //   * the Head motion setting's share (0 to 100%, 35% is what the eyes felt before the setting, so 35% leaves the bob and the dip as they were).
    public static class FpHeadRules
    {
        // ---- the clear space round the eyes
        public const float ClearRadius = 0.16f, ClearCone = 0.22f, ClearConeGrow = 0.04f;          // metres: the sphere, how far the cone reaches ahead of the eye, how much wider the radius is at its far end
        public const float LeanMaxDeg = 30f, ReactionAmplitude = 0.4f;                               // the most the spine is leaned away; the share of a reaction's bend kept above the hips

        // How far the point `p` is inside the keep-out of the eye `e` looking along the flat unit direction `fwd`; 0 when outside. `push` is the way out (unit, from the keep-out's axis to the point).
        public static float Intrusion(Vector3 p, Vector3 e, Vector3 fwd, float pad, out Vector3 push)
        {
            Vector3 ap = p - e;
            float t = Mathf.Clamp(Vector3.Dot(ap, fwd), 0f, ClearCone);
            Vector3 near = e + fwd * t;
            Vector3 d = p - near; float m = d.magnitude;
            float r = ClearRadius + ClearConeGrow * (t / ClearCone) + pad;
            if (m >= r) { push = Vector3.zero; return 0f; }
            push = m > 1e-5f ? d / m : -fwd;
            return r - m;
        }

        // The lens kept off his own body (the last guard: a capsule of each part of the body, and the lens pushed off any of them that is in its view and nearer than its radius plus the near plane plus a margin).
        public const float LensMargin = 0.03f, LensPushMax = 0.18f, LensViewCos = 0.30f;          // metres; the most the lens is moved; the cosine of the cone (72 degrees: a surface a few centimetres off the lens is seen well out to the side of a 90 degree lens) that counts as in view

        // One capsule from `a` to `b` of radius `r` against the lens at `e` looking along `fwd`: the push (zero when it is clear, or not in view) is added to `e`, and its length is returned.
        public static float LensPush(ref Vector3 e, Vector3 fwd, Vector3 a, Vector3 b, float r, float near)
        {
            Vector3 ab = b - a; float l2 = ab.sqrMagnitude;
            float t = l2 < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(e - a, ab) / l2);
            Vector3 v = a + ab * t - e; float d = v.magnitude, need = r + near + LensMargin;
            if (d >= need) return 0f;
            if (d > r && Vector3.Dot(v / d, fwd) < LensViewCos) return 0f;          // (beside or behind the lens: not in the picture)
            Vector3 away = d > 1e-4f ? -v / d : -fwd;
            float depth = need - d;
            e += away * depth;
            return depth;
        }

        // Looking down at his own body is the player's own doing (the chest, the shield, the feet): the lens clearance fades out from 30 degrees of pitch down and is gone at 55.
        public static float LensFade(float pitchDownDeg) => 1f - Smooth((pitchDownDeg - 30f) / 25f);

        // The share of a reaction's bend kept for the eyes: 1 with no reaction, ReactionAmplitude (40%) with one at full weight.
        public static float ReactionKeep(float weight) => 1f - (1f - ReactionAmplitude) * Mathf.Clamp01(weight);

        const System.StringComparison O = System.StringComparison.Ordinal;
        public static bool IsReaction(string clip)
        {
            if (string.IsNullOrEmpty(clip)) return false;
            return clip.StartsWith("Hit", O) || clip.Contains("Impact") || clip.Contains("React") || clip.Contains("Knock") || clip.StartsWith("LayTo", O) || clip.Contains("Shield_Break") || clip.Contains("Stagger");
        }

        // ---- the Head motion setting and the kick of the view
        public const float DefaultMotionPct = 35f, KickMin = 2f, KickMax = 4f, KickSeconds = 0.25f, KickCap = 12f;

        public static float MotionShare(float pct) => Mathf.Clamp(pct, 0f, 100f) * 0.01f;          // the bob, the nod and the dip are scaled by this (the eyes' share of the third person's)
        public static float BobScale(float pct) => Mathf.Clamp(pct, 0f, 100f) / DefaultMotionPct;   // the eye's own bob against what it was: 1 at the default, 0 at none

        // The kick's size in degrees: 2 for a scratch, 4 for the heaviest wound (`wound` is 0 to 1), times the setting against its default, never over KickCap.
        public static float KickDegrees(float wound, float pct) => Mathf.Min(KickCap, Mathf.Lerp(KickMin, KickMax, Mathf.Clamp01(wound)) * BobScale(pct));

        // How much of the kick is left `t` seconds after it began: all of it at once (the view is jolted), then eased out to nothing over KickSeconds.
        public static float KickLeft(float t) => t < 0f || t >= KickSeconds ? 0f : 1f - Mathf.SmoothStep(0f, 1f, t / KickSeconds);

        // The kick's turn of the view for a blow travelling along the flat direction (dx, dz) when the view faces `yawDeg`: pitch (positive looks down) and yaw (positive turns right), degrees.
        // A blow from the front drives the head back (view up), from behind forward (down), from the left the head goes right.
        public static void KickAngles(float dx, float dz, float yawDeg, float degrees, out float pitch, out float yaw)
        {
            float m = Mathf.Sqrt(dx * dx + dz * dz);
            if (m < 1e-4f) { pitch = yaw = 0f; return; }
            dx /= m; dz /= m;
            float s = Mathf.Sin(yawDeg * Mathf.Deg2Rad), c = Mathf.Cos(yawDeg * Mathf.Deg2Rad);
            float right = dx * c - dz * s, ahead = dx * s + dz * c;          // the blow's direction in the view's frame
            pitch = ahead * degrees; yaw = right * degrees;
        }

        // ---- the weapon's sway behind a turn of the view
        public const float SwayMaxDeg = 2f, SwayGain = 0.012f, SwayTau = 0.05f;          // degrees; a turn of 100 degrees a second lags 1.2; the lag settles to 2% in 0.2 s

        // The lag the weapon has `dt` later: it is pulled toward minus the turn rate times SwayGain, held to SwayMaxDeg, with a time constant of SwayTau (so it settles in about 0.2 s).
        public static float SwayStep(float lag, float turnRateDegPerSec, float dt, float share = 1f)
        {
            float goal = Mathf.Clamp(-turnRateDegPerSec * SwayGain, -SwayMaxDeg, SwayMaxDeg) * share;
            return lag + (goal - lag) * (1f - Mathf.Exp(-Mathf.Max(0f, dt) / SwayTau));
        }

        // ---- the blows in view
        public enum Arc { None, CutRight, CutLeft, Overhead, Thrust }
        public struct ArcRow { public Vector3 tell, contact, recovery; }
        public const float BlowTwistDeg = 28f;          // the chest turns this far (at the full share) so that the weapon shoulder comes forward into the blow
        public const float ArcWeight = 1f;          // how far the hand is taken to the table's place (the rest is the clip's own; 0.7 left Sword_Attack2's blows from some starts 0.47 m across and 0.07 m ahead of the eye at the contact)

        // The weapon hand's place at the tell, the contact and the end of the recovery, from the eyes (a right-handed fighter; x right, y up, z forward). A cut crosses the view from one side to the other,
        // an overhead blow comes down it, a thrust goes down its middle.
        public static ArcRow RowFor(Arc a)
        {
            switch (a)
            {
                case Arc.CutRight: return new ArcRow { tell = new Vector3(0.30f, 0.06f, 0.30f), contact = new Vector3(-0.02f, -0.10f, 0.55f), recovery = new Vector3(-0.26f, -0.24f, 0.40f) };
                case Arc.CutLeft: return new ArcRow { tell = new Vector3(-0.22f, -0.20f, 0.34f), contact = new Vector3(0.04f, -0.09f, 0.55f), recovery = new Vector3(0.30f, -0.12f, 0.40f) };
                case Arc.Overhead: return new ArcRow { tell = new Vector3(0.14f, 0.30f, 0.24f), contact = new Vector3(0.02f, -0.12f, 0.55f), recovery = new Vector3(0.10f, -0.30f, 0.44f) };
                case Arc.Thrust: return new ArcRow { tell = new Vector3(0.06f, -0.12f, 0.18f), contact = new Vector3(0f, -0.06f, 0.62f), recovery = new Vector3(0.04f, -0.10f, 0.34f) };
                default: return default;
            }
        }

        // Which table a blow clip uses (by its name; the alternating cuts by the clip's own number).
        public static Arc ArcOf(string clip)
        {
            if (string.IsNullOrEmpty(clip) || IsReaction(clip) || clip.Contains("Block") || clip.Contains("Death") || clip.Contains("Kick") || clip.Contains("Punch")) return Arc.None;
            if (clip.Contains("Thrust") || clip.Contains("Stab") || clip.Contains("Bayonet")) return Arc.Thrust;
            bool blow = clip.StartsWith("Sword_Attack", O) || clip.StartsWith("Sword_Slash", O) || clip.StartsWith("Sword_Heavy", O) || clip.StartsWith("Sword_Light", O) || clip.StartsWith("Sword_Regular", O)
                     || clip.StartsWith("Axe_", O) || clip.StartsWith("GSword_Slash", O) || clip.StartsWith("SwordSide_", O) || clip.StartsWith("Falx", O);
            if (!blow) return Arc.None;
            if (clip.Contains("Heavy") || clip.Contains("Downward") || clip.Contains("Overhead") || clip.EndsWith("4", O) || clip.EndsWith("5", O)) return Arc.Overhead;
            if (clip.Contains("Horizontal") || clip.EndsWith("1", O) || clip.EndsWith("2", O) || clip == "Sword_Attack" || clip.EndsWith("_A", O)) return Arc.CutRight;
            return Arc.CutLeft;
        }

        // The hand's place `s` of the way through the tell (0 to 1) or, with `recovering`, through the recovery; the contact itself is the table's contact place.
        public static Vector3 ArcAt(ArcRow row, bool recovering, float s)
        {
            s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(s));
            return recovering ? Vector3.Lerp(row.contact, row.recovery, s) : Vector3.Lerp(row.tell, row.contact, s);
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        // How far the arc is in force: it comes in over the first third of the tell and goes out over the last third of the recovery, so the hand joins the clip and leaves it without a jump.
        public static float ArcShare(bool recovering, float s)
        {
            s = Mathf.Clamp01(s);
            return (recovering ? 1f - Smooth((s - 0.6f) / 0.4f) : Smooth(s / 0.33f)) * ArcWeight;
        }

        // Soft lock and auto-face turns are this share of what they are on foot, in the eyes (a view that turns by itself is unpleasant: plan 4.8).
        public const float AutoTurnShare = 0.5f;
    }
}
