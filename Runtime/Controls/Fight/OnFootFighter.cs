using Ancient.Combat;
using Ancient.Data;
using Ancient.Rts;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // The fighting on foot for a walker driven by OnFootMotor (Subura; Saecula Core 0.28.0, Gabriel 12-12 "Combat feel first"). Built on the rules Ancient Empires' leader fights by, so the two feel alike:
    //  * the fists (WeaponKind.None): LeaderPunch's numbers, PunchChain's jab and cross, the click buffered LeaderPunch.Buffer, a step into it, a turn to the man;
    //  * a weapon: the light chain by ComboChain's clock (Plain, Ragged, Cadence: the cost, the damage and the knock follow it), the move and its timing from MoveSet (anticipation, contact, recovery,
    //    tempo by the swing time), its clip played in phases by BlowClips' window; the heavy blow on the heavy key (MoveSet.Heavy, CombatTuning's damage, reach and arc);
    //  * the guard held on its button (the weapon's guard, or the fists up), his pace cut to Ancient Empires' block pace; the roll on its key (14 m/s for 0.25 s, 1 s apart, CombatTuning.RollCost).
    // Not here yet (Ancient Empires' controller only): the hold-to-heavy wind, the poise and finishers, the feint, the impact freeze and camera kick, the two-handed and axe styles, the shield bash.
    // A frame: Tick (before the motor) -> PaceMult and Push for the walk -> the walker moves.
    public sealed class OnFootFighter
    {
        public enum State { Free, Punch, Blow, Roll }
        public State Now { get; private set; }
        public BlowPhase Phase { get; private set; }
        public bool Guarding { get; private set; }
        public float PaceMult { get; private set; } = 1f;       // his walking pace as a share, through the move or the guard
        public Vector3 Push { get; private set; }               // metres a second added to the walk this frame (the lunge, the roll)
        public ComboChain Combo;
        public int Punches, Blows, Heavies, Rolls, Hits, Whiffs;  // (for the tests and the log)
        public Move LastMove { get; private set; }
        public static float RollSpeed = 14f, RollTime = 0.25f, RollCooldown = 1f, BlockSpeed = 2.5f;          // (Ancient Empires' CommanderController dodgeSpeed, dodgeTime, dodgeCooldown, blockSpeed)

        Grace press = Grace.New(), rollPress = Grace.New();
        float contactAt = -1f, endAt = -10f, readyAt, a, r, mult, knock, stagger, range, minDot, yaw, lunge, lungeDone;
        bool heavy;
        int punchCount; float punchOverAt = -10f;
        float rollUntil, rollReady; Vector3 rollDir;

        // Every frame before the walker's motor. `busy`: no fighting (a window or a talk); `walking`: his walk speed now (the guard's pace is a share of it).
        public void Tick(in FounderIntent i, Transform tr, HumanoidBody body, IOnFootFighter f, float dt, float now, bool busy, float walking)
        {
            Push = Vector3.zero; PaceMult = 1f;
            if (f == null) return;
            bool keys = !i.typing && !busy;
            if (keys && i.Pressed(FounderButtons.Attack)) press.Press(now);
            if (keys && i.Pressed(FounderButtons.Roll)) rollPress.Press(now);

            // the roll: from anywhere but a move's anticipation and contact
            if (Now == State.Roll)
            {
                if (now >= rollUntil) Now = State.Free;
                else { Push = rollDir * RollSpeed; PaceMult = 0f; return; }
            }
            bool committed = (Now == State.Blow || Now == State.Punch) && contactAt >= 0f;
            if (!committed && keys && rollPress.Pressed(now, MeleeFeel.RollBuffer) && now >= rollReady && f.Spend(CombatTuning.RollCost))
            {
                rollPress.Consume();
                Vector3 dir = OnFootMotor.WishDir(i.move, i.lookYaw);
                rollDir = dir.sqrMagnitude > 0.04f ? dir.normalized : -tr.forward;
                Now = State.Roll; rollUntil = now + RollTime; rollReady = now + RollCooldown; contactAt = -1f; Phase = BlowPhase.None;
                SetGuard(body, f, false);
                body?.Play("Roll", RollTime * 2.4f);
                tr.rotation = Quaternion.LookRotation(rollDir, Vector3.up);
                Rolls++;
                Push = rollDir * RollSpeed; PaceMult = 0f;
                return;
            }

            // the move under way: the turn to the man, the lunge, the contact, the end
            if (Now == State.Punch || Now == State.Blow)
            {
                if (contactAt >= 0f)
                {
                    float rate = Now == State.Punch ? LeaderPunch.TurnRate : MeleeFeel.TurnAnticipation;
                    tr.rotation = Quaternion.RotateTowards(tr.rotation, Quaternion.Euler(0f, yaw, 0f), rate * dt);
                    float u = Mathf.Clamp01(1f - (contactAt - now) / Mathf.Max(0.02f, a));
                    float pdone = 1f - (1f - u) * (1f - u);
                    float step = (pdone - lungeDone) * lunge; lungeDone = pdone;
                    if (step > 0f && dt > 0f) Push = tr.forward * (step / dt);
                    PaceMult = Now == State.Punch ? LeaderPunch.WalkAnticipation : MeleeFeel.WalkAnticipation;
                    if (Now == State.Blow) Phase = BlowPhase.Anticipation;
                    if (now >= contactAt) { contactAt = -1f; Contact(tr, f); }
                }
                else
                {
                    float k = Mathf.Clamp01((now - (endAt - r)) / Mathf.Max(0.05f, r));
                    PaceMult = Now == State.Punch ? Mathf.Lerp(LeaderPunch.WalkAnticipation, LeaderPunch.WalkRecovery, k) : Mathf.Lerp(MeleeFeel.WalkActive, MeleeFeel.WalkRecovery, k);
                    if (Now == State.Blow) Phase = now < endAt - r + MeleeFeel.ActiveWindow ? BlowPhase.Active : BlowPhase.Recovery;
                    if (now >= endAt) { Now = State.Free; Phase = BlowPhase.None; }
                }
            }

            // the guard: held, while no blow is coming (from the part of the recovery the move allows)
            bool canGuard = Now == State.Free || (Now == State.Blow && contactAt < 0f && now >= endAt - r + r * MeleeFeel.GuardFrom) || (Now == State.Punch && contactAt < 0f);
            bool wantGuard = keys && i.Held(FounderButtons.Guard) && canGuard;
            SetGuard(body, f, wantGuard);
            if (Guarding) { PaceMult = Mathf.Min(PaceMult, walking > 0.01f ? Mathf.Clamp01(BlockSpeed / walking) : 1f); return; }

            // a new move: a click (or one kept a moment), or the heavy key
            if (!keys) return;
            if (f.Weapon == WeaponKind.None)
            {
                if (Now == State.Free && now >= readyAt && press.Pressed(now, LeaderPunch.Buffer)) BeginPunch(tr, body, f, now, i.lookYaw);
                return;
            }
            if (i.Pressed(FounderButtons.Heavy) && (Now == State.Free || (Now == State.Blow && contactAt < 0f && now >= endAt - r + r * MeleeFeel.GuardFrom))) { BeginHeavy(tr, body, f, now, i.lookYaw); return; }
            if (press.Pressed(now, MeleeFeel.AttackBuffer) && (Now == State.Free || (Now == State.Blow && contactAt < 0f)))
            {
                var v = Combo.Judge(now);
                if (v == ComboChain.Verdict.Ignore) return;          // (too early in the recovery: the click is kept a moment)
                BeginLight(tr, body, f, now, i.lookYaw, v);
            }
        }

        void SetGuard(HumanoidBody body, IOnFootFighter f, bool on)
        {
            if (on == Guarding) return;
            Guarding = on;
            if (body == null) return;
            if (f.Weapon == WeaponKind.None) body.SetFistGuard(on); else body.SetGuard(on);
        }

        // The fists: a jab, then a cross while the clicks keep coming (PunchChain), each LeaderPunch.Anticipation to the contact.
        void BeginPunch(Transform tr, HumanoidBody body, IOnFootFighter f, float now, float lookYaw)
        {
            if (!f.Spend(LeaderPunch.Cost)) { press.Consume(); return; }
            press.Consume();
            a = LeaderPunch.Anticipation; r = LeaderPunch.Recovery;
            contactAt = now + a; endAt = contactAt + r; readyAt = endAt;
            mult = LeaderPunch.DamageShare; knock = LeaderPunch.Knock; stagger = 0f; range = LeaderPunch.Reach; minDot = LeaderPunch.MinDot; heavy = false;
            Aim(tr, f, lookYaw, LeaderPunch.Lunge, LeaderPunch.LungeStop);
            Now = State.Punch; Punches++;
            if (body == null) return;
            body.ReleaseMeleeTool();
            punchCount = PunchChain.NextCount(punchCount, now - punchOverAt);
            punchOverAt = now + a + r;
            int hand = PunchChain.HandOf(punchCount);
            string slot = hand == 0 ? PunchChain.JabClip : PunchChain.CrossClip, ual = hand == 0 ? PunchChain.UalJab : PunchChain.UalCross;
            bool filmed = HumanoidBody.Clip(slot) != null, library = !filmed && PunchChain.UseLibrary && HumanoidBody.Clip(ual) != null && HumanoidBody.IsListed(ual);
            string clip = filmed ? slot : library ? ual : hand == 1 ? "Melee_Punch" : null;
            body.PunchBegin(hand, a, r, !filmed && !library, filmed || library);
            if (clip == null || HumanoidBody.Clip(clip) == null) return;
            var w = BlowClips.BlowWindow(clip);
            body.PlayPhased(clip, w.x, w.y, w.z, a, r, BlowTempo.EaseIn, BlowTempo.EaseOut, false);
        }

        // The light chain: the next blow of the weapon's chain, by the clock of the last one.
        void BeginLight(Transform tr, HumanoidBody body, IOnFootFighter f, float now, float lookYaw, ComboChain.Verdict v)
        {
            var feel = Combo.FeelOf(v, now);
            if (!f.Spend(CombatTuning.LightCost * ComboChain.CostMult(feel))) { press.Consume(); return; }
            press.Consume();
            var move = MoveSet.Blow(f.Weapon, Combo.NextIndex(v), f.People);
            MoveSet.Timing(move, f.AttackCooldown, out a, out r);
            mult = move.damage * ComboChain.DamageMult(feel); knock = move.knock * ComboChain.KnockMult(feel); stagger = move.stagger;
            range = f.Reach + move.reachAdd; minDot = move.minDot; heavy = false;
            Launch(tr, body, f, now, lookYaw, move, move.lunge);
            Combo.Struck(v, contactAt, r);
            Blows++;
        }

        // The heavy key: the drawn-back blow (MoveSet.Heavy), slower to come and to recover, harder, further, wider.
        void BeginHeavy(Transform tr, HumanoidBody body, IOnFootFighter f, float now, float lookYaw)
        {
            if (!f.Spend(CombatTuning.HeavyCost)) return;
            var move = MoveSet.Heavy(f.Weapon);
            float tempo = MeleeFeel.Tempo(f.AttackCooldown);
            a = MeleeFeel.HeavyAnticipation * CombatTempo.Factor * BlowTempo.Tell;
            r = BlowTempo.Rec(MeleeFeel.HeavyRecovery * tempo * CombatTempo.Factor);
            mult = CombatTuning.HeavyDamage; knock = CombatTuning.HeavyKnock; stagger = CombatTuning.HeavyStaggerSeconds;
            range = f.Reach + CombatTuning.HeavyReach; minDot = CombatTuning.HeavyMinDot; heavy = true;
            Launch(tr, body, f, now, lookYaw, move, MeleeFeel.LungeHeavy);
            Combo.Reset();
            Heavies++;
        }

        void Launch(Transform tr, HumanoidBody body, IOnFootFighter f, float now, float lookYaw, Move move, float lungeMax)
        {
            LastMove = move;
            contactAt = now + a; endAt = contactAt + r;
            Aim(tr, f, lookYaw, lungeMax, MeleeFeel.LungeStop);
            Now = State.Blow; Phase = BlowPhase.Anticipation;
            if (body == null) return;
            string clip = move.clip;
            if (clip == null || HumanoidBody.Clip(clip) == null) clip = HumanoidBody.Any(HumanoidBody.SwordAttacks) ?? "Sword_Attack";
            if (HumanoidBody.Clip(clip) == null) { body.Play(clip, a + r); return; }
            var w = BlowClips.BlowWindow(clip);
            float from = Mathf.Lerp(w.x, w.y, move.poseFrom);
            body.PlayPhased(clip, from, w.y, w.z, a, r, move.easeIn > 0f ? move.easeIn : BlowTempo.EaseIn, move.easeOut > 0f ? move.easeOut : BlowTempo.EaseOut, false);
        }

        // The man he turns and steps to: the nearest in his aim's soft cone; a snap of at most MeleeFeel.PreTurnMax now, the rest while the blow comes.
        void Aim(Transform tr, IOnFootFighter f, float lookYaw, float lungeMax, float stop)
        {
            var here = tr.position;
            if (f.Foe(here, lookYaw, MeleeFeel.SoftRange, MeleeFeel.SoftCone, out var at))
            {
                var to = at - here; to.y = 0f;
                yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                lunge = Mathf.Clamp(to.magnitude - stop, 0f, lungeMax);
            }
            else { yaw = lookYaw; lunge = lungeMax * MeleeFeel.LungeEmpty; }
            lungeDone = 0f;
            float cur = tr.eulerAngles.y;
            tr.rotation = Quaternion.Euler(0f, cur + Mathf.Clamp(Mathf.DeltaAngle(cur, yaw), -MeleeFeel.PreTurnMax, MeleeFeel.PreTurnMax), 0f);
        }

        void Contact(Transform tr, IOnFootFighter f)
        {
            int n = f.Strike(tr.position, tr.forward, range, minDot, f.BaseDamage * mult, knock, stagger, heavy);
            if (n > 0) Hits += n; else Whiffs++;
        }

        // Given up (a hit that staggers him, his death, the weapon put away).
        public void Cancel(HumanoidBody body)
        {
            contactAt = -1f; endAt = -10f; Now = State.Free; Phase = BlowPhase.None; readyAt = 0f;
            if (Guarding && body != null) { body.SetGuard(false); body.SetFistGuard(false); }
            Guarding = false;
        }
    }
}
