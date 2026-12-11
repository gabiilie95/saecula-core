using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // A mood that has its own way of standing and walking, from the owner's packs (Rts/EverydayClips.cs): a badly hurt man (Male Injured: he holds his side, limps, runs bent over it) and a man with
    // a late cup in him (Male Drunk: he sways where he stands and weaves as he walks). Each is one more stance of the legs' layer (HumanoidBody.Gait): its idle, walk and run take the civil stance's
    // place, blended in over MoodBlend, in step with the other loops (each loop's pace and heel are measured as theirs were), so the cadence, the foot fixes and the animation levels treat it as any
    // walk. A drawn sword and a held bow keep their own stances (a man fights as he fights). The loops are put in the body's graph the first time it has the mood: a town where nobody is hurt has none.
    // BodyVisuals names the mood (BodyVisuals.Everyday); the leader's body is never given one (his legs are his controller's). Also here: a woman's own walk and run (Female Basic Locomotion).
    public partial class HumanoidBody
    {
        public enum Mood : byte { None, Hurt, Drunk }
        public static float MoodBlend = Ancient.Combat.ResponseTable.MoodRate;                  // a share a second: the mood comes and goes in 0.4 s

        Mood mood;
        bool hurtBuilt, drunkBuilt;
        public Mood CurrentMood => mood;
        public string LoopNameOf(Stance s, int slot) => loops != null && stanceLoops != null ? loops[stanceLoops[(int)s, slot]].name : null;          // (slots: idle, walk, run, sprint)
        public float StanceWeightOf(Stance s) => stanceWeight[(int)s];
        public int LoopCount => loops != null ? loops.Length : 0;
        Stance MoodStance => mood == Mood.Hurt ? Stance.Hurt : Stance.Drunk;
        // How much of a stance a body in a mood has. Standing, the mood's own; on the move a hurt man has HurtMoveShare of the injured gait and the rest of the plain one (the pack's limp is a stagger from
        // foot to foot with the arms thrown wide: at a villager's pace it read as a monster, the picture of 2026-11-11; the two walk in step, so the blend is a limp with the arms nearer the body).
        public static float HurtMoveShare = 0.55f;
        float MoodGoal(int s)
        {
            if (stance != Stance.Hurt) return s == (int)stance ? 1f : 0f;
            float share = Mathf.Lerp(1f, HurtMoveShare, Mathf.InverseLerp(0.3f, 1.2f, cadenceSpeed));
            return s == (int)Stance.Hurt ? share : s == (int)Stance.Civil ? 1f - share : 0f;
        }

        // Gives the body a mood or takes it away. False when the mood's clips are not in the project (or its switch is off): he stands and walks as ever.
        public bool SetMood(Mood m)
        {
            if (m == mood) return true;
            if (m != Mood.None && !BuildMood(m)) { if (mood == Mood.None) return false; m = Mood.None; }
            mood = m;
            PickStance();
            return true;
        }

        bool BuildMood(Mood m)
        {
            if (loops == null || stanceLoops == null || !graph.IsValid()) return false;
            if (m == Mood.Hurt ? hurtBuilt : drunkBuilt) return true;
            string idle = m == Mood.Hurt ? "Injured_Idle" : "Drunk_Idle", walk = m == Mood.Hurt ? "Injured_Walk" : "Drunk_Walk", run = m == Mood.Hurt ? "Injured_Run" : null;
            if (Clip(idle) == null || Clip(walk) == null || PaceOf(walk) <= 0f) return false;
            int row = (int)(m == Mood.Hurt ? Stance.Hurt : Stance.Drunk);
            stanceLoops[row, 0] = AddLoop(idle);
            stanceLoops[row, 1] = AddLoop(walk);
            bool ownRun = run != null && Clip(run) != null && PaceOf(run) > 0f;
            // A hurt man does not sprint: his run, its steps as quick as the pace needs. A drunk one weaves at 0.5 m/s in his clip and is asked to stroll at 1.3: his walk gives way to the plain walk
            // as he gets up to its pace (a sway in a walk, feet that do not skate), and the plain run above that.
            stanceLoops[row, 2] = ownRun ? AddLoop(run) : stanceLoops[0, 1];
            stanceLoops[row, 3] = ownRun ? stanceLoops[row, 2] : stanceLoops[0, 2];
            if (m == Mood.Hurt) hurtBuilt = true; else drunkBuilt = true;
            return true;
        }

        // One more loop in the legs' mixer (or the one of that name already there): its number.
        int AddLoop(string clipName)
        {
            for (int i = 0; i < loops.Length; i++) if (loops[i].name == clipName) return i;
            var clip = Clip(clipName);
            int at = loops.Length;
            var l = new Loop { name = clipName, length = clip.length };
            l.moving = Loops.TryGetValue(clipName, out var info);
            l.pace = LoopPaceTweak(clipName, info.x); l.down = info.y;
            l.p = AnimationClipPlayable.Create(graph, clip);
            l.p.SetApplyFootIK(LoopIk);
            if (l.moving) l.p.SetSpeed(0);
            else l.p.SetTime(IdleRoles.Unit(IdleSeed, 31) * l.length);
            if (loco.GetInputCount() < at + 1) loco.SetInputCount(at + 1);          // (never fewer: the combat packs' loops sit further up the same mixer, HumanoidBody.CombatLoco)
            graph.Connect(l.p, 0, loco, at);
            loco.SetInputWeight(at, 0f);
            System.Array.Resize(ref loops, at + 1);
            loops[at] = l;
            return at;
        }

        // ---- gestures (the owner's Gestures pack; BodyVisuals.Everyday picks them): an upper-body clip over whatever the legs and a pose are doing. Not an action: a pose kept up (talking, haggling)
        // goes on under it, nothing is cut short by it, and a blow, work or a wound takes the layer from it as from any upper-body action.
        public bool NearCamera => L2Near();
        public float Speed => speedNow;
        public bool GestureFree => fullCh != null && !Acting && !InWork && !mounted && !upperCh.Active && guardW <= 0.02f;
        public bool PlayGesture(string clipName, float from = 0f, float to = 1f)
        {
            if (!graph.IsValid() || !GestureFree || !upperCh.index.ContainsKey(clipName)) return false;
            var clip = Clip(clipName);
            if (clip == null) return false;
            var ch = upperCh;
            bool gNoBody = AnimLayersOn && !mounted;          // (L1: a gesture is the arms' and the head's, the trunk stays the loop's: HumanoidBody.BlowLayer)
            if (upperMaskRight || upperMaskNoBody != gNoBody) { upperMaskRight = false; upperMaskNoBody = gNoBody; layers.SetLayerMaskFromAvatarMask(2, UpperMaskFor(false, gNoBody)); }
            int slot = ch.index[clipName] * 2;
            if (ch.previous >= 0) { ch.mixer.SetInputWeight(ch.previous, 0f); ch.previous = -1; }
            ch.cross = 0f; ch.current = slot;
            ch.hold = false; ch.idle = true; ch.inPlace = false; ch.work = false; ch.loop = false; ch.phased = false;          // (eased in and out slowly, as an idle variant is)
            ch.weight = 0f;
            ch.left = (to - from) * clip.length;
            ch.endTime = to * clip.length;
            var p = Slot(ch, slot, clipName);
            p.SetTime(from * clip.length);
            p.SetSpeed(1f);
            p.Play();
            ch.mixer.SetInputWeight(slot, 1f);
            idlePlaying = true;                                    // (a gesture is no more an action than an idle variant is)
            return true;
        }
        public bool Gesturing => upperCh != null && upperCh.Active && upperCh.idle;
        public void GestureEnd(float seconds = 0.25f) { if (Gesturing) upperCh.left = Mathf.Min(upperCh.left, seconds); }

        // ---- an idle variant that is a short loop (arms folded: two and a half seconds of breathing) is kept going for a while, as a pose is, and let go by the clock; walking off ends it as any variant.
        float idleHoldUntil;
        void IdleHold(string clipName)
        {
            if (!EverydayClips.IsLoop(clipName) || !EverydayClips.WholeBody(clipName) || fullCh == null || !fullCh.Active) return;
            fullCh.loop = true;
            idleHoldUntil = Time.time + 7f + 9f * IdleRoles.Unit(IdleSeed, 600 + idleCount);
        }
        void IdleHoldTick()
        {
            if (fullCh == null || !fullCh.Active || !fullCh.loop || !idlePlaying) { idleHoldUntil = 0f; return; }
            if (Time.time < idleHoldUntil) return;
            idleHoldUntil = 0f;
            PoseEnd(0.45f);
        }

        // A woman walks and runs with the women's pack's loops when the project has them and their paces are known.
        void WomensLoops(ref string walk, ref string run)
        {
            if (build != BodyBuild.Female) return;
            if (Clip("LocoF_Walk") != null && PaceOf("LocoF_Walk") > 0f) walk = "LocoF_Walk";
            if (Clip("LocoF_Run") != null && PaceOf("LocoF_Run") > 0f) run = "LocoF_Run";
        }
    }
}
