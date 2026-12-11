using System.Collections.Generic;
using UnityEngine;

namespace Ancient.Rts
{
    // Work with a tool or by hand: felling, breaking stone, building, picking and reaping. Each is a clip keyed for it in Blender on the
    // Mixamo skeleton (tools/blender/make_work_clips.py) and fitted to what is being worked on after the animator:
    //   * a stroke is one play of the clip over the whole body, from a ready pose back to it: the feet planted apart, the weight going back
    //     as the tool rises and forward into the blow. Between strokes the body holds the ready pose, so strokes follow one another through
    //     it without a seam. The work eases in from walking or standing over WorkFade, and out again when it stops or the body moves off;
    //   * the striking part (the axe's bit, the pick's point, the hammer's face, the sickle's edge, the picking hand) is brought onto the
    //     point it should strike (`workAim`): both hands move by the difference between that point and where this body's stroke puts it
    //     (learnt from its own strokes, the first seeded from WorkInfo), the arms following by a two-bone solve, the fists keeping their turn;
    //   * the second hand stays closed on the shaft of a two-handed tool;
    //   * on uneven ground each foot goes onto the ground under it: the hips come down for the lower foot, the knees take the rest.
    // The tool rides in the right fist as BodyVisuals holds it for work: the shaft across the fist from the little finger to the forefinger,
    // the edge (the point, the face) the way the back of the fist points; the clips are keyed to that grip.
    public partial class HumanoidBody
    {
        public enum Work { Chop, Mine, Hammer, Pick, Reap }

        public struct WorkInfo
        {
            public string clip;
            public float blow, quick;           // fractions of the clip: the blow, and where a stroke struck at once (the founder's) starts
            public float leftGrip;              // where the second fist closes on the shaft, along it from the tool's origin; NaN for one hand
            public Vector3 strike;              // the striking part in the tool's own frame (UnitArt.BuildWeapon), or by hand in the right fist's
            public Vector3 seed;                // where it is at the blow, in the body's own frame at scale 1 (measured on the male body)
            public bool free;                   // a one-handed loop of the UAL2 library: the tool sits in the right fist as the clip turns it (StrokeTurn), the left hand is brought onto the shaft each frame (HoldShaft)
        }

        // From make_work_clips.py (frames of the blow and of the top of the wind-up) and UnitArt (the striking parts); the seeds from
        // AnimationLab's work section.
        public static readonly Dictionary<Work, WorkInfo> Works = new Dictionary<Work, WorkInfo>
        {
            [Work.Chop] = new WorkInfo { clip = "Work_Chop", blow = 21f / 36f, quick = 15f / 36f, leftGrip = -0.13f, strike = new Vector3(0f, -0.155f, 0.85f), seed = new Vector3(0.37f, 1.16f, 1.17f) },
            [Work.Mine] = new WorkInfo { clip = "Work_Mine", blow = 24f / 39f, quick = 13f / 39f, leftGrip = -0.13f, strike = new Vector3(0f, -0.35f, 0.82f), seed = new Vector3(0.29f, 0.56f, 1.06f) },
            [Work.Hammer] = new WorkInfo { clip = "Work_Hammer", blow = 14f / 24f, quick = 9f / 24f, leftGrip = float.NaN, strike = new Vector3(0f, -0.07f, 0.34f), seed = new Vector3(0.16f, 1.09f, 0.71f) },
            [Work.Reap] = new WorkInfo { clip = "Work_Reap", blow = 22f / 48f, quick = 12f / 48f, leftGrip = float.NaN, strike = new Vector3(0f, -0.12f, 0.22f), seed = new Vector3(-0.26f, 0.35f, 0.67f) },
            [Work.Pick] = new WorkInfo { clip = "Work_Pick", blow = 15f / 54f, quick = 8f / 54f, leftGrip = float.NaN, strike = Vector3.zero, seed = new Vector3(0.18f, 1.02f, 0.56f) },
        };

