using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Ancient.Rts
{
    // One-shot actions (a swing, a wound, a gesture, a death) over the legs. Two layers above the loops: one for actions of the whole body (a
    // death, a roll, an idle variant), one for the upper body alone (a blow, a wound, work), so a change of action never switches a layer's
    // mask in mid-blend. Within a layer a new action cross-fades from the one it cuts short (the same clip played again runs on a second
    // copy, so even that blends); the other layer's action fades out. Clips are put in the graph the first time a body plays them.
    //
    // An action can play a window of its clip (`from` and `to`, as fractions of it): most attacks wind up and recover for longer than a
    // soldier's swing allows, and playing the whole clip in that time made a blur of it.
    public partial class HumanoidBody
    {
        public static float FadeIn = Ancient.Combat.ResponseTable.ActionIn, FadeOut = Ancient.Combat.ResponseTable.ActionOut, CrossFade = Ancient.Combat.ResponseTable.ActionCross, IdleFade = Ancient.Combat.ResponseTable.IdleVariant;          // (the numbers are in Combat/ResponseTable.cs)

        sealed class Channel
        {
            public int layer;
            public AnimationMixerPlayable mixer;
            public readonly Dictionary<string, int> index = new Dictionary<string, int>();
            public AnimationClipPlayable[] slots;          // two per clip, made when first needed
            public int current = -1, previous = -1;
            public float weight, cross, left, endTime;
            public bool hold, idle, inPlace, work, loop;          // loop: a pose kept until it is ended (HumanoidBody.Pose)
            public bool packAtk;                           // one of the pack's sword attacks plays here (Combat/PackAttacks.cs, HumanoidBody.AttackPose)
            public bool keepIk;                            // a whole-body clip that keeps the foot IK on (the own jab's legs: HumanoidBody.StandReact)
            public bool standReact;                        // a wound, stagger or block played on the whole body of a man standing (HumanoidBody.StandReact)
            public Ancient.Combat.ActionKind nameKind, cutKind; public Ancient.Combat.BodyStateId fromState; public bool leaving;          // what the clip is by its name, what it cut short, the state it began in (HumanoidBody.State)
            public bool phased;                            // a blow played in phases (HumanoidBody.Phased): its time is set a frame at a time
            public float pT, pA, pR, pFrom, pContact, pTo, pEaseIn, pEaseOut, pLen;
            public bool pHold;                             // the phased blow's clock is held still (HumanoidBody.HoldPhased)
            public bool Active => current >= 0;
        }

        Channel fullCh, upperCh;
        static AvatarMask upperMask;
        bool idlePlaying;

        static readonly HashSet<string> FullBody = new HashSet<string>
        {
            "Roll", "Death01", "Sword_Death1", "Sword_Death2", "Bow_Death1", "Bow_Death2", "Sword_Kick", "Loco_Jump",
            "Idle_Breathing", "Idle_Neutral", "Idle_Calm", "Idle_Calm2", "Idle_Happy", "Idle_Offensive", "Bow_IdleLook", "Bow_IdleExamine",
            "Work_Chop", "Work_Mine", "Work_Hammer", "Work_Pick", "Work_Reap",                       // work stands on its own feet (HumanoidBody.Work)
            "Idle_Talking_Loop", "Sitting_Enter", "Sitting_Idle_Loop", "Sitting_Exit", "Sitting_Talking_Loop", "Spell_Simple_Enter", "Spell_Simple_Idle_Loop", "Spell_Simple_Exit",
            "Fixing_Kneeling", "Crouch_Idle_Loop", "Crouch_Fwd_Loop", "Dance_Loop", "Idle_Torch_Loop",                    // the poses of street life (HumanoidBody.Pose), and the leader's crouch walk
            "Life_Eat_Stand", "Life_Eat_Sit", "Life_Drink", "Life_Sit_Drink", "Life_Sit_Laugh", "Life_Dice", "Life_Haggle", "Life_Pray_Kneel", "Life_Cheer", "Life_Play_Lyre", "Life_Play_Flute", "Life_Wash_Face", "Life_Sit_Rest",          // the townspeople's day (Rts/LifePoses.cs)
        };

        // Whole-body clips that can also be asked for over the legs, in the upper-body layer (Play's `upper`): the town's drink for the leader's draught, which he takes on the move.
        static readonly string[] UpperToo = { "Life_Drink", "Life_Eat_Stand", "Walk_Carry_Loop" };

        static HashSet<string> ual2Whole;
        static bool Ual2WholeBody(string clipName) { if (ual2Whole == null) ual2Whole = new HashSet<string>(Ual2Clips.WholeBody); return ual2Whole.Contains(clipName) || TownsfolkClips.Has(clipName) || EverydayClips.WholeBody(clipName) || VillageLifeClips.WholeBody(clipName); }          // (the UAL2 clips that stand on their own feet, Rts/Ual2Clips.cs)

        // The old chain of who plays on the whole body (ANCIENT_CLIP_TABLE=0; the table's PackWholeBody says the same).
        static bool WholeBodyChain(string n) => ChildrenGamesRules.IsClip(n) || Ual2WholeBody(n) || CombatClips.WholeBody(n) || MocapSet.WholeBody(n) || AnimSwaps.WholeBody(n) || CombatExtras.WholeBody(n) || MeleeMocap.WholeBody(n) || YummyPack.WholeBody(n) || YummyEmotes.WholeBody(n) || Ancient.Combat.LeaderMountClip.Has(n);

        static AvatarMask UpperMask()
        {
            if (upperMask != null) return upperMask;
            upperMask = new AvatarMask();
            foreach (AvatarMaskBodyPart part in System.Enum.GetValues(typeof(AvatarMaskBodyPart)))
            {
                if (part == AvatarMaskBodyPart.LastBodyPart) continue;
                bool upper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                          || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
                upperMask.SetHumanoidBodyPartActive(part, upper);
            }
            return upperMask;
        }

        // The same without the left arm: for a swing or a throw made by a man with a shield on that arm (the clips fling the free arm out for balance, which would take the
        // shield with it): the left arm keeps what the legs' layer gives it.
        static AvatarMask rightArmMask;
        static AvatarMask RightArmMask()
        {
            if (rightArmMask != null) return rightArmMask;
            rightArmMask = new AvatarMask();
            foreach (AvatarMaskBodyPart part in System.Enum.GetValues(typeof(AvatarMaskBodyPart)))
            {
                if (part == AvatarMaskBodyPart.LastBodyPart) continue;
                bool on = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head || part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.RightFingers;
                rightArmMask.SetHumanoidBodyPartActive(part, on);
            }
            return rightArmMask;
        }
        bool upperMaskRight;
        bool upperMaskNoBody;                                  // the upper layer's mask has no trunk in it (a blow struck on the move: HumanoidBody.MovingBlow)

        void BuildActions()
        {
            fullCh = new Channel { layer = 1 };
            upperCh = new Channel { layer = 2 };
            foreach (var n in ActionClips) (FullBody.Contains(n) || (ClipTableOn ? PackWholeBody(n) : WholeBodyChain(n)) ? fullCh : upperCh).index[n] = 0;          // (the packs' answer from the one table, Rts/HumanoidBody.ClipPacks.cs, or the old chain)
            foreach (var n in UpperToo) if (fullCh.index.ContainsKey(n)) upperCh.index[n] = 0;
            AddStandReactClips();                                  // (the wounds and blocks can also be asked for on the whole body: HumanoidBody.StandReact)
            foreach (var ch in new[] { fullCh, upperCh })
            {
                var names = new List<string>(ch.index.Keys);
                for (int i = 0; i < names.Count; i++) ch.index[names[i]] = i;
                ch.mixer = AnimationMixerPlayable.Create(graph, names.Count * 2);
                ch.slots = new AnimationClipPlayable[names.Count * 2];
                graph.Connect(ch.mixer, 0, layers, ch.layer);
                layers.SetInputWeight(ch.layer, 0f);
            }
            layers.SetLayerMaskFromAvatarMask(2, UpperMask());
        }

        AnimationClipPlayable Slot(Channel ch, int slot, string clipName)
        {
            var p = ch.slots[slot];
            if (!p.IsNull() && p.IsValid()) return p;
            p = AnimationClipPlayable.Create(graph, Clip(clipName));
            p.Pause();
            graph.Connect(p, 0, ch.mixer, slot);
            ch.mixer.SetInputWeight(slot, 0f);
            ch.slots[slot] = p;
            return p;
        }

        // Plays a one-shot over the walk cycle, lasting `seconds` (0: the clip's own length). `hold` keeps the last frame for good (dying).
        // `from` and `to` pick the part of the clip to play (fractions of its length).
        public bool Play(string clipName, float seconds, bool hold = false) => Play(clipName, seconds, hold, 0f, 1f);

        public bool Play(string clipName, float seconds, bool hold, float from, float to, bool rightArmOnly = false, bool upper = false)
        {
            if (!graph.IsValid() || fullCh == null) return false;
            clipName = YummySwap(clipName, hold, ref from, ref to);          // (the bought pack's wounds and block impacts, Rts/HumanoidBody.YummyActions.cs)
            clipName = HitSideSwap(clipName, hold);          // (and its copy for the side the blow came from, Rts/HumanoidBody.HitSide.cs)
            var ch = StandReactChannel(clipName, upper, hold) ?? (upper && upperCh.index.ContainsKey(clipName) ? upperCh : fullCh.index.ContainsKey(clipName) ? fullCh : upperCh.index.ContainsKey(clipName) ? upperCh : null);
            if (ch == null) return false;
            var clip = Clip(clipName);
            if (clip == null) return false;
            idlePlaying = false;                                   // anything played from outside takes over from an idle variant
            if (hold && clipName.Contains("Death")) LodKeepTime();          // (a death: its clip must go on while nobody sees it, Rts/HumanoidBody.Lod.cs; the other clips held on their last frame are work strokes and wind-ups)
            var other = ch == fullCh ? upperCh : fullCh;
            if (other.Active) { other.hold = false; other.idle = false; other.left = Mathf.Min(other.left, FadeOut); }

            bool noBody = phasedNoBody || (ch == upperCh && UpperNoBodyNow(clipName)); phasedNoBody = false;          // (a blow struck on the move asked for the arms and the head only: HumanoidBody.MovingBlow; with the layers, any blow and any action on the move: HumanoidBody.BlowLayer)
            if (ch == upperCh && (upperMaskRight != rightArmOnly || upperMaskNoBody != noBody) && (!ch.Active || ch.weight < 0.02f))     // (the mask is only changed while nothing of this layer shows: no pop)
            {
                upperMaskRight = rightArmOnly; upperMaskNoBody = noBody;
                layers.SetLayerMaskFromAvatarMask(2, UpperMaskFor(rightArmOnly, noBody));
            }
            StateNotePlay(ch, clipName);                           // (the state it comes from, for the blend: HumanoidBody.State)
            int slot = ch.index[clipName] * 2;
            if (ch.current == slot) slot++;                        // the same clip again: the second copy, so the two can blend
            if (ch.Active && ch.weight > 0.01f)
            {
                if (ch.previous >= 0 && ch.previous != slot) { ch.mixer.SetInputWeight(ch.previous, 0f); ch.slots[ch.previous].Pause(); }
                ch.previous = ch.current;
                ch.cross = 1f;
            }
            else
            {
                if (ch.current >= 0) ch.mixer.SetInputWeight(ch.current, 0f);
                if (ch.previous >= 0) ch.mixer.SetInputWeight(ch.previous, 0f);
                ch.previous = -1; ch.cross = 0f;
            }
            if (ch.previous == slot) { ch.previous = -1; ch.cross = 0f; }
            ch.current = slot;
            ch.hold = hold;
            ch.idle = false;
            ch.inPlace = false;
            ch.work = false;
            ch.loop = false;
            ch.phased = false;
            ch.standReact = false; ch.keepIk = false; ch.packAtk = WholeBlowClip(clipName);
            if (ch == fullCh) StandReactBegin(clipName);
            from = Mathf.Clamp01(from); to = Mathf.Clamp(to, from + 0.01f, 1f);
            float span = (to - from) * clip.length;
            float length = seconds > 0f ? seconds : span;
            ch.left = length;
            ch.endTime = to * clip.length;
            var p = Slot(ch, slot, clipName);
            p.SetTime(from * clip.length);
            p.SetSpeed(span / length);
            p.Play();
            ch.mixer.SetInputWeight(slot, 1f - ch.cross);
            return true;
        }

        void TickActions(float dt)
        {
            if (fullCh == null) return;
            TickBodyState();                                       // (the body's one state, read from its flags: HumanoidBody.State)
            Tick(fullCh, dt);
            Tick(upperCh, dt);
            RecoilTick(dt);                                        // (a blow turned on a guard is felt in the legs: HumanoidBody.Recoil)
            ImpactLockTick(dt);                                    // (the hand's drag or rebound after a blow, the struck body's shove: HumanoidBody.ImpactLock)
            AdditiveTick(dt);                                      // (a wound struck in a blow or on the move, in the additive layer: HumanoidBody.Additive)
            StandReactTick();                                      // (a wound on the whole body gives the legs back when he moves off: HumanoidBody.StandReact)
            TickSeat(dt);                                          // (the seat's loop after Sitting_Enter: HumanoidBody.PoseSeated)
        }

        void Tick(Channel ch, float dt)
        {
            if (!ch.Active) return;
            if (ch.loop) KeepPose(ch);                             // a pose goes on until it is ended (HumanoidBody.Pose)
            if (!(ch.phased && ch.pHold)) ch.left -= dt;           // (a phased blow held at the top keeps its time too)
            float fadeIn = ch.idle ? IdleFade : ch.work ? WorkFade : ch.phased ? PhasedFadeIn : FadeIn, fadeOut = ch.idle ? IdleFade : ch.work ? WorkFade : FadeOut;
            fadeIn = StateFadeIn(ch, fadeIn); fadeOut = StateFadeOut(ch, fadeOut);          // (by the state it came from and the state it leaves into: HumanoidBody.State; the flat times with ANCIENT_STATE_BLENDS=0)
            if (ch == upperCh) fadeIn = ReguardFade(ch, fadeIn);          // see HumanoidBody.ReguardEase
            bool on = StateOn(ch, fadeOut);                        // (ch.left > fadeOut || ch.hold; with the blends by state a fade out that has begun is not taken back when the time changes under it: HumanoidBody.State)
            ch.weight = Mathf.MoveTowards(ch.weight, on ? 1f : 0f, dt / (on ? fadeIn : fadeOut));
            if (ch.previous >= 0)
            {
                ch.cross = Mathf.MoveTowards(ch.cross, 0f, dt / StateCross(ch, ch.phased ? PhasedCross : CrossFade));
                ch.mixer.SetInputWeight(ch.previous, ch.cross);
                if (ch.cross <= 0f) { ch.slots[ch.previous].Pause(); ch.previous = -1; }
            }
            ch.mixer.SetInputWeight(ch.current, 1f - ch.cross);
            var p = ch.slots[ch.current];
            if (ch.phased) TickPhased(ch, p, dt);
            // A held action (a death) stops on its last frame, whatever the clip's own looping; any action stops at the end of its window.
            if (p.GetTime() >= ch.endTime - 0.001f) { p.SetTime(ch.endTime - 0.001f); p.Pause(); }
            if (ch.hold && ch.left < 0f) ch.left = 0f;
            if (!ch.hold && ch.left <= 0f && ch.weight <= 0f)
            {
                ch.mixer.SetInputWeight(ch.current, 0f); p.Pause();
                if (ch.previous >= 0) { ch.mixer.SetInputWeight(ch.previous, 0f); ch.slots[ch.previous].Pause(); ch.previous = -1; }
                ch.current = -1; ch.loop = false;
                if (ch == fullCh) idlePlaying = false;
            }
            layers.SetInputWeight(ch.layer, ch.weight);
        }

        // The whole-body action held still `time` seconds into its clip: a pose taken out of a clip (the founder's wind-up, HumanoidBody.Work).
        void HoldAt(float time)
        {
            if (fullCh == null || !fullCh.Active) return;
            var p = fullCh.slots[fullCh.current];
            p.SetTime(Mathf.Min(time, fullCh.endTime - 0.002f));
            p.Pause();
            fullCh.hold = true;
        }

        // An idle variant: whole body, eased in and out slowly.
        bool PlayIdle(string clip)
        {
            if (!Play(clip, 0f)) return false;
            fullCh.idle = true;
            idlePlaying = true;
            return true;
        }

        bool AnyAction => fullCh != null && (fullCh.Active || upperCh.Active || addCur >= 0);          // (an additive hit is played out too: a body nobody drives kept its weight)
        public bool Acting => AnyAction && !idlePlaying;           // an idle variant is not an action: a blow or a swing cuts across it
        // Is a sword blow the action playing (not a wound, a roll or a swing of a tool)? The shield hand's blow rules (HumanoidBody.Guard.cs) are for these only.
        bool BlowClipPlaying()
        {
            string f = ActionClip(true, out _), u = ActionClip(false, out _);
            if (f != null && f.StartsWith("Hit") || u != null && u.StartsWith("Hit")) return false;          // (a wound cuts across a blow that is still fading out)
            string c = f ?? u;
            return c != null && ((AttackPoseOn && Ancient.Combat.PackAttacks.IsAttack(c)) || c.StartsWith("Sword_Attack") || c.StartsWith("Sword_Slash") || c.StartsWith("Sword_Heavy") || c.StartsWith("Sword_Light") || c.StartsWith("Sword_Regular") || c.StartsWith("Sword_Kick") || MeshyAttackVariety.IsBlow(c));          // (not the impacts, blocks, deaths or the walks of the set)
        }
        public bool Holding => (fullCh != null && fullCh.Active && fullCh.hold) || (upperCh != null && upperCh.Active && upperCh.hold);
        public float ActionWeight => fullCh == null ? 0f : Mathf.Max(fullCh.Active ? fullCh.weight : 0f, upperCh.Active ? upperCh.weight : 0f);

        // The clip playing in the upper or whole-body layer now, and how far through its window (0..1), for whoever rigs a bow to it.
        public string ActionClip(bool fullBody, out float weight)
        {
            var ch = fullBody ? fullCh : upperCh;
            weight = 0f;
            if (ch == null || !ch.Active) return null;
            weight = ch.weight * (1f - ch.cross);
            foreach (var kv in ch.index) if (kv.Value == ch.current / 2) return kv.Key;
            return null;
        }

        // A whole-body action whose own rise is not wanted: a jump (the character controller already carries the body up) or a dive roll.
        // The hips are kept from rising above where they stand; the legs tuck up under them instead.
        public bool PlayInPlace(string clipName, float seconds, float from, float to)
        {
            if (!Play(clipName, seconds, false, from, to)) return false;
            if (fullCh.index.ContainsKey(clipName)) fullCh.inPlace = true;
            return true;
        }

        Transform hipsBone;
        float standHips = -1f;

        void KeepInPlace()
        {
            bool on = fullCh != null && fullCh.Active && fullCh.inPlace && fullCh.weight > 0f;
            if (!on) { if (transform.localPosition.y != 0f) transform.localPosition = Vector3.zero; return; }
            if (hipsBone == null) hipsBone = Bone(HumanBodyBones.Hips);
            float rise = Mathf.Max(0f, transform.InverseTransformPoint(hipsBone.position).y - standHips);
            transform.localPosition = new Vector3(0f, -rise * fullCh.weight, 0f);
        }

        // The hips' height in the body's own frame as built (the bind pose stands as the clips do).
        void NoteStandingHips() { var h = Bone(HumanBodyBones.Hips); standHips = h != null ? transform.InverseTransformPoint(h.position).y : 0.95f; }

        // Ends the action in the upper or whole-body layer within `seconds` (it fades out): the work it went with has stopped.
        public void CutShort(bool fullBody, float seconds)
        {
            var ch = fullBody ? fullCh : upperCh;
            if (ch == null || !ch.Active) return;
            ch.hold = false;
            ch.left = Mathf.Min(ch.left, seconds);
        }

        // Seconds left of the action in the upper or whole-body layer (0 when none).
        public float ActionTimeLeft(bool fullBody) { var ch = fullBody ? fullCh : upperCh; return ch != null && ch.Active ? Mathf.Max(0f, ch.left) : 0f; }

        // Lets go of an upper-body action held on its last frame (a bow held at full draw when the shot is called off): it fades out.
        public void LetGo()
        {
            if (upperCh == null || !upperCh.Active || !upperCh.hold) return;
            upperCh.hold = false;
            upperCh.left = Mathf.Min(upperCh.left, FadeOut);
        }

        // Shortens the action playing now to end (fading out) within `seconds`: someone moving off out of an idle variant.
        void EaseOutIdle(float seconds) { if (idlePlaying && fullCh.Active) { fullCh.loop = false; fullCh.left = Mathf.Min(fullCh.left, seconds); } }
    }
}
