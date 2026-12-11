using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // The legs of a weapon's own stance (the owner's combat packs, 2026-11-11: Rts/CombatClips.cs has the tables and the switches). A set of loops is a standing clip (or none), a ring of walks and (the
    // bow's back-steps) a ring of runs, each loop with the way it travels in the body's own frame, its pace and where its left heel comes down, all measured on these bodies (Editor/CombatClipReport.cs). The loops are further inputs of the
    // same mixer the stance loops play in (HumanoidBody.Gait), so a body pays for one mixer and the weights always sum to one: the set takes `share` of the pose and the stance loops keep the rest. Which loops of
    // a ring play is picked by the way the body really goes (the two nearest, so a step across or back is made by a clip that steps that way instead of a forward walk turned by hand), and they turn over at the
    // cadence the real pace needs for their stride, as the stance loops do, on a step of their own that starts where the stance's step is.
    // Nothing is built for a body until it is given a set, nothing runs for a body without one, and with the switches off no body is ever given one: the pose is then the old one bit for bit. Nothing here
    // scales with the army beyond a few multiplications for a body that has a set. The start, stop, turn and lean of locomotion pass 2 go on over it (they work on the pose and the shared step, whichever loops
    // made them); no turn, start or stop CLIP is played, so there is nothing for them to fight.
    public partial class HumanoidBody
    {
        CombatClips.LocoSet cWant, cBuilt;
        AnimationClipPlayable[] cPlay;            // the built set's loops: the idle (or a null playable), then the walks, then the runs, then the brace (if the set has one)
        float[] cLen, cW, cTarget;
        const int CombatBase = 24;                // the first of the set's inputs in the legs' mixer: well above the stance loops, which grow by a few when a body takes a gait of its own (HumanoidBody.Mood)
        int cBase = CombatBase;
        float cShare, cPhase, cRun, cYaw, cHeading;
        bool cStood = true;

        // The way the body is going against the way its unit faces (degrees, positive to the right), for a body whose unit says so (the leader's controller: `packAngle`); everybody else goes forward, or back
        // when `backward` is set.
        float UnitHeading => legsFollow ? packAngle : stepOn ? stepHeading : backward ? 180f : 0f;          // (stepOn: a trooper's shuffle, HumanoidBody.TroopSteps)

        public float CombatShare => cShare;
        public float CombatStepSlide => stepSlide;          // (the slide the set's step is predicted to have: 0 when the cadence it needs is within its bounds; the tests read it)
        // The share of the set's walking loops that is in its guarded ring (the pictures and the tests read it): 0 when the set has none or none is walking.
        public float CombatGuardRing { get { if (cBuilt == null || cBuilt.guard.Length == 0 || cW == null) return 0f; int at = 1 + cBuilt.walk.Length + cBuilt.run.Length; float g = 0f, all = 0f; for (int i = 1; i < at + cBuilt.guard.Length; i++) { all += cW[i]; if (i >= at) g += cW[i]; } return all > 0.001f ? g / all : 0f; } }
        public CombatClips.LocoSet CombatSet => cWant;
        // How far the set wants the body turned against its unit (an archer backs away side-on): BowRig, which owns the body's turn, adds it.
        public float CombatYaw => cShare * cYaw;
        // How much of the legs' turn by hand is still wanted (HumanoidBody.Strafe): none while the set's own loops step the way he goes.
        float CombatLegsKeep => cBuilt != null && cBuilt.directional ? 1f - cShare : 1f;
        // How far the set is turned against its unit as a whole (LocoSet.turn), let go while a whole-body action plays (a blow of the pack is struck ahead as it was made): whoever owns the body's turn adds it.
        public float CombatTurn => cBuilt == null || cBuilt.turn == 0f ? 0f : cShare * cBuilt.turn * (Acting && fullCh.Active ? 1f - fullCh.weight : 1f) * Mathf.Lerp(cStanding, 1f, cBuilt.turnMoving);
        float cStanding = 1f;
        // The set's second standing loop (LocoSet.brace: the crouch behind the shield) is wanted; eased in CombatLocoTick.
        bool cBraceWant; float cBrace;
        public void SetCombatBrace(bool on) { cBraceWant = on; }
        public float CombatBrace => cBrace * cShare;

        // The set of loops this body's legs take from now on (null: the stance loops alone). From BodyVisuals each frame; a comparison when nothing changes.
        public void SetCombatSet(CombatClips.LocoSet set) { cWant = set; }

        // The idle variant of a body that stands in a set with variants of its own (from TickIdles, in place of the role's): the next of the set's, by the body's own count.
        string CombatIdle(string clip)
        {
            if (CombatClips.IsSwordSide(cBuilt) && cShare >= 0.99f) return cBuilt.variants != null ? CombatClips.Pick(cBuilt.variants, (uint)idleCount + IdleSeed) : clip;          // (the side-on stance: its own variants, in its own facing)
            if (stance == Stance.Sword && !legsFollow && idleRole != IdleRole.Leader) return (idleCount & 1) == 0 ? clip : CombatClips.Pick(CombatClips.ShieldIdles, (uint)(idleCount >> 1) + IdleSeed);
            if (cBuilt == null || cBuilt.variants == null || cShare < 0.99f) return clip;
            return CombatClips.Pick(cBuilt.variants, (uint)idleCount + IdleSeed);
        }

        void BuildCombat(CombatClips.LocoSet set)
        {
            if (cPlay != null)
                for (int i = 0; i < cPlay.Length; i++)
                    if (cPlay[i].IsValid()) { loco.SetInputWeight(cBase + i, 0f); graph.Disconnect(loco, cBase + i); cPlay[i].Destroy(); }
            cBuilt = set;
            cLurchNow = Vector2.zero;
            if (set == null) { cPlay = null; return; }
            cBase = CombatBase;
            int n = 1 + set.walk.Length + set.run.Length + set.guard.Length + (set.brace != null ? 1 : 0);
            if (loco.GetInputCount() < cBase + n) loco.SetInputCount(cBase + n);
            cPlay = new AnimationClipPlayable[n]; cLen = new float[n]; cW = new float[n]; cTarget = new float[n]; cLurch = new float[n][];
            for (int i = 0; i < n; i++)
            {
                int nm = 1 + set.walk.Length + set.run.Length + set.guard.Length;
                string name = i == 0 ? set.idle : i >= nm ? set.brace : DirAt(set, i).name;
                var clip = name != null ? Clip(name) : null;
                if (clip == null) { cLen[i] = 0f; continue; }
                var p = AnimationClipPlayable.Create(graph, clip);
                p.SetApplyFootIK(LoopIk);
                if (i > 0 && i < nm) p.SetSpeed(0);                    // placed by hand each frame, as the stance's walking loops are
                else p.SetTime(OwnFraction(31) * clip.length);
                graph.Connect(p, 0, loco, cBase + i);
                loco.SetInputWeight(cBase + i, 0f);
                cPlay[i] = p; cLen[i] = clip.length;
                if (i > 0 && i < nm && set.lurch) cLurch[i] = CombatClips.Lurch(name);          // (the loop's own lurch, if it was measured: HumanoidBody.CombatLurch)
            }
        }

        // The loop `i` of a set's rings (1 on: the walks, the runs, then the guarded walks).
        static CombatClips.Dir DirAt(CombatClips.LocoSet set, int i) => i <= set.walk.Length ? set.walk[i - 1] : i <= set.walk.Length + set.run.Length ? set.run[i - 1 - set.walk.Length] : set.guard[i - 1 - set.walk.Length - set.run.Length];

        // The two loops of a ring nearest the way he goes share it (one alone when the next is more than a right angle and a half away: a walk forward and a walk back are not blended through a standstill).
        static void RingTargets(CombatClips.Dir[] ring, float heading, float[] target, int at, float scale)
        {
            int a = -1, b = -1; float da = 361f, db = -361f;
            for (int i = 0; i < ring.Length; i++)
            {
                float d = Mathf.DeltaAngle(heading, ring[i].heading);
                if (d >= 0f && d < da) { da = d; a = i; }
                if (d < 0f && d > db) { db = d; b = i; }
            }
            if (a < 0 && b < 0) return;
            if (a < 0 || b < 0 || da - db > 150f) { target[at + (a < 0 || (b >= 0 && -db < da) ? b : a)] += scale; return; }
            float t = da / (da - db);
            target[at + a] += scale * (1f - t); target[at + b] += scale * t;
        }

        // From the end of Loco (HumanoidBody.Gait), every frame the pose is worked out. `scale` is the body's stride scale.
        void CombatLocoTick(float scale, float dt)
        {
            var want = mounted ? null : cWant;
            if (want != cBuilt && cShare <= 0f) BuildCombat(want);
            if (cBuilt == null) return;
            var set = cBuilt;
            float gate = want == set ? 1f : 0f;
            if (set.maxSpeed > 0f) gate *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(set.maxSpeed * 0.85f, set.maxSpeed, cadenceSpeed * (1f / scale)));
            cShare = Mathf.MoveTowards(cShare, gate, dt * CombatClips.ShareRate);
            int nw = set.walk.Length, nr = set.run.Length, ng = set.guard.Length, n = 1 + nw + nr + ng;
            int braceAt = set.brace != null && cLen[n] > 0f ? n : -1;
            cBrace = braceAt < 0 ? 0f : Mathf.MoveTowards(cBrace, cBraceWant && gate > 0f ? 1f : 0f, dt * CombatClips.BraceRate);
            if (cShare <= 0f)
            {
                for (int i = 0; i < cW.Length; i++) if (cW[i] != 0f) { cW[i] = 0f; loco.SetInputWeight(cBase + i, 0f); }
                cStood = true; cBrace = 0f; cLurchNow = Vector2.zero;
                return;
            }

            // What the stance loops stand and what they walk: the set's idle takes the first, its rings the second (so the start and the stop of locomotion pass 2 ease the set as they ease the stance).
            float standing = 0f, moving = 0f;
            for (int i = 0; i < loops.Length; i++) { if (loops[i].moving) moving += loops[i].weight; else standing += loops[i].weight; }
            bool ownIdle = cLen[0] > 0f;
            cStanding = standing;

            // Which loops: the walks and the runs by the pace, in each ring by the way he goes in the body's own frame.
            float heading = UnitHeading - (rigYaw + l2Off);
            cHeading = dt > 0f ? Mathf.LerpAngle(cHeading, heading, 1f - Mathf.Exp(-dt * CombatClips.HeadingRate)) : heading;
            for (int i = 0; i < n; i++) cTarget[i] = 0f;
            float pace = cadenceSpeed / scale, run = 0f;
            if (nr > 0) run = nw > 0 ? Mathf.Clamp01(Mathf.InverseLerp(set.walkPace, set.runPace, pace)) : 1f;
            if (ng > 0) run *= 1f - Mathf.Clamp01(guardW);          // (behind a raised shield he walks the guarded ring, which has no jogs: the pack's `_defense` set)
            cRun = Mathf.MoveTowards(cRun, run, dt * 5f);
            float gd = ng > 0 ? Mathf.Clamp01(guardW) : 0f;          // (the shield up: the guarded ring takes the walks' share)
            if (nw > 0) RingTargets(set.walk, cHeading, cTarget, 1, (1f - cRun) * (1f - gd));
            if (ng > 0) RingTargets(set.guard, cHeading, cTarget, 1 + nw + nr, (1f - cRun) * gd);
            if (nr > 0) RingTargets(set.run, cHeading, cTarget, 1 + nw, cRun);
            float sum = 0f;
            for (int i = 1; i < n; i++) { if (cLen[i] <= 0f) cTarget[i] = 0f; cW[i] = cStood ? cTarget[i] : Mathf.MoveTowards(cW[i], cTarget[i], dt * CombatClips.RingRate); sum += cW[i]; }
            MiRingResidual(set, cHeading, nw, nr);          // (the turn the lower body still needs: HumanoidBody.MocapIk)
            if (sum < 0.001f) { cShare = 0f; return; }                  // (none of its loops is in the project)

            // The step: the stride of the loops that play, and the cadence the real pace needs for it; from rest it begins where the stance's step is (locomotion pass 2 puts a foot under the body there).
            float stride = 0f, natural = 0f, yaw = 0f;
            for (int i = 1; i < n; i++)
            {
                if (cW[i] <= 0f) continue;
                var d = DirAt(set, i);
                float w = cW[i] / sum;
                stride += w * d.pace * scale * cLen[i]; natural += w / cLen[i]; yaw += w * d.yaw;
            }
            cYaw = yaw;
            bool stands = cadenceSpeed < StandSpeed;
            if (cStood && !stands) cPhase = phase;
            cStood = stands;
            float rate = Mathf.Clamp(cadenceSpeed / Mathf.Max(0.05f, stride), natural * (stepOn ? TroopStepRules.CadenceFloor : 0.45f), natural * set.maxCadence);
            if (!stands) cPhase = Mathf.Repeat(cPhase + (rate + (stepClock >= 0f && !backward ? TroopStepRules.Pull(stepClock, stepOffset, cPhase) : 0f)) * dt, 1f);
            stepSlide = stands ? 0f : TroopStepRules.Slide(cadenceSpeed, rate, stride);
            slideWhy = stands ? 0 : cShare < 0.99f ? 5 : rate <= natural * (stepOn ? TroopStepRules.CadenceFloor : 0.45f) + 1e-4f ? 3 : rate >= natural * set.maxCadence - 1e-4f ? 4 : 0;
            Vector2 lurch = Vector2.zero;

            for (int i = 0; i < loops.Length; i++)
                if (loops[i].weight > 0f && (ownIdle || loops[i].moving)) loco.SetInputWeight(i, loops[i].weight * (1f - cShare));
            if (ownIdle)
            {
                cW[0] = cShare * standing * (1f - cBrace);
                loco.SetInputWeight(cBase, cW[0]);
                double t = cPlay[0].GetTime();
                if (t >= cLen[0]) cPlay[0].SetTime(t % cLen[0]);
                if (braceAt >= 0)
                {
                    cW[braceAt] = cShare * standing * cBrace;
                    loco.SetInputWeight(cBase + braceAt, cW[braceAt]);
                    double tb = cPlay[braceAt].GetTime();
                    if (tb >= cLen[braceAt]) cPlay[braceAt].SetTime(tb % cLen[braceAt]);
                }
            }
            for (int i = 1; i < n; i++)
            {
                if (cLen[i] <= 0f) continue;
                float w = cShare * moving * cW[i] / sum;
                loco.SetInputWeight(cBase + i, w);
                if (w > 0f)
                {
                    var d = DirAt(set, i);
                    float u = Mathf.Repeat(cPhase + d.down, 1f);
                    cPlay[i].SetTime(u * cLen[i]);
                    if (cLurch[i] != null) lurch += CombatClips.LurchAt(cLurch[i], u, d.heading) * w;
                }
            }
            // (the lurch is a stride's: a step shorter or longer than the loop's own, where the cadence is held to its bounds, has that much less or more of it)
            cLurchNow = lurch * (scale * Mathf.Clamp(cadenceSpeed / Mathf.Max(0.05f, rate * stride), 0f, 1.25f));
        }
    }
}
