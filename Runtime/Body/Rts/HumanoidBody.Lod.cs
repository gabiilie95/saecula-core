using UnityEngine;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // The animation level of one body (Rts/AnimLod.cs). RtsUnit.AnimBandTick (every half second, with the other levels of detail) says which level the body is at; Move, called every frame by the unit,
    // asks LodGate whether this frame's pose is worked out. A frame that is not worked out stops the graph (the animator does not run it, and the bones stay as they were), keeps the time that passed, and
    // the frame that is runs the graph at that many times the speed: the clips are where they would have been, the legs' step phase (placed by hand from the unit's speed) advances by the whole of it. LateUpdate
    // does nothing after a frame that was not worked out (its fix-ups turn the bones further from where the animator left them: done twice on one pose they would pile up).
    public partial class HumanoidBody
    {
        public float animDist;                                 // metres from the camera at the last level tick, for a Far body only (AnimLod.Cap), else 0
        public byte animBand;                                  // AnimLod.Full to Off, set by RtsUnit.AnimBandTick (BodyVisuals.FarMesh: Off while the body is one far mesh)
        float lodAcc, lodForceUntil, lodSpeed = 1f;
        bool lodRunning = true, lodPose = true, lodTicking = true, lodSliced, lodOwed;
        int lodEpoch;
        public bool LodTicking => lodTicking;                  // this frame's pose is being worked out (the census)
        public bool LodGraphRunning => lodRunning;
        public bool LodSliced => lodSliced;
        public bool sliceTick;                                 // the unit that drives this body thinks only every few frames (RtsUnit.Slice.cs): every frame Move is called is its frame, so a lower level works the pose out on it
#if UNITY_EDITOR
        internal double LodProbeTime() { return loops != null ? loops[stanceLoops[0, 0]].p.GetTime() : 0.0; }          // (the idle loop's clock: it runs on the graph's time; the smoke section animlod)
        internal double LodProbeLength() { return loops != null ? loops[stanceLoops[0, 0]].length : 1.0; }
        internal float LodSpeedNow => lodSpeed;
#endif

        // Back to the full level for a while: the far mesh has just come off, a fight has found him.
        public void AnimWake(float seconds) { lodForceUntil = Mathf.Max(lodForceUntil, Time.time + seconds); animBand = AnimLod.Full; if (animParked) Unpark(); }
        public void AnimSetBand(byte band) { animBand = band; if (band == AnimLod.Full && animParked) Unpark(); }

        // A frame the unit does not think (RtsUnit.Slice.cs): the graph stays stopped and LateUpdate does nothing, as on a frame between two worked-out poses. The time is the unit's to hand over (it comes with the next Move).
        public void SliceHold()
        {
            drivenFrame = Time.frameCount;          // (his unit still drives him: HumanoidBody.Update plays a body out on its own when Move has not been called for two frames)
            if (!AnimLod.On || animBand == AnimLod.Full || !sliceTick || !graph.IsValid()) return;
            if (lodEpoch != AnimLod.Epoch) LodReset();
            if (FixAlways || mounted || Time.time < lodForceUntil || (animator.cullingMode == AnimatorCullingMode.AlwaysAnimate && !AnimLod.LevelsIgnoreAlwaysAnimate)) return;
            if (lodRunning) { graph.Stop(); lodRunning = false; }
            lodSliced = true; lodPose = false; lodTicking = false;
            AnimLod.Skipped[animBand]++;
        }

        // Seen by a camera: the renderer says so, or, in a test that renders nothing, the lab does.
        bool LodSeen => UseLabSeen ? seenByLab : bodyRenderer == null || bodyRenderer.isVisible;

        // The root of the graph (the layer mixer) scales the time of everything under it.
        void LodSetSpeed(float k)
        {
            if (Mathf.Abs(k - lodSpeed) < 0.01f) return;
            lodSpeed = k;
            if (layers.IsValid()) layers.SetSpeed(k);
        }

        // Everything back as it was before the levels: the graph runs at its own speed, the pose is worked out each frame.
        void LodRestore()
        {
            if (animParked) Unpark();          // (the animator is switched on again before the graph runs: Rts/AnimPark.cs)
            if (!lodRunning && graph.IsValid()) { graph.Play(); lodRunning = true; }
            LodSetSpeed(1f);
            lodSliced = false; lodPose = true; lodTicking = true;
        }

        void LodReset()
        {
            lodEpoch = AnimLod.Epoch;
            LodRestore();
            lodAcc = 0f;
            if (animator != null && animator.cullingMode != AnimatorCullingMode.AlwaysAnimate)
                animator.cullingMode = AnimLod.On ? AnimatorCullingMode.CullCompletely : AnimatorCullingMode.CullUpdateTransforms;
        }

        // A death, or anything held on a clip: the time of the graph must go on while nobody looks (a culled animator may freeze its playables), so it is the old cull mode.
        void LodKeepTime()
        {
            if (animator != null && animator.cullingMode == AnimatorCullingMode.CullCompletely) animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }

        // A frame between two worked-out poses (a Mid or Far body, or a capped one far from the camera): the unit walks on every frame while its pose stays the last one worked out, so a foot that stood on the
        // ground was carried along with the root and skated, then jumped back when the next pose came (the owner, 2026-11-14, after ANIMCAP went on in 0.29.0: measured as 0.3 m of slide a metre and 3 cm toe
        // jumps become 1.0 and 23 cm). The figure is held where its pose was worked out and set down on the unit on the next worked-out frame: it moves in the steps of its poses, its feet do not slide.
        // Local shift undone at the top of every LateUpdate.
        Vector3 lodAnchor, lodShift; bool lodAnchored, lodHoldOk;          // (lodHoldOk: this body works poses out now and then; one drawn as a far mesh or unseen never does, and is not held)
        void LodHold()
        {
            var t = transform;
            if (lodShift != Vector3.zero) { t.localPosition -= lodShift; lodShift = Vector3.zero; }
            var parent = t.parent;
            if (parent == null) { lodAnchored = false; return; }
            if (lodPose || !lodSliced || !lodHoldOk) { lodAnchor = parent.position; lodAnchored = true; return; }
            if (!lodAnchored) return;
            Vector3 d = parent.position - lodAnchor; d.y = 0f;
            if (d.sqrMagnitude < 1e-6f) return;
            if (d.sqrMagnitude > 9f) { lodAnchor = parent.position; return; }          // (a teleport, a mount, a knock: no hold)
            lodShift = -parent.InverseTransformVector(d);
            t.localPosition += lodShift;
        }

        // Called by Move every frame: does this frame work out the pose? `dt` comes in as this frame's and goes out as the time to advance by.
        bool LodGate(ref float dt)
        {
            if (lodEpoch != AnimLod.Epoch) LodReset();
            if (!AnimLod.On) return true;
            lodAcc += dt;
            int every = 1; bool pose = true, park = false;
            if (animBand != AnimLod.Full && !FixAlways && !mounted && Time.time >= lodForceUntil && (animator.cullingMode != AnimatorCullingMode.AlwaysAnimate || AnimLod.LevelsIgnoreAlwaysAnimate))
            {
                bool seen = LodSeen;
                if (animBand == AnimLod.Off || !seen) { every = AnimLod.UnseenEvery; pose = false; park = true; }
                else
                {
                    every = animBand == AnimLod.Mid ? AnimLod.MidEvery : AnimLod.FarEvery;
                    if (animBand == AnimLod.Far && animDist >= AnimLod.FarThinM) every += AnimLod.FarExtra;          // (the cap: a far body 60 m and more away every 6th frame, Rts/AnimPark.cs)
                    if (every > AnimLod.ActingEvery && Acting) every = AnimLod.ActingEvery;
                }
            }
            bool budgeted = AnimLod.BudgetOn && pose && every > 1 && !sliceTick;          // (pass 9, lever 1: a seen Mid or Far body's turn is kept to a number of graphs a frame, Rts/AnimPark.cs)
            if (budgeted && every >= AnimLod.FarEvery && animBand == AnimLod.Far && !lodOwed && lodAcc + Time.deltaTime < AnimLod.MaxGap(every) && (((uint)Time.frameCount + ownSeed) % (uint)every) != 0 && (((uint)Time.frameCount + 1u + ownSeed) % (uint)every) != 0)
            { park = true; AnimLod.GapParked++; }          // (a gap of three frames or more before the next turn: the animator is out of the update list until the frame before it)
            if (park != animParked) ParkTick(park);          // (a body that works no pose out switches its animator off, on again when it does: Rts/AnimPark.cs)
            bool forced = every <= 1 || sliceTick || lodAcc >= AnimLod.MaxGap(every);
            bool due = forced || lodOwed || (((uint)Time.frameCount + ownSeed) % (uint)every) == 0;          // (a sliced unit's own frame is due)
            lodOwed = false;
            if (due && !forced && budgeted)
            {
                if (AnimLod.BudgetOpen()) AnimLod.BudgetUsed++;
                else { due = false; lodOwed = true; AnimLod.Deferred++; }          // (over the budget: it waits a frame)
            }
            bool run = due && pose;
            if (every <= 1 && pose) { if (lodSliced) LodRestore(); }
            else
            {
                lodSliced = true;
                if (run != lodRunning) { if (run) graph.Play(); else graph.Stop(); lodRunning = run; }
                if (run) LodSetSpeed(Mathf.Clamp(lodAcc / Mathf.Max(Time.deltaTime, 1e-4f), 1f, 12f));
            }
            lodPose = !lodSliced || run;
            lodHoldOk = pose && every > 1;
            lodTicking = due;
            int b = animBand;
            if (due) { AnimLod.Ticked[b]++; dt = Mathf.Min(lodAcc, 0.5f); lodAcc = 0f; return true; }
            AnimLod.Skipped[b]++;
            return false;
        }

        // A body nobody drives any more (a death playing out, HumanoidBody.Drive): the graph runs, the pose is worked out, the time goes on.
        void LodRelease()
        {
            if (lodSliced || !lodRunning || lodSpeed != 1f) LodRestore();
            lodAcc = 0f;
            LodKeepTime();
        }
    }
}
