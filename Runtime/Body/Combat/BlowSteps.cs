using UnityEngine;

namespace Ancient.Combat
{
    // The step into the blow (F1 of docs/plans/notleader-and-siege-infantry-plan.md section 7, stage L1 of docs/plans/combat-feel-formations-plan.md): a row for each of the leader's moves and for the
    // soldiers' blows that says how the FEET and the PELVIS take the blow, and the pure model of it. The body that draws it is Rts/HumanoidBody.BlowStep.cs (the foot IK's own two-bone solve,
    // behind ANCIENT_BLOW_STEP); the host's blow, its timing and its reach are untouched (the step is cosmetic). PURE: floats and a few arrays, nothing allocates, no engine object.
    //
    // The picture, in the body's frame at the click (x ahead along the heading, root at 0, the rear foot `Stance` behind it and the lead foot `LeadStance` ahead):
    //   * the REAR foot stays where it stood, its ball pinned, its heel coming up through the tell (`heel`): it does not slide. When the pelvis has gone further than the leg reaches (a long lunge) the
    //     foot is let go, and it steps up after it in the air (a lifted foot slides nowhere), then plants under the body in the settle;
    //   * the LEAD foot (the left for a right-handed cut or thrust; the right for a back cut that passes through) lifts at a share of the tell, flies along a low arc over the lunge plus `extra`, and
    //     lands `landLead` seconds before the contact, inside the 0.05 s the tests allow;
    //   * the PELVIS goes forward and down and turns (the share of the cut's twist the hips take back from the spine) as the tell closes and comes back over the settle;
    //   * after the contact the rear foot steps up (`settle` seconds) and the legs ease back to the stance in Fade.
    public struct BlowStepRow
    {
        public string key;
        public bool leadLeft;           // the left foot steps (a right-handed cut or thrust)
        public float lift;              // share of the tell at which the lead foot leaves the ground
        public float landLead;          // seconds before the contact that it lands
        public float extra;             // metres beyond the body's own lunge that the lead foot is put (a soldier, who does not lunge: the whole step)
        public float arc;               // metres the lead foot rises in flight
        public float heel;              // metres the rear heel is up at the contact (the ball stays down)
        public float pelvisFwd, pelvisDown;   // metres at the contact
        public float pelvisTurn;        // degrees the hips are turned at the contact, toward the side of the cut (the trunk keeps its own heading)
        public float settle;            // seconds after the contact the rear foot takes to step up
        public bool keepAhead;          // the pelvis is brought ahead of the middle of the feet at the contact whatever the lunge was (the leader's; a soldier's pelvis only shifts)
    }

    // The times of one blow, from the click (t = 0): `a` the tell to the contact, `r` the recovery, the body's own lunge `lunge` metres done in the last `lungeTime` before the contact.
    public struct BlowTimes
    {
        public float a, r, lunge, lungeTime;
        public BlowTimes(float a, float r, float lunge, float lungeTime) { this.a = a; this.r = r; this.lunge = lunge; this.lungeTime = lungeTime; }
    }

    public static class BlowSteps
    {
        public const float Fade = 0.10f, FadeIn = 0.01f;           // seconds the legs ease back to the stance after the settle, and ease into the step at the click (the feet are the clip's own at the click, so it can be quick)
        public const float PlantedHeight = 0.045f;                 // a foot this low (metres) counts as on the ground when a slide is measured
        public const float SlideLimit = 0.03f;                     // the rear foot slides under this (metres) through a blow
        public const float LandWindow = 0.05f;                     // the lead foot lands within this long (seconds) before the contact
        public const float Stance = 0.15f, LeadStance = 0.30f;     // metres the rear foot stands behind the root and the lead foot ahead of it at the click (measured on the leader's guard stance: the lead ball is a third of a metre ahead of its hip)
        public const float LegLength = 0.88f, HipHeight = 0.93f, AnkleHeight = 0.085f;          // the model's leg at body scale 1, for the reach of a pinned foot
        public const float MaxPelvisFwd = 0.11f;                   // the most the pelvis is moved ahead (metres)
        public const float ReachShare = 0.99f;                     // the share of the leg's length a pinned foot may be asked to reach before it is let go (the clip's stance is already nearly straight)