        // The library's chopping and mining loops (ANCIENT_UAL2_STROKES, Rts/Ual2Clips.cs) for the people who work with them (the plain stroke of a villager's job): one-handed loops that the tool is held to
        // and the second hand brought onto each frame (HoldShaft). The founder's rhythm and quick blows (wind-up, WorkBlowAt, the learnt strikes) stay on the keyed clips above. blow: the contact (lab ual2grip),
        // seed: where the bit is at it (the lab's learnt values on the male body).
        public static readonly Dictionary<Work, WorkInfo> FreeLoops = new Dictionary<Work, WorkInfo>
        {
            [Work.Chop] = new WorkInfo { clip = "TreeChopping_Loop", blow = Ual2Clips.ChopBlow, quick = 0f, free = true, leftGrip = -0.13f, strike = new Vector3(0f, -0.155f, 0.85f), seed = new Vector3(-0.258f, 0.985f, 1.005f) },
            [Work.Mine] = new WorkInfo { clip = "Mining_Loop", blow = Ual2Clips.MineBlow, quick = 0f, free = true, leftGrip = -0.13f, strike = new Vector3(0f, -0.35f, 0.82f), seed = new Vector3(-0.024f, 0.224f, 0.944f) },
        };
        bool workFree;                                              // the stroke now is one of FreeLoops
        WorkInfo InfoNow => workTown ? townNow.Info(Works[workNow]) : workFree ? FreeLoops[workNow] : Works[workNow];
        public bool WorkIsFree => workFree && InWork;
        public float LastCycle { get; private set; }               // the length of the last stroke at its own pace (a villager's cadence)

        public static float WorkFade = Ancient.Combat.ResponseTable.WorkFade, WorkReach = 0.4f, HammerReach = 0.12f, WorkShiftRate = 0.8f;     // seconds; metres (at full size); metres a second
        public static bool WorkRigOn = true;

        // Where the stroke should land: given where this body's stroke would put the striking part (world), the point on what is being worked
        // that it should strike instead. Set by whoever gives the work (RtsUnit, HeroActions); null strikes wherever the clip puts it.
        public System.Func<Vector3, Vector3> workAim;
        // The tool in the right fist while working (see HoldWorkTool); null for work by hand. What hangs from the left fist meanwhile
        // (the forager's basket), kept upright.
        public Transform workTool, workHeld;
        public float workHeldSlide;                                  // where along the held tool's z the left fist closes (tongs); 0 for the basket
        Quaternion workGripBase = Quaternion.identity;
        Vector3 workGripAt;
        float workSlide;

        // The tool held for work: `tool` hangs from the right fist's anchor, `fist` is the middle of the fist in that anchor's frame, `slide`
        // how far along the shaft from the tool's origin the fist closes. Null puts it away.
        public void HoldWorkTool(Transform tool, Vector3 fist, float slide)
        {
            workTool = tool;
            if (tool == null) return;
            workGripBase = WorkGrip(tool.parent);
            workGripAt = fist; workSlide = slide;
            PlaceTool(workGripBase * GripTurn(build));
        }

        void PlaceTool(Quaternion local)
        {
            workTool.localRotation = local;
            workTool.localPosition = workGripAt - local * new Vector3(0f, 0f, workSlide);
        }
        // Far from the camera the fitting is skipped (BodyVisuals' level of detail).
        public bool workDetail = true;
        public bool fixDetail = true;                  // near enough for the foot fixes (BodyVisuals.FixDistance)

        static readonly Dictionary<long, Vector3> learnt = new Dictionary<long, Vector3>();
        // The turn between the work grip read off a right hand's fingers and the one its strokes hold the tool in (the line of the two fists on
        // a two-handed tool), per build of body: the fingers of these bodies do not lie in the hand as the X Bot's do, the line of the fists does.
        // Learnt from the two-handed strokes; seeded from AnimationLab's work section.
        static readonly Dictionary<BodyBuild, Quaternion> gripTurn = new Dictionary<BodyBuild, Quaternion>
        {
            [BodyBuild.Male] = Quaternion.identity, [BodyBuild.Female] = Quaternion.identity,
        };
        // (A bound on the learnt turn, GripTurnMax degrees, is off: 40 left the tool of a stroke's first frames off the second fist by 20 cm, and a one-handed tool no longer takes the turn.)
        public static float GripTurnMax = 180f;
        public static Quaternion GripTurn(BodyBuild b) => gripTurn.TryGetValue(b, out var q) ? Quaternion.RotateTowards(Quaternion.identity, q, GripTurnMax) : Quaternion.identity;
        static long LearntKey(Work w, BodyBuild b, bool free = false) => (long)w * 4 + (long)b + (free ? 64 : 0);

        Work workNow;
        bool strokeOn;
        float strokeT, strokeLen, strokeFrom, lastU;
        Vector3 lastStrike, workShift;
        int movingFor;                                              // frames the body has been moving while at work (see Move)
        public bool InWork => fullCh != null && fullCh.Active && fullCh.work;
        public Work WorkNow => workNow;

        // The stroke for a kind of work (a field is reaped, anything else gathered by hand is picked).
        public static Work WorkFor(Ancient.Combat.WorkKind k, bool reaping) => k == Ancient.Combat.WorkKind.Chop ? Work.Chop : k == Ancient.Combat.WorkKind.Mine ? Work.Mine
                                                                         : k == Ancient.Combat.WorkKind.Hammer ? Work.Hammer : reaping ? Work.Reap : Work.Pick;

