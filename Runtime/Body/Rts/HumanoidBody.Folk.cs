using Ancient.Data;
using UnityEngine;

namespace Ancient.Rts
{
    // The body's part of a townsperson's traits (Data/TownsfolkTraits.cs, ANCIENT_TOWNSFOLK_VARIETY; BodyVisuals.ApplyFolkBody names them when the look is applied):
    //   bearing   the back bent forward by `folkStoop` degrees (an old man 5 to 10, the grown 0 to 3.5, a young one a straight back), shared over the spine and the chest, the neck taking back 45% so that he still looks
    //             ahead and not at his feet. Standing and walking at a walk, in the civil stance, near the camera (the level of the idle life: Full, seen); it fades over half a second into a run, a tool's stroke,
    //             a guard, an action, a climb or the saddle, and never runs in the first person;
    //   fidgets   the gaps between his idle variants (HumanoidBody.TickIdles) are divided by his restlessness (0.6 to 1.6), drawn from the unit's number as the idle picks are, so two figures of one number
    //             fidget alike (the smoke section idlelife gives two villagers one number and expects the same variants in the same order).
    // An old person also stands in the old person's own idle, a heavy man in the 'big' stand, when the project has them (Rts/TownsfolkHabits.cs: the Village Life clips, skipped until they are imported).
    // Cosmetic and local: nothing is saved or sent (the traits come from the person's own number on every machine).
    public partial class HumanoidBody
    {
        float folkStoop, folkW, folkGirth = 1f;
        bool folkOld, folkValid;
        public float FolkGirth => folkGirth;
        public float FolkStoop => folkStoop;
        public float FolkRestless => folkValid ? TownsfolkTraits.Restless(IdleRoles.Unit(IdleSeed, 61)) : 1f;
        public bool FolkOld => folkOld;
        public float FolkBearingWeight => folkW;
        public float FolkBentLast;                              // (the tests: the degrees of the bend put on the spine and chest last frame)

        public void SetFolk(bool valid, float stoop, bool old, float girth)
        {
            string was = FolkBase(idleRole);
            folkValid = valid; folkStoop = stoop; folkOld = old; folkGirth = girth;
            if (idleRoleSet && loops != null && stanceLoops != null && FolkBase(idleRole) is string b && b != was) SwapIdleLoop(stanceLoops[0, 0], b);
        }

        // An old townsperson's own standing loop, when the project has one (null: the role's, as before).
        // And a heavy man's (girth TownsfolkHabits.BigGirth or more), the 'big' stand.
        string FolkBase(IdleRole role)
        {
            if (!TownsfolkTraits.On || !IdleRoles.On || !(role == IdleRole.CivilMan || role == IdleRole.CivilWoman || role == IdleRole.Worker)) return null;
            if (folkOld) return TownsfolkHabits.OldBase(IdleSeed);
            if (build == BodyBuild.Male && folkGirth >= TownsfolkHabits.BigGirth) return TownsfolkHabits.BigBase(IdleSeed);
            return null;
        }

        // A clip of his own already bends him (the Village Life stooped idle or walk): the bend here stands aside, so it is not put on twice.
        bool ClipStoops()
        {
            string n = LoopNameOf(Stance.Civil, cadenceSpeed < 0.25f ? 0 : 1);
            return n != null && n.IndexOf("Stoop", System.StringComparison.Ordinal) >= 0;
        }

        // The gaps between the fidgets, by his restlessness (1 for anyone with no traits).
        float FolkGap => TownsfolkTraits.On && folkValid ? 1f / FolkRestless : 1f;

        bool FolkWanted()
        {
            if (!TownsfolkTraits.On || folkStoop == 0f || mounted || animator == null || animBand != AnimLod.Full || childBand > 0) return false;
            if (FixAlways) { if (animator.cullingMode != AnimatorCullingMode.AlwaysAnimate && !LodSeen) return false; }
            else if (!(fixDetail && LodSeen)) return false;
            if (Ancient.Combat.FirstPersonPose.For(this)) return false;
            if (cadenceSpeed > FolkRunCut) return false;                                  // (a run: the run's own lean)
            if (Acting || InWork || holding || climbWeight > 0.01f || guardW > 0.02f || guardGoal > 0.02f || fistW > 0.01f || aimTool != null) return false;
            return stance == Stance.Civil && stanceWeight[(int)Stance.Civil] > 0.95f && !ClipStoops();
        }

        // Why the bend is not on now (null: it is), for the tests' lines: the first rule of FolkWanted that holds it off.
        public string FolkWhyNot()
        {
            if (!TownsfolkTraits.On) return "switch off";
            if (folkStoop == 0f) return "no stoop";
            if (mounted) return "mounted";
            if (animator == null) return "no animator";
            if (animBand != AnimLod.Full) return "band " + animBand;
            if (childBand > 0) return "child";
            if (FixAlways) { if (animator.cullingMode != AnimatorCullingMode.AlwaysAnimate && !LodSeen) return "not seen (" + animator.cullingMode + ")"; }
            else if (!(fixDetail && LodSeen)) return "not near or not seen";
            if (Ancient.Combat.FirstPersonPose.For(this)) return "first person";
            if (cadenceSpeed > FolkRunCut) return "running " + cadenceSpeed.ToString("0.00");
            if (Acting) return "acting"; if (InWork) return "in work"; if (holding) return "holding"; if (climbWeight > 0.01f) return "climbing";
            if (guardW > 0.02f || guardGoal > 0.02f) return "guard"; if (fistW > 0.01f) return "fist"; if (aimTool != null) return "aim tool";
            if (stance != Stance.Civil || stanceWeight[(int)Stance.Civil] <= 0.95f) return "stance " + stance + " " + stanceWeight[(int)Stance.Civil].ToString("0.00");
            if (ClipStoops()) return "clip stoops";
            return null;
        }

        // The trunk's forward lean now, in degrees about the body's right axis (the hips to the neck against the body's up): the tests read the bend on the bones, not only the layer's own number.
        public float TrunkPitchNow()
        {
            var h = Bone(HumanBodyBones.Hips); var n = Bone(HumanBodyBones.Neck);
            if (h == null || n == null) return float.NaN;
            return Vector3.SignedAngle(transform.up, n.position - h.position, transform.right);
        }

        void ApplyFolkBearing()
        {
            float dt = Time.deltaTime * LocalTime;
            folkW = Mathf.MoveTowards(folkW, FolkWanted() ? 1f : 0f, dt * 2f);
            if (folkW <= 0.001f) { FolkBentLast = 0f; return; }
            float bend = FolkBendDeg(dt) * folkW;                                    // (his stoop; an old man on the move, ANCIENT_OLD_WALK: HumanoidBody.OldWalk)
            Vector3 right = transform.right;
            bool upper = Bone(HumanBodyBones.UpperChest) != null;
            trunkDefer = true;                                                 // (one turn for each bone, as the idle life does: HumanoidBody.Solvers)
            Rotate(HumanBodyBones.Spine, right, bend * (upper ? 0.4f : 0.5f));
            Rotate(HumanBodyBones.Chest, right, bend * (upper ? 0.35f : 0.5f));
            if (upper) Rotate(HumanBodyBones.UpperChest, right, bend * 0.25f);
            TrunkEnd();
            Rotate(HumanBodyBones.Neck, right, -bend * 0.45f);                      // (he looks ahead, not at his feet)
            FolkBentLast = bend;
        }
    }
}