        static BlowStepRow R(string key, bool leadLeft, float lift, float landLead, float extra, float arc, float heel, float pf, float pd, float turn, float settle)
            => new BlowStepRow { key = key, leadLeft = leadLeft, lift = lift, landLead = landLead, extra = extra, arc = arc, heel = heel, pelvisFwd = pf, pelvisDown = pd, pelvisTurn = turn, settle = settle, keepAhead = true };

        //                                      key        lead   lift  land  extra arc   heel  pFwd  pDown turn settle
        static readonly BlowStepRow[] leader =
        {
            R("sword1", true, 0.10f, 0.02f, 0.06f, 0.07f, 0.07f, 0.04f, 0.03f, 12f, 0.20f),     // the first cut: the left foot into it
            R("sword2", false, 0.10f, 0.02f, 0.06f, 0.07f, 0.07f, 0.04f, 0.03f, 14f, 0.20f),     // the back cut passes through: the right foot leads
            R("sword3", true, 0.08f, 0.025f, 0.08f, 0.09f, 0.09f, 0.05f, 0.05f, 18f, 0.25f),     // the finisher: further, lower, more hips
            R("stab", true, 0.08f, 0.02f, 0.08f, 0.06f, 0.09f, 0.05f, 0.04f, 10f, 0.20f),     // a thrust: a longer step, a little hip
            R("thrust1", true, 0.08f, 0.02f, 0.08f, 0.06f, 0.09f, 0.05f, 0.04f, 10f, 0.20f),
            R("ownjab", true, 0.08f, 0.02f, 0.08f, 0.06f, 0.09f, 0.05f, 0.04f, 10f, 0.20f),     // the owner's own jab: the thrust's feet, with half the lunge (OwnJabTable.LungeShare) so his captured motion reads
            R("spear1", true, 0.08f, 0.02f, 0.08f, 0.06f, 0.10f, 0.05f, 0.04f, 8f,  0.22f),
            R("spear2", true, 0.08f, 0.02f, 0.08f, 0.06f, 0.10f, 0.05f, 0.04f, 8f,  0.22f),
            R("spear3", false, 0.08f, 0.025f, 0.08f, 0.08f, 0.10f, 0.05f, 0.05f, 16f, 0.25f),     // the shaft swept across the front
            R("axe1", true, 0.10f, 0.025f, 0.06f, 0.08f, 0.08f, 0.04f, 0.05f, 16f, 0.24f),     // two fists on a haft: more body, more hips
            R("axe2", false, 0.10f, 0.025f, 0.06f, 0.08f, 0.08f, 0.04f, 0.05f, 18f, 0.24f),
            R("axe3", true, 0.08f, 0.03f, 0.08f, 0.09f, 0.10f, 0.05f, 0.06f, 20f, 0.28f),
            R("falx1", true, 0.10f, 0.025f, 0.06f, 0.08f, 0.08f, 0.04f, 0.05f, 16f, 0.24f),
            R("falx2", false, 0.10f, 0.025f, 0.06f, 0.08f, 0.08f, 0.04f, 0.05f, 18f, 0.24f),
            R("falx3", true, 0.08f, 0.03f, 0.08f, 0.09f, 0.10f, 0.05f, 0.06f, 20f, 0.28f),
            R("tool1", true, 0.10f, 0.025f, 0.06f, 0.07f, 0.07f, 0.04f, 0.04f, 14f, 0.22f),
            R("tool2", false, 0.10f, 0.025f, 0.06f, 0.07f, 0.07f, 0.04f, 0.04f, 14f, 0.22f),
            R("tool3", true, 0.08f, 0.03f, 0.08f, 0.08f, 0.09f, 0.05f, 0.05f, 18f, 0.26f),
            R("heavy", true, 0.08f, 0.03f, 0.08f, 0.09f, 0.10f, 0.05f, 0.06f, 20f, 0.28f),    // the drawn-back blow lands the whole body
            R("crush", true, 0.08f, 0.03f, 0.08f, 0.09f, 0.10f, 0.05f, 0.06f, 20f, 0.28f),
            R("crush2", false, 0.08f, 0.03f, 0.08f, 0.09f, 0.10f, 0.05f, 0.06f, 20f, 0.28f),
            R("romefin", true, 0.08f, 0.025f, 0.08f, 0.08f, 0.09f, 0.05f, 0.05f, 16f, 0.25f),     // the peoples' signature finishers
            R("celtsfin", true, 0.08f, 0.03f, 0.08f, 0.09f, 0.10f, 0.05f, 0.06f, 20f, 0.28f),
            R("carthfin", true, 0.08f, 0.02f, 0.08f, 0.06f, 0.09f, 0.05f, 0.04f, 10f, 0.20f),
            R("dacfin", false, 0.08f, 0.03f, 0.08f, 0.09f, 0.09f, 0.05f, 0.06f, 20f, 0.26f),
        };
        static readonly BlowStepRow fallback = R("move", true, 0.10f, 0.02f, 0.06f, 0.07f, 0.07f, 0.04f, 0.03f, 12f, 0.20f);          // any other move (a punch, a new one): the sword's cut