        public static AnimationClip WorkClip(Work w) => Works.TryGetValue(w, out var i) ? Clip(i.clip) : null;
        // The length of one stroke at its own pace (the cadence of a villager's work), or 0 when there is no clip for it.
        public static float WorkCycle(Work w) { var c = WorkClip(w); return c != null ? c.length : 0f; }

        // A stroke of `w`: plays it and returns the seconds from now until its blow lands, or -1 when there is no clip (the built-in swing then).
        // A stroke struck at once (the founder's plain blow) starts from the top of the wind-up; one in the founder's rhythm (HandWork) from as far
        // as the wind-up got (`windup`, 0 to 1), the whole stroke played in `rhythmSeconds`, as the rhythm times its blows (WorkBlowAt, WorkRaiseAt).
        public float Stroke(Work w, bool quick, float windup = -1f, float rhythmSeconds = 0.5f, int trade = 0)
        {
            if (mounted || !Works.TryGetValue(w, out var info)) return -1f;
            bool town = TownsfolkStroke(w, quick, windup, trade, out var townInfo, out var take);                  // (a trade's Townsfolk clip: HumanoidBody.Townsfolk.cs)
            bool free = !town && Ual2Clips.Strokes && !quick && windup < 0f && FreeLoops.TryGetValue(w, out var loop) && Clip(loop.clip) != null;
            if (town) info = townInfo; else if (free) info = FreeLoops[w];
            var clip = Clip(info.clip);
            if (clip == null) return -1f;
            float from = windup >= 0f ? info.quick * Mathf.Clamp01(windup) : quick ? info.quick : 0f;
            float whole = windup >= 0f ? rhythmSeconds : clip.length;
            if (town && windup >= 0f)
            {
                // the rhythm's beat: the contact must land when the keyed rhythm says (HandWork.DelayFor: WorkBlowAt less the raise left), so this clip's wind-up is compressed or stretched to meet it, the recovery goes at the same pace
                var kind = KindOf(w); float wu = Mathf.Clamp01(windup);
                float due = rhythmSeconds * Mathf.Max(0.02f, WorkBlowAt(kind) - WorkRaiseAt(kind) * wu);
                whole = Mathf.Clamp(due / Mathf.Max(0.02f, info.blow - from), 0.15f, clip.length * 2f);
            }
            float length = (1f - from) * whole;
            if (!InWork) { workShift = Vector3.zero; shaftAt = float.NaN; shiftEaseUntil = town ? Time.time + WorkFade : 0f; }                  // a fresh start: nothing carried over from the last work
            if (!Play(info.clip, length, true, from, 1f)) return -1f;
            fullCh.work = true;
            workNow = w; workFree = free; workTown = town; townNow = take;
            LastCycle = clip.length;
            raisingKeyed = false;
            strokeOn = true; strokeT = 0f; strokeLen = length; strokeFrom = from; lastU = -1f;
            return (info.blow - from) * whole;
        }

        // The founder's wind-up in the hand-work rhythm (HoldWork, every frame while its ring closes): the stroke's own clip held at `windup` (0 to 1)
        // of the way from the ready pose to the top of the wind-up, unless a stroke is still under way. False when the work has no clip.
        bool raisingKeyed;
        bool RaiseKeyed(Ancient.Combat.WorkKind kind, float windup)
        {
            var w = WorkFor(kind, false);
            if (mounted || !Works.TryGetValue(w, out var info)) return false;
            if (LeaderRhythmClips) info = RhythmInfo(w);          // (the clip a villager plays for it: Rts/HumanoidBody.Townsfolk.cs)
            var clip = Clip(info.clip);
            if (clip == null) return false;
            raisingKeyed = true;
            if (InWork && workNow == w && strokeOn && strokeT < strokeLen) return true;          // the blow is still being struck
            if (!InWork || workNow != w || ActionClip(true, out _) != info.clip)
            {
                if (!InWork) workShift = Vector3.zero;
                if (!Play(info.clip, clip.length, true, 0f, 1f)) return false;
                fullCh.work = true;
                workNow = w; workFree = false; workTown = false;
                if (LeaderRhythmClips && info.clip != Works[w].clip) { workTown = true; townNow = TownsfolkClips.Pick(w, 0, townsfolkWho); }
            }
            strokeOn = false;
            HoldAt(info.quick * Mathf.Clamp01(windup) * clip.length);
            return true;
        }

        void LowerKeyed()
        {
            if (!raisingKeyed) return;
            raisingKeyed = false;
            EndWork(WorkFade);
        }

