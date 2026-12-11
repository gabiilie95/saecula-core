using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The town notices you (the owner, 2026-12-10: people "which react to you"; the audit's stage P4, findings T1, T5 and B2; docs/plans/town-notices-leader.md). Until now nobody reacted to the leader on foot
    // before he touched them (RtsUnit.Col2Glance), except that a STANDING person's idle life turned the head's yaw to him now and then (HumanoidBody.Loco2, L2Look: the unit's place, no height, no share, no pace).
    // This is a layer of its own after the idle life, for every body that is not the leader's (townsfolk, soldiers at ease, the capital's HumanoidBody figures; the instanced CityCrowds figures have no bones):
    //   LOOK    a body that stands or strolls turns the neck and the head (40% and 60%, a few degrees of chest past 30) to the leader's HEAD when he is within NoticeRules.LookRange and within LookCone of its
    //           facing: in over 0.35 s, out over 0.6 s, at most 55 degrees of yaw and 15 of pitch, held 1.5 to 4 s and then left for 3 to 7 s (the body's seed). Six in ten notice a man who walks by;
    //           everybody notices one who runs past within 3 m or has his weapon out.
    //   WARY    a civilian the leader comes at at a run (4.5 m/s and more, closing, within 3 m) or stands by with a drawn weapon (2.5 m) leans the trunk away from him, at most 5 degrees, and looks for as long.
    //   DANGER  a civilian within 9 m of a blow that lands (ImpactLock.Contact tells one place and time: NoticeClash) looks toward it for 1 to 2.5 s; a soldier that near a fight does not look at the leader.
    // It sits ON TOP of the idle life's head (drift, glance, L2Look): at full weight the head's yaw is the notice's mark, whatever the life had turned (NoticeRules.Added), so the two never add up past the cap.
    // The trunk limit (HumanoidBody.TrunkLimit, 20 degrees, a blow or the fighting jog only) runs after this and is not reached: the chest's share is a turn about the body's up, the lean is 5 degrees.
    // Cost: for a body at the Full level near the camera a few tests a frame and a decision five times a second (a distance and an angle); while it looks, up to seven turns on the trunk solver's ledger. The
    // leader is found once a frame for everybody (NoticeFindLeader). No allocation, no random numbers. Cosmetic and local: bones only; the unit is not moved or turned, nothing reaches the hit resolution, the
    // wire or the saves. ANCIENT_NOTICE=0: as before.
    public partial class HumanoidBody
    {
        public static bool NoticeOn = Switches.Bool("ANCIENT_NOTICE", true, false);
        public static float NoticeShare = NoticeRules.Share;                 // (the tests set 1: everybody notices)
        public const int NoticeNone = 0, NoticeLeader = 1, NoticeWary = 2, NoticeDanger = 3;

        // ---- the leader on foot whose view this machine shows, found once a frame
        static int nlFrame = -1;
        static bool nlHas, nlDrawn;
        static IOnFootLeader nlCtl;
        static HumanoidBody nlBody;
        static Vector3 nlPos, nlHead, nlVel, nlPrev;
        static float nlPace, nlPrevTime = -100f;
        public static bool NoticeLeaderFound { get { NoticeFindLeader(); return nlHas; } }
        public static float NoticeLeaderPace { get { NoticeFindLeader(); return nlHas ? nlPace : 0f; } }
        public static bool NoticeLeaderDrawn { get { NoticeFindLeader(); return nlHas && nlDrawn; } }

        // ---- the last blow that landed anywhere (one place and time, tested by each body)
        static Vector3 clashAt;
        static float clashTime = -100f;
        static int clashCount;
        public static int NoticeClashes => clashCount;
        /// <summary>A blow has landed at this place (ImpactLock.Contact). Three writes.</summary>
        public static void NoticeClash(Vector3 at) { clashAt = at; clashTime = Time.time; clashCount++; if (clashCount == 0) clashCount = 1; }

        // ---- this body
        float noticeW, noticeYaw, noticePitch, noticeLeanW, noticeLeanDeg, noticeLeanGoal, noticeThinkAt, noticeUntil, noticeNext;
        Vector3 noticeLeanDir, noticeLeanDirGoal;
        int noticeKind, noticeCount;
        bool noticeLive, noticeLooking, noticeMissed, noticeHeld;
        Quaternion noticeNeckWrote;
        /// <summary>How far the look is in (0 to 1).</summary>
        public float NoticeWeight => noticeW;
        /// <summary>The look's own angle, degrees to the right of the body's facing and up (the mark, capped: NoticeRules.YawMax, PitchMax).</summary>
        public float NoticeYaw => noticeYaw;
        public float NoticePitch => noticePitch;
        /// <summary>Degrees the trunk leans away now (a wary civilian).</summary>
        public float NoticeLean => noticeLeanDeg * noticeLeanW;
        /// <summary>What is looked at now: NoticeNone, NoticeLeader, NoticeWary or NoticeDanger.</summary>
        public int NoticeKind => noticeKind;
        /// <summary>What the layer asks this frame, degrees: the yaw it adds to the head line on top of the idle life's (chest, neck and head together) and the chest's share of it.</summary>
        public float NoticeAddedYaw { get; private set; }
        public float NoticeChestYaw { get; private set; }
        public static int NoticeLooks;                                       // (the tests' census: looks begun, ever)

        uint NoticeSeed => idleWho != 0 ? idleWho : ownSeed != 0 ? ownSeed : 0x51ED270Bu;
        bool NoticeCivil => idleRole == IdleRole.CivilMan || idleRole == IdleRole.CivilWoman || idleRole == IdleRole.Worker;

        static void NoticeFindLeader()
        {
            int f = Time.frameCount;
            if (f == nlFrame) return;
            nlFrame = f;
            var c = OnFootHost.Leader();          // (the local leader on foot, else the possessed hero: Rts/OnFootHost.cs)
            if (c == null || c is Object o && o == null || !c.isActiveAndEnabled || !c.LeaderAlive) { nlHas = false; nlCtl = null; nlBody = null; return; }
            Vector3 p = c.transform.position;
            float now = Time.time, gap = now - nlPrevTime;
            if (c == nlCtl && gap > 1e-4f && gap < 0.5f) { Vector3 v = (p - nlPrev) / gap; v.y = 0f; nlVel = Vector3.ClampMagnitude(v, 12f); }
            else nlVel = Vector3.zero;                                         // (a new leader, a pause, a first frame: no way known)
            nlPrev = p; nlPrevTime = now; nlCtl = c; nlPos = p;
            nlPace = c.Pace; nlDrawn = !c.WeaponAway;
            var b = c.Body; nlBody = b;
            var head = b != null ? b.Bone(HumanBodyBones.Head) : null;
            nlHead = head != null ? head.position : p + Vector3.up * 1.6f;
            nlHas = true;
        }

        // Where the layer may touch the pose: the idle life's rule (near, seen, the Full level, not the eyes' own body), for people who stand or stroll and do nothing else.
        bool NoticeWanted()
        {
            if (mounted || animator == null || animBand != AnimLod.Full) return false;
            if (L2Leader || idleRole == IdleRole.Rider || idleRole == IdleRole.Show) return false;          // (the leader's own body, a body the dev tools hold to the clips, a figure put up to be judged)
            if (FixAlways) { if (animator.cullingMode != AnimatorCullingMode.AlwaysAnimate && !LodSeen) return false; }
            else if (!(fixDetail && LodSeen)) return false;
            if (cadenceSpeed > L2LifeWalkMax) return false;                                                 // (he runs: his head is the run's)
            if (stance == Stance.Sword || stance == Stance.Bow) return false;                               // (the fighting stance: his eyes are on the foe)
            if (Acting || InWork || holding || backward) return false;
            if (guardW > 0.02f || guardGoal > 0.02f || fistW > 0.01f || climbWeight > 0.01f || aimTool != null || raisedTool != null) return false;
            if (CineCalm && CineCalmOn) return false;                                                       // (a cinematic holds its people's heads to the clip)
            if (FirstPersonPose.For(this)) return false;
            return true;
        }

        /// <summary>Why the layer does nothing for this body now (the tests' and the diagnostics' sentence; null: it may).</summary>
        public string NoticeWhyNot()
        {
            if (!NoticeOn) return "ANCIENT_NOTICE is off";
            if (mounted) return "mounted";
            if (animator == null) return "no animator";
            if (animBand != AnimLod.Full) return "not at the Full animation level";
            if (L2Leader) return "the leader's body (or held to the clips)";
            if (idleRole == IdleRole.Rider || idleRole == IdleRole.Show) return "a rider or a show figure";
            if (FixAlways ? animator.cullingMode != AnimatorCullingMode.AlwaysAnimate && !LodSeen : !(fixDetail && LodSeen)) return "not near or not seen";
            if (cadenceSpeed > L2LifeWalkMax) return "running";
            if (stance == Stance.Sword || stance == Stance.Bow) return "in the fighting stance";
            if (Acting || InWork || holding || backward) return "acting, working, holding or backing away";
            if (guardW > 0.02f || guardGoal > 0.02f || fistW > 0.01f || climbWeight > 0.01f || aimTool != null || raisedTool != null) return "guard, fists, climb, aim or a raised tool";
            if (CineCalm && CineCalmOn) return "a cinematic holds the head";
            if (FirstPersonPose.For(this)) return "the eyes' own body";
            NoticeFindLeader();
            return nlHas ? null : "no leader on foot is found";
        }

        void NoticeClear()
        {
            noticeW = noticeLeanW = noticeLeanDeg = 0f; noticeKind = NoticeNone; noticeLooking = false; noticeMissed = false; noticeLive = false; noticeHeld = false;
            NoticeAddedYaw = 0f; NoticeChestYaw = 0f;
        }

        // Five times a second: what, if anything, this body looks at.
        void NoticeThink(float now)
        {
            uint seed = NoticeSeed;
            bool civil = NoticeCivil;
            Vector3 here = transform.position;
            float facing = transform.eulerAngles.y;
            int kind = NoticeNone;
            bool fightNear = false;

            // a blow that landed near
            if (clashCount != 0)
            {
                float age = now - clashTime;
                if (age >= 0f && age < NoticeRules.DangerMax)
                {
                    float cx = clashAt.x - here.x, cz = clashAt.z - here.z, cd = Mathf.Sqrt(cx * cx + cz * cz);
                    fightNear = cd <= NoticeRules.DangerRange;
                    if (civil && NoticeRules.DangerLooks(seed, clashCount, cd, age) && NoticeRules.InCone(Mathf.DeltaAngle(facing, Mathf.Atan2(cx, cz) * Mathf.Rad2Deg), NoticeRules.DangerCone)) kind = NoticeDanger;
                }
            }

            // the leader
            NoticeFindLeader();
            bool near = false;
            if (nlHas && (object)nlBody != (object)this && !(fightNear && !civil))          // (a soldier beside a fight keeps his eyes on it)
            {
                float dx = nlPos.x - here.x, dz = nlPos.z - here.z, dist = Mathf.Sqrt(dx * dx + dz * dz);
                if (dist <= NoticeRules.LookRange && dist >= NoticeRules.LookNearest && Mathf.Abs(nlPos.y - here.y) <= NoticeRules.LookHeight)
                {
                    float closing = -(nlVel.x * dx + nlVel.z * dz) / dist;           // m/s of his way that is toward this body
                    if (civil && NoticeRules.Wary(dist, nlPace, closing, nlDrawn))
                    {
                        kind = NoticeWary; near = true;
                        noticeLeanGoal = NoticeRules.WaryLean(dist);
                        noticeLeanDirGoal = new Vector3(-dx / dist, 0f, -dz / dist);
                        if (noticeLeanW <= 0.001f) { noticeLeanDir = noticeLeanDirGoal; noticeLeanDeg = noticeLeanGoal; }
                    }
                    else if (NoticeRules.InCone(Mathf.DeltaAngle(facing, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg), NoticeRules.LookCone))
                    {
                        near = true;
                        if (noticeLooking && now >= noticeUntil) { noticeLooking = false; noticeMissed = false; noticeNext = now + NoticeRules.PauseSeconds(seed, noticeCount); }
                        if (!noticeLooking && (now >= noticeNext || (noticeMissed && NoticeRules.Forced(dist, nlPace, nlDrawn))))
                        {
                            noticeCount++;
                            if (NoticeRules.Notices(seed, noticeCount, dist, nlPace, nlDrawn, NoticeShare)) { noticeLooking = true; noticeMissed = false; noticeUntil = now + NoticeRules.HoldSeconds(seed, noticeCount); NoticeLooks++; }
                            else { noticeMissed = true; noticeNext = now + NoticeRules.PauseSeconds(seed, noticeCount); }          // (not this time: another chance after the pause, or at once if he runs or draws)
                        }
                        if (noticeLooking && kind == NoticeNone) kind = NoticeLeader;
                    }
                }
            }
            if (!near && noticeLooking) { noticeLooking = false; noticeMissed = false; noticeNext = now + NoticeRules.PauseSeconds(seed, noticeCount); }          // (he has gone, or is behind: the look is over)
            noticeKind = kind;
        }

        // After the idle life (HumanoidBody.Passes, PassTrunk).
        void ApplyNotice()
        {
            if (!NoticeOn) { if (noticeLive || noticeKind != NoticeNone || noticeLooking) NoticeClear(); return; }
            bool can = NoticeWanted();
            if (!can && !noticeLive) { noticeKind = NoticeNone; noticeLooking = false; return; }
            float dt = Time.deltaTime * LocalTime, now = Time.time;
            if (!can) { noticeKind = NoticeNone; noticeLooking = false; }
            else if (now >= noticeThinkAt)
            {
                noticeThinkAt = now + NoticeRules.ThinkEvery * (0.75f + 0.5f * NoticeRules.Unit(NoticeSeed, 299));          // (each body at its own beat)
                NoticeThink(now);
            }

            // ---- the mark, every frame while something is looked at: its bearing from the body's facing and its height from the eyes
            Vector3 up = transform.up;
            var headBone = Bone(HumanBodyBones.Head);
            bool look = noticeKind != NoticeNone;
            if (look && noticeKind != NoticeDanger && !nlHas) look = false;          // (the leader went between two decisions)
            if (look)
            {
                Vector3 mark = noticeKind == NoticeDanger ? clashAt + Vector3.up * 1.2f : nlHead;
                Vector3 here = transform.position;
                Vector3 eyes = headBone != null ? headBone.position : here + up * (1.55f * ScaleY);
                float gx = mark.x - here.x, gz = mark.z - here.z, ex = mark.x - eyes.x, ez = mark.z - eyes.z;
                float yawMark = NoticeRules.YawTarget(Mathf.DeltaAngle(transform.eulerAngles.y, Mathf.Atan2(gx, gz) * Mathf.Rad2Deg));
                float pitchMark = NoticeRules.PitchTarget(NoticeRules.Elevation(mark.y - eyes.y, Mathf.Sqrt(ex * ex + ez * ez)));
                if (noticeW <= 0.001f) { noticeYaw = yawMark; noticePitch = pitchMark; }          // (a new look starts on its mark: the weight is nothing yet)
                else { noticeYaw = NoticeRules.Slew(noticeYaw, yawMark, dt); noticePitch = NoticeRules.Slew(noticePitch, pitchMark, dt); }
            }
            bool wary = noticeKind == NoticeWary && look;
            noticeW = NoticeRules.Ease(noticeW, look, dt);
            noticeLeanW = NoticeRules.WaryEase(noticeLeanW, wary, dt);
            if (noticeW <= 0.001f && noticeLeanW <= 0.001f) { noticeW = noticeLeanW = 0f; noticeLive = false; noticeHeld = false; NoticeAddedYaw = 0f; NoticeChestYaw = 0f; return; }
            noticeLive = true;
            if (noticeLeanW > 0.001f)
            {
                noticeLeanDeg = Mathf.MoveTowards(noticeLeanDeg, noticeLeanGoal, 10f * dt);
                Vector3 dir = Vector3.Lerp(noticeLeanDir, noticeLeanDirGoal, Mathf.Min(1f, 8f * dt));
                if (dir.sqrMagnitude > 1e-4f) noticeLeanDir = dir.normalized;
            }

            // ---- what it asks of the bones (worked out before the bones are looked at: the tests read it where no bone moves)
            float falx = carryFalx ? Mathf.Clamp01(carryW) : 0f;                      // (a falx across the shoulder rests by the head: its bearer's head does not turn, as in the idle life)
            float lifeYaw = lifeW > 0.001f ? LifeLast.yaw : 0f;
            float add = NoticeRules.Added(lifeYaw, noticeYaw, noticeW) * (1f - falx);
            NoticeRules.Split(lifeYaw + add, out float chestAll, out _, out _);
            float chest = chestAll * noticeW * (1f - falx);
            if (chest * add <= 0f) chest = 0f; else if (Mathf.Abs(chest) > Mathf.Abs(add)) chest = add;          // (the chest goes the layer's way and never turns more than the layer adds)
            float rest = add - chest;
            float pitch = noticePitch * noticeW * (1f - falx);
            NoticeAddedYaw = add; NoticeChestYaw = chest;

            // ---- the bones
            var neck = Bone(HumanBodyBones.Neck);
            if (headBone == null || neck == null) return;
            if (noticeHeld && neck.localRotation == noticeNeckWrote) return;          // (the neck is as this layer left it: the animator did not write the bones this frame, and the turn must not pile up; the idle life's rule)
            bool upper = Bone(HumanBodyBones.UpperChest) != null;
            trunkDefer = true;                                                    // (one turn for each bone, as the idle life does: HumanoidBody.Solvers)
            if (noticeLeanW > 0.001f)
            {
                Vector3 axis = Vector3.Cross(up, noticeLeanDir);                      // (a turn about it tips the body's up toward the way he leans)
                float lean = Mathf.Min(noticeLeanDeg, NoticeRules.WaryLeanMax) * noticeLeanW;
                if (axis.sqrMagnitude > 1e-6f && lean > 0.01f)
                {
                    axis.Normalize();
                    Rotate(HumanBodyBones.Spine, axis, lean * (upper ? 0.4f : 0.5f)); Rotate(HumanBodyBones.Chest, axis, lean * (upper ? 0.35f : 0.5f));
                    if (upper) Rotate(HumanBodyBones.UpperChest, axis, lean * 0.25f);
                }
            }
            if (Mathf.Abs(chest) > 0.01f) Rotate(upper ? HumanBodyBones.UpperChest : HumanBodyBones.Chest, up, chest);
            Rotate(HumanBodyBones.Neck, up, rest * NoticeRules.NeckShare); Rotate(HumanBodyBones.Head, up, rest * NoticeRules.HeadShare);
            if (Mathf.Abs(pitch) > 0.01f)
            {
                Vector3 side = Quaternion.AngleAxis(lifeYaw + add, up) * transform.right;          // (the head's own right once it is turned: up and down along the way he looks)
                Rotate(HumanBodyBones.Neck, side, -pitch * NoticeRules.NeckShare); Rotate(HumanBodyBones.Head, side, -pitch * NoticeRules.HeadShare);          // (a positive turn about the right looks down: HumanoidBody.HeadNod)
            }
            TrunkEnd();
            noticeHeld = Mathf.Abs(rest) * NoticeRules.NeckShare + Mathf.Abs(pitch) * NoticeRules.NeckShare > 0.5f;
            noticeNeckWrote = neck.localRotation;
            if (noticeHeld) { lifeNeckWrote = noticeNeckWrote; lifeNeckHeld = true; }          // (the idle life's own test of "the animator did not write" reads the neck as the two layers left it)
        }
    }
}