        // The soldiers' blows: the body does not lunge, so the whole step is `extra` (0.15 to 0.25 m) and the pelvis shifts over the lead leg.
        public const string SoldierSword = "soldier.sword", SoldierAxe = "soldier.axe", SoldierSpear = "soldier.spear";
        static BlowStepRow S(string key, bool leadLeft, float lift, float landLead, float extra, float arc, float heel, float pf, float pd, float turn, float settle)
        { var r = R(key, leadLeft, lift, landLead, extra, arc, heel, pf, pd, turn, settle); r.keepAhead = false; return r; }
        static readonly BlowStepRow[] soldier =
        {
            S(SoldierSword, true, 0.10f, 0.03f, 0.18f, 0.06f, 0.05f, 0.05f, 0.03f, 10f, 0.20f),
            S(SoldierAxe,   true, 0.10f, 0.04f, 0.22f, 0.07f, 0.06f, 0.06f, 0.04f, 14f, 0.24f),
            S(SoldierSpear, true, 0.08f, 0.03f, 0.25f, 0.06f, 0.07f, 0.06f, 0.04f, 8f,  0.22f),
        };

        // The rows as drawn with ANCIENT_STEP_DEEP (the owner, 2026-11-23: the step into the blow was hardly to be seen, 0 to 4 cm of drop): the pelvis goes 8 to 12 cm down and forward, the hips turn a third more; the knees give by what the
        // feet's pins ask of the legs. The table above is the model's (the tests' measures read it); only the drawing deepens it.
        public const float DeepDropMax = 0.12f;
        public static BlowStepRow Deepened(in BlowStepRow row)
        {
            var r = row;
            r.pelvisFwd = Mathf.Min(MaxPelvisFwd, Mathf.Max(row.pelvisFwd * 2f, 0.08f));
            r.pelvisDown = Mathf.Min(DeepDropMax, Mathf.Max(row.pelvisDown * 2f + 0.02f, 0.08f));
            r.pelvisTurn = row.pelvisTurn * 1.3f;
            return r;
        }

        public static int LeaderRows => leader.Length;
        public static string LeaderKey(int i) => leader[i].key;
        public static bool HasLeader(string move) { for (int i = 0; i < leader.Length; i++) if (leader[i].key == move) return true; return false; }
        public static BlowStepRow Leader(string move) { for (int i = 0; i < leader.Length; i++) if (leader[i].key == move) return leader[i]; return fallback; }
        public static BlowStepRow Soldier(string key) { for (int i = 0; i < soldier.Length; i++) if (soldier[i].key == key) return soldier[i]; return soldier[0]; }
        public static int SoldierRows => soldier.Length;
        public static BlowStepRow SoldierAt(int i) => soldier[i];

        // ---------------------------------------------------------------- the curves (all of them take the seconds since the click)