        // Where the clip of a kind of tool work has its blow, or the top of its wind-up (fractions of it); null with no clip.
        static float? KeyedAt(Ancient.Combat.WorkKind kind, bool raise)
        {
            var w = WorkFor(kind, false);
            if (!Works.TryGetValue(w, out var info) || Clip(info.clip) == null) return null;
            return raise ? info.quick : info.blow;
        }

        // The work stops: the body eases out of it over `seconds`.
        public void EndWork(float seconds)
        {
            movingFor = 0;
            if (!InWork) return;
            CutShort(true, seconds);
            strokeOn = false;
        }

        // What has been learnt of a stroke on a build of body (in its own frame at scale 1), for the lab.
        public static bool Learnt(Work w, BodyBuild b, out Vector3 local, bool free = false) => learnt.TryGetValue(LearntKey(w, b, free), out local);

        // Where this body's stroke puts the striking part at the blow (world), as learnt from its own strokes.
        public Vector3 ExpectedStrike(Work w)
        {
            if (!learnt.TryGetValue(workTown && w == workNow ? LearntKeyNow : LearntKey(w, build, workFree), out var local)) local = workTown && w == workNow ? SeedNow : (workFree ? FreeLoops[w] : Works[w]).seed;
            return transform.TransformPoint(local);
        }

        // The striking part now (world): on the tool in the right fist, or the right fist's middle for work by hand.
        Vector3 StrikeNow(in WorkInfo info)
        {
            if (workTool != null) return workTool.TransformPoint(info.strike);
            return FistMiddle(false);
        }

        // The middle of a closed fist (as HumanoidDress.GripPoint finds it). (The bones are kept: it is asked for several times a frame by each of the rigs.)
        // The body's size, read once a frame (the rigs ask for it a dozen times each).
        int scaleTick; float scaleY;
        float ScaleY { get { if (scaleY <= 0f || (++scaleTick & 127) == 0) scaleY = transform.lossyScale.y; return scaleY; } }          // (the size is read again every so many asks, not at each: a native call)
        Transform[] fistL, fistR;
        Vector3 fistKL, fistKR;                     // the middle of the knuckles in the hand's own frame, at body scale 1 (the knuckle joints do not move in the hand: only the fingers turn)
        // The middle of a closed fist: the knuckles' middle, a little along from the wrist, and a little out of the palm. Read off the hand's own place and turn (the knuckles' places in its frame
        // are taken once from the bones, the first time it is asked: four more reads of bones a clip has just moved, a dozen times a frame, were most of what a rig cost).
        public Vector3 FistMiddle(bool left)
        {
            var b = left ? fistL : fistR;
            if (b == null)
            {
                b = new[] { Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand), Bone(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal), Bone(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal),
                            Bone(left ? HumanBodyBones.LeftRingProximal : HumanBodyBones.RightRingProximal), Bone(left ? HumanBodyBones.LeftLittleProximal : HumanBodyBones.RightLittleProximal) };
                Vector3 k = (b[1].position + b[2].position + b[3].position + b[4].position) * 0.25f;
                Vector3 kl = Quaternion.Inverse(b[0].rotation) * (k - b[0].position) / Mathf.Max(0.01f, transform.lossyScale.y);
                if (left) { fistL = b; fistKL = kl; } else { fistR = b; fistKR = kl; }
            }
            Transform hand = b[0];
            Vector3 c = ((left ? fistKL : fistKR) * OnFootHost.GripAlong(left) + (left ? Vector3.left : Vector3.right) * OnFootHost.GripDepth(left)) * ScaleY;
            return hand.position + hand.rotation * c;
        }
#if UNITY_EDITOR
        // The same read off the bones as it was (the lab compares the two).
        public float FistMiddleError(bool left)
        {
            FistMiddle(left);
            var b = left ? fistL : fistR;
            Transform hand = b[0];
            Vector3 k = (b[1].position + b[2].position + b[3].position + b[4].position) * 0.25f;
            Vector3 exact = hand.position + (k - hand.position) * OnFootHost.GripAlong(left) + hand.TransformDirection(left ? Vector3.left : Vector3.right).normalized * OnFootHost.GripDepth(left) * transform.lossyScale.y;
            return (exact - FistMiddle(left)).magnitude;
        }
#endif

        // The tool's turn in the right fist for work, in the frame of `anchor` (the fist's anchor the tool hangs from): the shaft (+z) from the
        // little finger to the forefinger, the edge (-y) the way the back of the fist points. Read off the hand's bones, whatever their pose.
        public Quaternion WorkGrip(Transform anchor)
        {
            Vector3 wrist = Bone(HumanBodyBones.RightHand).position;
            Vector3 index = Bone(HumanBodyBones.RightIndexProximal).position, little = Bone(HumanBodyBones.RightLittleProximal).position;
            Vector3 knuckles = (index + little + Bone(HumanBodyBones.RightMiddleProximal).position + Bone(HumanBodyBones.RightRingProximal).position) * 0.25f;
            Vector3 across = (index - little).normalized;
            Vector3 back = Vector3.ProjectOnPlane(knuckles - wrist, across).normalized;
            return Quaternion.Inverse(anchor.rotation) * Quaternion.LookRotation(across, -back);
        }