        static float Smooth(float u) { u = Mathf.Clamp01(u); return u * u * (3f - 2f * u); }
        static float EaseOut(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u); }

        public static float LiftAt(in BlowStepRow row, in BlowTimes b) => row.lift * b.a;
        public static float LandAt(in BlowStepRow row, in BlowTimes b) => Mathf.Max(LiftAt(row, b) + 0.02f, b.a - row.landLead);
        public static float StepEnd(in BlowStepRow row, in BlowTimes b) => b.a + row.settle;            // the settle is over (the rear foot is down)
        public static float AllEnd(in BlowStepRow row, in BlowTimes b) => b.a + row.settle + Fade;      // the legs are the clip's again

        // How far the body's own lunge has carried the root (metres along the heading).
        public static float Travel(in BlowTimes b, float t) => b.lunge <= 0f ? 0f : b.lunge * EaseOut((t - (b.a - Mathf.Max(0.02f, b.lungeTime))) / Mathf.Max(0.02f, b.lungeTime));

        public static float Stride(in BlowStepRow row, in BlowTimes b) => b.lunge + row.extra;

        // The lead foot in flight: 0 on the ground at the start, 1 landed.
        public static float Flight(in BlowStepRow row, in BlowTimes b, float t) => Mathf.Clamp01((t - LiftAt(row, b)) / Mathf.Max(0.01f, LandAt(row, b) - LiftAt(row, b)));
        public static float LeadAlong(in BlowStepRow row, in BlowTimes b, float t) => Stride(row, b) * EaseOut(Flight(row, b, t));       // metres from where it stood, along the heading
        public static float LeadHeight(in BlowStepRow row, in BlowTimes b, float t) { float f = Flight(row, b, t); return f <= 0f || f >= 1f ? 0f : row.arc * Mathf.Sin(f * Mathf.PI); }

        // How far the pelvis is through its move (0 to 1): in over the tell, back over the settle and the fade.
        public static float PelvisShare(in BlowStepRow row, in BlowTimes b, float t)
            => t <= b.a ? Smooth(t / Mathf.Max(0.02f, b.a)) : 1f - Smooth((t - b.a) / Mathf.Max(0.05f, row.settle + Fade));
        // The pelvis's forward move at the contact: the row's, and for the leader enough to be ahead of the feet's middle when he lunged little (a blow at a foe within reach has no lunge to carry him).
        public static float PelvisFwdMax(in BlowStepRow row, in BlowTimes b) => row.keepAhead ? Mathf.Min(MaxPelvisFwd, Mathf.Max(row.pelvisFwd, (row.extra - b.lunge) * 0.5f + 0.012f)) : row.pelvisFwd;
        public static float PelvisAlong(in BlowStepRow row, in BlowTimes b, float t) => PelvisFwdMax(row, b) * PelvisShare(row, b, t);
        public static float PelvisDrop(in BlowStepRow row, in BlowTimes b, float t) => row.pelvisDown * PelvisShare(row, b, t);
        public static float PelvisYaw(in BlowStepRow row, in BlowTimes b, float t) => row.pelvisTurn * PelvisShare(row, b, t);

        // How far the whole step is on (0 the clip's legs, 1 the step's): eased in at the click, out after the settle.
        public static float Weight(in BlowStepRow row, in BlowTimes b, float t)
            => Smooth(t / FadeIn) * (1f - Smooth((t - StepEnd(row, b)) / Fade));

        public static float HeelUp(in BlowStepRow row, in BlowTimes b, float t) => t <= b.a ? row.heel * Smooth(t / Mathf.Max(0.02f, b.a)) : row.heel * (1f - Smooth((t - b.a) / Mathf.Max(0.05f, row.settle * 0.6f)));

        // The farthest a pinned foot may be (metres, horizontal) from its hip: the leg's reach with the pelvis down and the heel up by now.
        public static float ReachH(in BlowStepRow row, in BlowTimes b, float t, float scale = 1f)
        {
            float vertical = (HipHeight - AnkleHeight - PelvisDrop(row, b, t) - HeelUp(row, b, t)) * scale, leg = LegLength * scale * ReachShare;
            return Mathf.Sqrt(Mathf.Max(0f, leg * leg - vertical * vertical));
        }