        // ---- after the animator

        void ApplyWorkRig()
        {
            if (workHeld != null)
            {
                workHeld.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, Vector3.up), Vector3.up);
                if (workHeldSlide != 0f) workHeld.position = FistMiddle(true) - workHeld.rotation * new Vector3(0f, 0f, workHeldSlide);          // (a held tool with a handle: the left fist closes that far along it, whichever way the tool is kept)
            }
            if (!InWork || !Works.ContainsKey(workNow)) { leftWorkGrip = 0f; return; }
            var info = InfoNow;
            float w = fullCh.weight;
            float lw = ShieldFreeHand;                          // how much of the left fist is the tool's (the shield on the arm has the rest: HumanoidBody.ShieldWork)
            bool twoHands = !float.IsNaN(info.leftGrip) && workTool != null;
            if (workTool != null && twoHands && WorkGripTwistOn && !info.free) TurnRightFist(w * lw);
            if (workTool != null) PoseTool(twoHands, w * lw);
            if (strokeOn)
            {
                strokeT += Time.deltaTime;
                float u = strokeFrom + (1f - strokeFrom) * Mathf.Clamp01(strokeT / Mathf.Max(0.01f, strokeLen));
                // The clip's own striking point at the blow, before anything here moves it: learnt for this build, between the frames either side.
                Vector3 now = transform.InverseTransformPoint(StrikeNow(info));
                if (!workTown && lastU >= 0f && lastU < info.blow && u >= info.blow && fullCh.weight > 0.99f && fullCh.cross <= 0f)         // (a Townsfolk clip's strike is a measured seed: bodies that are not being animated, far or culled, learnt a T-pose from it)
                    learnt[LearntKeyNow] = Vector3.Lerp(lastStrike, now, (info.blow - lastU) / Mathf.Max(1e-4f, u - lastU));
                lastU = u; lastStrike = now;
            }
            if (!WorkRigOn || !workDetail || w <= 0.001f) { leftWorkGrip = 0f; return; }

            float drop = GroundFeet(w);

            // Both hands moved by the difference between where the stroke would land and where it should (eased, so a new aim or a better
            // learnt stroke never jumps the hands).
            Vector3 want = Vector3.zero;
            if (workAim != null)
            {
                Vector3 expected = ExpectedStrike(workNow) + Vector3.up * drop;
                want = transform.InverseTransformVector(Vector3.ClampMagnitude(workAim(expected) - expected, (workNow == Work.Hammer && L2Leader ? HammerReach : WorkReach) * transform.lossyScale.y));
            }
            workShift = Vector3.MoveTowards(workShift, want, (Time.time < shiftEaseUntil ? 20f : WorkShiftRate) * Time.deltaTime);
            Vector3 shift = transform.TransformVector(workShift) * w;
            if (shift.sqrMagnitude > 1e-6f)
            {
                MoveHand(false, shift);
                if (lw > 0.001f) MoveHand(true, shift * lw);        // the second fist with it: on the shaft, or holding the work where the blow lands
            }
            // The hammer raised beside the head: the clip keys the fist at the temple, and a hammer's head there is in the skull (7.9 cm, a great helm's bucket more); the fist goes out to
            // the side as it rises (and the hammer is tipped out of the way, PoseTool).
            if (workNow == Work.Hammer && HammerOut > 0f)
            {
                float raise = FistRaise();
                if (raise > 0.01f) MoveHand(false, transform.right * (HammerOut * ScaleY * raise * w));
            }
            // The second fist turned so the shaft runs across it (the little finger toward the butt), kept where it holds the shaft.
            if (twoHands && lw > 0.001f && info.free) HoldShaft(w * lw);
            else if (twoHands && lw > 0.001f)
            {
                var hand = Bone(HumanBodyBones.LeftHand);
                Vector3 at = FistMiddle(true);
                Vector3 across = Bone(HumanBodyBones.LeftIndexProximal).position - Bone(HumanBodyBones.LeftLittleProximal).position;
                hand.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(across, workTool.forward), w * lw) * hand.rotation;
                MoveHand(true, at - FistMiddle(true));
                leftWorkGrip = w * lw;
            }
            else leftWorkGrip = 0f;
        }

        public static float HammerOut = 0f, HammerTilt = 0f;      // (off: 0.08 and 28 took the hammer's 7.5 cm out of the head, and jumped the forearm 25 cm in a frame as the fist rose past the shoulder)      // how far out (metres at full size) the raised hammer's fist goes from the temple
        public static bool WorkGripTwistOn = true;
        public static float WorkGripAngle = 55f;

        // A two-handed tool lies along the line between the fists, whatever the clip's right hand is doing; at the top of a stroke that line ran along the fingers
        // (the haft end-on to the fist, 89 degrees off the line of the knuckles). The right wrist is turned so the haft lies across the fist within WorkGripAngle.
        void TurnRightFist(float w)
        {
            var hand = Bone(HumanBodyBones.RightHand); var idx = Bone(HumanBodyBones.RightIndexProximal); var lit = Bone(HumanBodyBones.RightLittleProximal);
            if (hand == null || idx == null || lit == null) return;
            float sc = transform.lossyScale.y;
            Vector3 d = FistMiddle(false) - FistMiddle(true);
            if (d.sqrMagnitude < 0.0025f * sc * sc) return;
            d.Normalize();
            Vector3 across = (idx.position - lit.position).normalized;
            if (Vector3.Dot(across, d) < 0f) across = -across;
            float a = Vector3.Angle(across, d);
            if (a <= WorkGripAngle) return;
            Vector3 at = FistMiddle(false);
            hand.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(across, d), (a - WorkGripAngle) / a * w) * hand.rotation;
            MoveHand(false, at - FistMiddle(false));                // the fist stays where the stroke has it
        }

        // The blows of an axe, a pick or a hammer in the sword's swing (the people who work are made to fight with their tools): the clip raises the fist to the head, and a head and a
        // haft there are one inside the other (6 cm). While the fist is above the shoulder it goes a hand's breadth out to the side. Set by BodyVisuals for those tools.
        public float raisedOut;
        public Transform raisedTool;                       // the tool in that fist (set by BodyVisuals with raisedOut), turned out of the way too
        Vector3 raisedRestPos; Quaternion raisedRestRot; bool raisedMoved;
        public void SetRaisedTool(Transform tool, float outBy)
        {
            if (raisedTool != null && raisedMoved) { raisedTool.localPosition = raisedRestPos; raisedTool.localRotation = raisedRestRot; }
            raisedMoved = false;
            raisedTool = outBy > 0f ? tool : null; raisedOut = outBy;
            if (raisedTool != null) { raisedRestPos = raisedTool.localPosition; raisedRestRot = raisedTool.localRotation; }
        }
        public static float RaisedOutMax = 0f, RaisedTilt = 0f;      // (off, as the hammer's: the same offsets for the axe's overhead blow, 6 cm out of the head)
        // How far above the shoulder the right fist is, 0 to 1 over a hand's length and a bit (0 below the shoulder).
        float FistRaise()
        {
            var sho = Bone(HumanBodyBones.RightUpperArm);
            return sho == null ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sho.position.y, sho.position.y + 0.22f * ScaleY, FistMiddle(false).y));
        }
        void ApplyRaisedOut()
        {
            if (raisedTool != null && raisedMoved) { raisedTool.localPosition = raisedRestPos; raisedTool.localRotation = raisedRestRot; raisedMoved = false; }
            if (raisedOut <= 0f || !Acting || InWork || carryW > 0.01f) return;
            float k = FistRaise();
            if (k <= 0.01f) return;
            MoveHand(false, transform.right * (raisedOut * ScaleY * k));
            if (raisedTool != null && RaisedTilt > 0f)
            {
                Vector3 fist = FistMiddle(false);
                var q = Quaternion.AngleAxis(-RaisedTilt * k, transform.forward);
                raisedTool.rotation = q * raisedTool.rotation;
                raisedTool.position = fist + q * (raisedTool.position - fist);
                raisedMoved = true;
            }
        }

        // The tool in the right fist. A two-handed tool lies along the line from the left fist to the right, as the stroke holds it (the clip
        // was keyed with both fists on the shaft); while it does, the turn between that and the grip read off the fingers is learnt, and a
        // one-handed tool is held in the fingers' grip turned by it.
        float lineW;
        public static float LineRate = 1000f;        // (a ramp: 30 and under made the second fist 20 cm off the haft for two frames at the start of a work, which the smoke test of the stroke counts)
        void PoseTool(bool twoHands, float w)
        {
            Vector3 wrist = Bone(HumanBodyBones.RightHand).position;
            Vector3 knuckles = (Bone(HumanBodyBones.RightIndexProximal).position + Bone(HumanBodyBones.RightMiddleProximal).position
                              + Bone(HumanBodyBones.RightRingProximal).position + Bone(HumanBodyBones.RightLittleProximal).position) * 0.25f;
            Quaternion fingers = workTool.parent.rotation * workGripBase;
            if (twoHands && workFree) { PlaceTool(Quaternion.Inverse(workTool.parent.rotation) * (fingers * StrokeTurn(workNow))); return; }          // (a one-handed loop: the tool turns with the right hand, not along the line to the empty left one)
            Quaternion held = twoHands ? fingers * GripTurn(build) : fingers;
            if (workTown && !twoHands) held = fingers * townNow.turn;                  // (a Townsfolk hammer: held as that clip holds it)
            if (!twoHands && workNow == Work.Hammer && HammerTilt > 0f) held = Quaternion.AngleAxis(-HammerTilt * FistRaise() * w, transform.forward) * held;           // (the turn is the line of the fists of a two-handed stroke: a hammer or a sickle is held as the clip was keyed, across the fist)
            if (twoHands)
            {
                Vector3 d = FistMiddle(false) - FistMiddle(true);
                // The line to the second fist is taken up over a tenth of a second as a stroke starts: the second fist is still at the side then, and a haft laid down the line to it went 56 cm
                // into the ground for a frame. (Not by how far the fist is off the haft: a stroke's own grip is a hand's breadth or two off it.)
                lineW = Mathf.MoveTowards(lineW, w, LineRate * Time.deltaTime);
                float wLine = lineW;
                if (d.sqrMagnitude > 0.0025f * transform.lossyScale.y * transform.lossyScale.y)
                {
                    d.Normalize();
                    Vector3 back = Vector3.ProjectOnPlane(knuckles - wrist, d);
                    if (back.sqrMagnitude > 1e-8f)
                    {
                        var line = Quaternion.LookRotation(d, -back);
                        if (w > 0.99f && fullCh.cross <= 0f)
                            gripTurn[build] = Quaternion.Slerp(GripTurn(build), Quaternion.Inverse(fingers) * line, 0.05f);
                        held = Quaternion.Slerp(held, line, wLine);
                    }
                }
            }
            PlaceTool(Quaternion.Inverse(workTool.parent.rotation) * held);
        }

        // The turn of the tool in the right fist for the library's one-handed loops, relative to the grip read off the fingers (WorkGrip): chosen so the head comes down on what is worked at the
        // loop's own contact moment (the lab section ual2turn lays the candidates side by side). Lab overrides go in the same table.
        public static readonly Dictionary<Work, Quaternion> StrokeTurns = new Dictionary<Work, Quaternion>
        {
            // Found with the lab section ual2turn (24 quarter turns, then tilts about the tool's own x axis) by where the tool's head goes at the loop's contact moment: the edge leads the head's
            // way (0.97), the shaft lies across it (0.04 off), the axe nearly level and the pick across at the end of its fall. The shaft runs from the fist along the line of the fingers (see the findings doc).
            [Work.Chop] = Quaternion.LookRotation(Vector3.down, Vector3.forward) * Quaternion.Euler(-20f, 0f, 0f),
            [Work.Mine] = Quaternion.LookRotation(Vector3.down, Vector3.forward) * Quaternion.Euler(-70f, 0f, 0f),
        };
        public static Quaternion StrokeTurn(Work w) => StrokeTurns.TryGetValue(w, out var q) ? q : Quaternion.identity;

        // The left hand onto the shaft of a tool the right hand holds as a loop of the UAL2 library has it (those loops are one-handed: the left arm hangs free in them). The grip is the point of the
        // shaft nearest the left shoulder between the butt and a hand's breadth under the right fist (eased along it, ShaftSlide a second, so the hand does not skip); the left arm is solved onto it
        // as far as it reaches, and what is short of that is made up by the right hand bringing the tool in toward the shoulder (the hands of a two-handed swing stay near each other). The fist is
        // turned so the shaft runs across it. The measure (lab: gather, smoke: ual2b) is the left fist's distance from the shaft.
        float shaftAt = float.NaN;
        public static float ShaftHand = 0.12f, ShaftSlide = 1.5f, ShaftReach = 0.97f;       // tool units from the right fist; tool units a second; the share of the arm's length asked of it
        void HoldShaft(float weight)
        {
            Transform up = Bone(HumanBodyBones.LeftUpperArm), fore = Bone(HumanBodyBones.LeftLowerArm), hand = Bone(HumanBodyBones.LeftHand);
            if (up == null || fore == null || hand == null || workTool == null) return;
            Vector3 across = Bone(HumanBodyBones.LeftIndexProximal).position - Bone(HumanBodyBones.LeftLittleProximal).position;
            hand.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(across, workTool.forward), weight) * hand.rotation;
            float s = Mathf.Clamp(workTool.InverseTransformPoint(up.position).z, FreeLoops[workNow].leftGrip, workSlide - ShaftHand);
            shaftAt = float.IsNaN(shaftAt) ? s : Mathf.MoveTowards(shaftAt, s, ShaftSlide * Time.deltaTime);
            float arm = (fore.position - up.position).magnitude + (hand.position - fore.position).magnitude;
            Vector3 hold = FistMiddle(true) - hand.position;
            Vector3 wrist = workTool.TransformPoint(0f, 0f, shaftAt) - hold;
            float over = (wrist - up.position).magnitude - arm * ShaftReach;
            if (over > 0f)
            {
                MoveHand(false, (up.position - wrist).normalized * (over * weight));
                wrist = workTool.TransformPoint(0f, 0f, shaftAt) - hold;
            }
            Quaternion keep = hand.rotation;
            Vector3 pole = up.position - transform.up * 0.5f - transform.right * 0.35f + transform.forward * 0.1f;
            SolveTwoBone(up, fore, hand, wrist, pole, weight);
            hand.rotation = keep;
            leftWorkGrip = weight;
        }

        // One arm's wrist moved by `by` (world) after the clips have played, for the rigs that put a hand somewhere the clip did not (the archer's hand to the quiver).
        public void ReachHand(bool left, Vector3 by) => MoveHand(left, by);

        // One arm's wrist moved by `by` (world), the fist keeping its turn, the elbow bending where it already bends.
        void MoveHand(bool left, Vector3 by)
        {
            Transform up = Bone(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm), fore = Bone(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm),
                      hand = Bone(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            if (up == null || fore == null || hand == null) return;
            var keep = hand.rotation;
            // The pole: the way the elbow already bends, with a little of down-and-out so a nearly straight arm does not flip its elbow.
            float s = transform.lossyScale.y;
            Vector3 mid = (up.position + hand.position) * 0.5f, bend = fore.position - mid;
            Vector3 bias = (-transform.up + (left ? -transform.right : transform.right) * 0.6f) * 0.03f * s;
            Vector3 pole = fore.position + (bend + bias).normalized * 0.3f * s;
            SolveTwoBone(up, fore, hand, hand.position + by, pole, 1f);
            hand.rotation = keep;
        }

        // Each foot onto the ground under it (the clip stands on the flat). Returns how far the hips came down.
        Transform hipsT;
        public float workCrouch;          // metres the hips come down at work on a low piece (RtsUnit.CraftAim: WorkReach.CrouchFor); the feet stay
        float GroundFeet(float w)
        {
            if (!GroundKnown) return 0f;
            if (hipL == null)
            {
                hipL = Bone(HumanBodyBones.LeftUpperLeg); kneeL = Bone(HumanBodyBones.LeftLowerLeg); ankleL = Bone(HumanBodyBones.LeftFoot);
                hipR = Bone(HumanBodyBones.RightUpperLeg); kneeR = Bone(HumanBodyBones.RightLowerLeg); ankleR = Bone(HumanBodyBones.RightFoot);
            }
            if (hipsT == null) hipsT = Bone(HumanBodyBones.Hips);
            float baseY = transform.position.y;
            float dl, dr;
            if (IndoorFloor.On)          // (the floor he stands on, a room's over the land, and never a foot pushed far under him: Rts/IndoorFloor.cs)
            {
                dl = IndoorFloor.FootShift(IndoorFloor.Floor(GroundAt(ankleL.position), standingOn), baseY, w, ScaleY);
                dr = IndoorFloor.FootShift(IndoorFloor.Floor(GroundAt(ankleR.position), standingOn), baseY, w, ScaleY);
            }
            else { dl = (GroundAt(ankleL.position) - baseY) * w; dr = (GroundAt(ankleR.position) - baseY) * w; }
            float bend = workCrouch * w;
            if (Mathf.Abs(dl) < 0.01f && Mathf.Abs(dr) < 0.01f && bend < 0.01f) return 0f;
            Vector3 al = ankleL.position, ar = ankleR.position;
            Quaternion fl = ankleL.rotation, fr = ankleR.rotation;
            float drop = Mathf.Min(0f, Mathf.Min(dl, dr)) - bend;
            hipsT.position += Vector3.up * drop;
            Vector3 fwd = transform.forward * transform.lossyScale.y;
            SolveTwoBone(hipL, kneeL, ankleL, al + Vector3.up * dl, kneeL.position + fwd, 1f);
            SolveTwoBone(hipR, kneeR, ankleR, ar + Vector3.up * dr, kneeR.position + fwd, 1f);
            ankleL.rotation = fl; ankleR.rotation = fr;
            return drop;
        }
    }
}