        // The pelvis's place along the heading (metres from the root at the click): the body's lunge and the pelvis's own forward move.
        public static float PelvisX(in BlowStepRow row, in BlowTimes b, float t) => Travel(b, t) + PelvisAlong(row, b, t);

        // When the pelvis has gone further from the pinned rear foot than the leg reaches (seconds from the click); the contact when it never does.
        public static float RearReleaseAt(in BlowStepRow row, in BlowTimes b, float scale = 1f)
        {
            for (float t = 0f; t < b.a; t += 1f / 240f)
                if (PelvisX(row, b, t) + Stance * scale > ReachH(row, b, t, scale)) return t;
            return b.a;
        }

        // The rear foot, model: pinned at -Stance while the leg reaches it; past that it trails at the leg's full reach behind the pelvis (a foot dragged along the ground would slide, so it is lifted as it is pulled
        // from its pin: 6 cm over its first 4 cm of travel); after the contact it steps up under the body (where the clip has it once he has lunged) in the settle.
        public const float TrailLift = 0.06f, TrailRamp = 0.04f;
        public static float RearStepDur(in BlowStepRow row) => Mathf.Max(0.12f, row.settle * 0.8f);
        static float StepU(float u) { float s = Smooth(u / 0.7f); return s * s; }                // the share of the way home: slow off the ground, done before the foot is down (it lands at 0.8)
        public static float RearX(in BlowStepRow row, in BlowTimes b, float t)
        {
            if (t <= b.a) return Mathf.Max(-Stance, PelvisX(row, b, t) - ReachH(row, b, t));
            float x0 = Mathf.Max(-Stance, PelvisX(row, b, b.a) - ReachH(row, b, b.a)), home = -Stance + b.lunge;
            return Mathf.Lerp(x0, Mathf.Max(home, x0), StepU((t - b.a) / RearStepDur(row)));
        }
        public static float RearHeight(in BlowStepRow row, in BlowTimes b, float t)
        {
            if (t <= b.a) return TrailLift * Smooth((RearX(row, b, t) + Stance) / TrailRamp);
            float u = (t - b.a) / RearStepDur(row), hA = TrailLift * Smooth((RearX(row, b, b.a) + Stance) / TrailRamp), k = Mathf.Clamp01(u / 0.8f);
            if (u >= 0.8f) return 0f;
            return Mathf.Max(hA * (1f - Smooth(k)), 1.1f * row.arc * Mathf.Pow(Mathf.Sin(k * Mathf.PI), 0.4f));
        }

        // ---------------------------------------------------------------- the measures the tests read (a model of one blow in the body's frame at the click)

        // The rear foot's farthest slide while it is on the ground (below PlantedHeight), over the whole blow.
        public static float RearPlantedSlide(in BlowStepRow row, in BlowTimes b, out float releaseAt)
        {
            releaseAt = RearReleaseAt(row, b);
            float worst = 0f, runStart = float.NaN, end = AllEnd(row, b);
            for (float t = 0f; t <= end; t += 1f / 240f)
            {
                float pos = RearX(row, b, t);
                if (RearHeight(row, b, t) >= PlantedHeight) { runStart = float.NaN; continue; }
                if (float.IsNaN(runStart)) runStart = pos;
                worst = Mathf.Max(worst, Mathf.Abs(pos - runStart));
            }
            return worst;
        }

        // Seconds before the contact that the lead foot is down (it must be within LandWindow, and not after).
        public static float LeadLandGap(in BlowStepRow row, in BlowTimes b) => b.a - LandAt(row, b);

        // The pelvis ahead of the middle of the two feet at the contact, metres along the heading (positive: ahead).
        public static float PelvisAhead(in BlowStepRow row, in BlowTimes b)
            => PelvisX(row, b, b.a) - (RearX(row, b, b.a) + LeadStance + Stride(row, b)) * 0.5f;
    }
}
