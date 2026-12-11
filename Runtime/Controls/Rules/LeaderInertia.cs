using Saecula.Core.Settings;
using Ancient.Data;
using UnityEngine;

namespace Ancient.Combat
{
    // Inertia and weight of the leader on foot (docs/plans/leader-inertia-findings.md; phase P1 of docs/plans/leader-physics-feel-note.md). The motor of CommanderController used to be snappy (full pace in
    // a tenth of a second, a stop in less, the same for a man in a tunic and a man in plate). With the switch on, what he carries (LOAD, one table below) sets how fast he gets up to speed, stops, turns and
    // lands; a short slide follows a let-go and a sprint stops in a skid; sideways and backward steps behind the guard or in a blow are slower; a step into a blow carries the pace he had; and his
    // spine leans into acceleration and turns (CommanderController.Inertia: LeanForward and LeanSide are the small value other code reads). All of it is the player's own motion on his own machine:
    // the hit resolution, the stamina, the saves and the wire are untouched, and a joiner sees only the position and facing the pose frames already carry (docs/MULTIPLAYER.md), now with the curve of a body with weight.
    //
    //   ANCIENT_INERTIA=0 (or LeaderInertia.On = false) is the old snappy motor, exactly (Accel 60, Decel 85, turn 720 a second, no lean). By default it is on in play and off in a batch run, so that
    //   nothing but a section that asks for it is moved by it. The numbers a tester tunes are the scales below (Dev menu, Combat page, live); the rest are fields to read and change here.
    public static class LeaderInertia
    {
        static int state;                                           // 0: not decided yet, 1: on, 2: off
        public static bool On
        {
            get { if (state == 0) state = Switches.Bool("ANCIENT_INERTIA", true, false) ? 1 : 2; return state == 1; }
            set { state = value ? 1 : 2; }
        }

        // ---------------------------------------------------------------- the scales (Dev menu rows; 1 is the shipped feel)

        public static float AccelScale = Switches.Float("ANCIENT_INERTIA_ACCEL", 1f);      // how fast he gets up to speed
        public static float DecelScale = Switches.Float("ANCIENT_INERTIA_DECEL", 1f);      // how fast he slows and stops
        public static float Heft = Switches.Float("ANCIENT_INERTIA_HEFT", 1f);             // how much his gear matters: 0 is the same for everyone, 2 twice as much
        public static float TurnScale = Switches.Float("ANCIENT_INERTIA_TURN", 1f);        // his turning rate, walking and in a blow
        public static float LeanScale = Switches.Float("ANCIENT_INERTIA_LEAN", 1f);        // the spine's lean into a push or a turn
        public static float SlideScale = Switches.Float("ANCIENT_INERTIA_SLIDE", 1f);      // the glide after a let-go and the sprint's skid
        public static float StepScale = Switches.Float("ANCIENT_INERTIA_STEP", 1f);        // the pace carried into a blow's step
        public static float LandScale = Switches.Float("ANCIENT_INERTIA_LAND", 1f);        // how heavily he lands
        public static float GripScale = Switches.Float("ANCIENT_INERTIA_GRIP", 1f);        // how hard a change of direction bites: the sideways speed is killed this much faster
        public static float LegsScale = Switches.Float("ANCIENT_INERTIA_LEGS", 1f);        // how far his legs follow the way he really moves, against where he faces (0: as before, legs to the front but behind the guard)
        public static float CutScale = Switches.Float("ANCIENT_INERTIA_CUT", 1f);          // how hard a sharp cut plants: the dip in pace, the body turning ahead of the legs, the bump (0: a cut is as smooth as before)
        public static float SwayScale = Switches.Float("ANCIENT_INERTIA_SWAY", 1f);        // the weight shift in his body: hips, arms and the head held level (0: none)

        // ---------------------------------------------------------------- the motor (metres a second squared, degrees a second)

        public const float OldAccel = 60f, OldDecel = 85f, OldTurn = 720f;            // the snappy motor (CommanderController.Accel, Decel; the walking turn)
        public static float AccelBase = 40f, DecelBase = 56f;                         // a man with nothing to carry (a gladius and a tunic is 2 load units out of 25)
        public static float MotorGain = 1.6f;                                         // acceleration and deceleration fall by 1 / (1 + gain x heft x load): a full kit takes 2.6 times as long
        public static float TurnGain = 1.0f;                                          // the walking turn and the turn in a blow fall the same way
        public static float GripBase = 58f, GripGain = 0.65f, GripKeep = 0.5f;       // the sideways speed (and the part of it against the wish) dies at 58 m/s2 / (1 + 0.65 x heft x load) (45 and 1.2 before the movement-feel job); GripKeep of what dies turns into speed in the wish's direction
        public static float CutKeep = 0.42f;                                          // ... GripKeep until the movement-feel job: now a cut costs more speed (a clear plant), and CutScale (the _CUT row) scales the loss (0: nothing lost, 2: twice)
        public static bool Legacy;                                                    // code only (the movement-feel section's before numbers): the motor, legs and body of 0.15.0, whatever the new rows say
        public static bool VectorMotor;                                               // code only (the section's before numbers): the first motor of this feature, which moved the velocity vector straight toward the goal at a limited rate
        public static float SlideGain = 0.5f;                                         // a let-go from full pace takes this much longer to stop (1.5 times), from a walk less
        public static float SkidFrom = 1.25f, SkidEnds = 0.7f, SkidDecel = 0.8f;      // a sprint (over this many times the walk) let go skids: until under 0.7 of the walk, at 0.8 of the braking
        public static float SideMult = 0.85f, BackMult = 0.65f;                       // behind the guard or in a blow: a step sideways, a step back, as a share of the pace

        // ---------------------------------------------------------------- the step into a blow, the landing

        public static float StepGain = 0.6f;                                          // a blow's step is longer by this much of itself at walking pace (up to 1.6 times that, at a sprint)
        public static float LandFrom = 5f;                                            // a fall of at least this many metres a second (a jump lands at 8, a drop of a metre at 6.6) is a landing
        public static float LandSeconds = 0.18f, LandSlow = 0.55f, LandAbsorb = 0.35f; // he lands for this long (more in plate), at this share slower, losing this share of his pace
        public static float LandDip = 7f;                                             // degrees the spine bows forward as he lands

        // ---------------------------------------------------------------- the lean

        public static float LeanForwardMax = 8f, LeanBackMax = 6f, LeanSideMax = 7f;  // degrees at a hard push (LeanRef metres a second squared)
        public static float LeanRef = 25f, LeanSeconds = 0.12f;

        // ---------------------------------------------------------------- the cut, the legs and the weight in the body (docs/plans/leader-movement-feel-findings.md)

        public static float LegsMost = 100f, LegsEase = 26f, LegsMinSpeed = 0.6f;    // the legs turn up to this many degrees from the front (past it they step backwards instead), eased this fast a second, from this pace
        public static float CutTurn = 0.6f, CutFrom = 30f, CutFull = 100f;           // the body turns this much faster (x CutScale) on a sharp cut: none under 30 degrees off the new way, all of it from 100
        public static float CutBumpFrom = 5f, CutBumpAngle = 70f, CutBump = 0.05f;  // a cut at this pace over this many degrees plants him: a bump of the camera (x CutScale), once a quarter second
        public static float CutDip = 0f, CutDipSeconds = 0.12f;                  // a hard cut sinks the hips this many metres at a sprint (more for a heavy kit, x CutScale), easing back in about this long. 0: OFF. At 0.03 to 0.055 it doubled the alternate's foot slide (the ground solve drags the swinging foot along the floor), so it is code only and not shipped
        // (the sway's own degrees, at a sprint, are HumanoidBody.SwayTrunkRoll / SwayArms / SwayHead / SwayCut)

        // How much faster the body turns toward a new way: 1 for a small turn or a slow man, up to 1 + CutTurn x CutScale on a sharp turn at pace.
        public static float CutTurnMult(float angleDeg, float pace, float walk)
        {
            if (Legacy || !On) return 1f;
            float sharp = Mathf.Clamp01(Mathf.InverseLerp(CutFrom, CutFull, angleDeg)), fast = Mathf.Clamp01(pace / Mathf.Max(0.1f, walk));
            return 1f + CutTurn * CutScale * sharp * fast;
        }

        // ---------------------------------------------------------------- what he carries: ONE table, in load units (about a kilo each; a weapon counts for how hard it is to swing round and stop)

        public const float LoadFull = 25f;                                            // the load of a legionary's kit and a bit: 1.0

        // A weapon's load is its handling more than its kilos: a spear is long, an axe is all head, a falx is both; a gladius is a handful. (CombatTuning.WeaponHeft is how hard a blow HITS; this is how hard
        // the thing is to turn and stop, and they differ: the spear hits light and turns slow.)
        public static float WeaponLoad(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Gladius: return 1f;
                case WeaponKind.CelticSword: case WeaponKind.Falcata: return 1.6f;
                case WeaponKind.LongSword: return 2.2f;
                case WeaponKind.Javelin: return 2.5f;
                case WeaponKind.Spear: case WeaponKind.Axe: case WeaponKind.Pick: return 5f;
                case WeaponKind.Falx: return 5.5f;
                case WeaponKind.Hammer: return 7f;
                case WeaponKind.Bow: case WeaponKind.Crossbow: return 2f;
                case WeaponKind.None: return 0f;
                default: return 1.5f;
            }
        }

        public static float ArmorLoad(ArmorKind k)
        {
            switch (k)
            {
                case ArmorKind.Cloth: return 1f;
                case ArmorKind.Pectorale: case ArmorKind.Linothorax: return 3f;
                case ArmorKind.Bronze: return 6f;
                case ArmorKind.Mail: case ArmorKind.Segmented: return 9f;
                case ArmorKind.GallicMail: return 10f;
                case ArmorKind.Plate: return 20f;
                default: return 1f;
            }
        }

        public static float HelmetLoad(HelmetKind k)
        {
            switch (k)
            {
                case HelmetKind.None: return 0f;
                case HelmetKind.Pileus: return 0.2f;
                case HelmetKind.Cap: return 0.4f;
                case HelmetKind.Sinew: return 0.5f;
                case HelmetKind.Wolfskin: return 0.8f;
                case HelmetKind.Pilos: return 1f;
                case HelmetKind.Agen: return 1.2f;
                case HelmetKind.Galea: return 1.4f;
                case HelmetKind.Montefortino: case HelmetKind.Samnite: return 1.5f;
                case HelmetKind.Corinthian: return 1.6f;
                case HelmetKind.GreatHelm: return 3f;
                default: return 1f;
            }
        }

        public static float ShieldLoad(ShieldKind k)
        {
            switch (k)
            {
                case ShieldKind.None: return 0f;
                case ShieldKind.Caetra: return 1.5f;
                case ShieldKind.Parma: return 2.5f;
                case ShieldKind.Round: return 3f;
                case ShieldKind.Kite: return 4f;
                case ShieldKind.CelticOval: return 4.5f;
                case ShieldKind.Oval: return 5f;
                case ShieldKind.Aspis: return 6f;
                case ShieldKind.Rect: return 7f;
                default: return 3f;
            }
        }

        public static float Load(WeaponKind weapon, ArmorKind armor, HelmetKind helmet, ShieldKind shield) =>
            WeaponLoad(weapon) + ArmorLoad(armor) + HelmetLoad(helmet) + ShieldLoad(shield);

        // The load as a share of a full kit (0 to about 1; a plate harness with a heavy shield goes a little over).
        public static float Load01(WeaponKind weapon, ArmorKind armor, HelmetKind helmet, ShieldKind shield) =>
            Mathf.Clamp(Load(weapon, armor, helmet, shield) / LoadFull, 0f, 1.25f);

        // ---------------------------------------------------------------- the sums (pure: the section and the findings table call them without a body)

        static float Factor(float load01, float gain) => 1f + gain * Mathf.Max(0f, Heft) * load01;

        public static float Accel(float load01) => AccelBase * AccelScale / Factor(load01, MotorGain);
        public static float Decel(float load01) => DecelBase * DecelScale / Factor(load01, MotorGain);

        // How fast he turns on his feet (the walk's 720 a second at no load) and in a blow (MeleeFeel.TurnAnticipation and the others, times this).
        public static float TurnMult(float load01) => TurnScale / Factor(load01, TurnGain);

        // A step across or back, behind the guard or in a blow: `facing` is the dot of the step with where he faces (1 ahead, 0 across, -1 back).
        public static float FacingMult(float facing) => facing >= 0f ? Mathf.Lerp(SideMult, 1f, facing) : Mathf.Lerp(SideMult, BackMult, -facing);

        // A blow's step is longer for the pace he carries into it: `forwardSpeed` along his facing, `walk` his walking pace.
        public static float StepMult(float forwardSpeed, float walk) => 1f + StepGain * StepScale * Mathf.Clamp(forwardSpeed / Mathf.Max(0.1f, walk), 0f, 1.6f);

        // How hard a landing is: nothing under LandFrom, full for a fall of two metres a second more than a jump's; heavier with the load.
        public static float LandStrength(float load01, float fell) =>
            fell < LandFrom ? 0f : Mathf.Clamp01((fell - LandFrom) / 5f) * (0.4f + 0.6f * Mathf.Min(1f, load01)) * LandScale;

        public static float LandDuration(float load01) => LandSeconds * (0.7f + 0.6f * Mathf.Min(1f, load01));

        // How hard he grips the ground across his way: the speed that is not in the direction he wants dies at this rate (a heavier kit grips less).
        public static float Grip(float load01) => (Legacy ? 45f : GripBase) * GripScale / Factor(load01, Legacy ? 1.2f : GripGain);

        // One step of the motor: the velocity moved toward the goal. A let-go (no goal) glides a little longer from speed (the slide) and a sprint's skids. Otherwise the velocity is taken apart along the
        // wish and across it (docs/plans/leader-inertia-findings.md, "Grip"): ALONG the wish he speeds up with the acceleration or slows with the deceleration of his load, as before; ACROSS it, and the
        // part of it that points against the wish, dies at the grip rate, much faster, so that a change of direction bites instead of sliding (the first motor moved the whole vector at the weight's rate,
        // and a cut at a sprint took 0.3 to 0.7 s). Of the speed that grip kills, GripKeep turns into speed in the wish's direction, so a cut costs speed but not all of it.
        public static Vector3 Approach(Vector3 current, Vector3 goal, float load01, float dt, bool skid)
        {
            if (VectorMotor || goal.sqrMagnitude < 0.0004f) return ApproachVector(current, goal, load01, dt, skid);
            float s = goal.magnitude;
            Vector3 w = goal / s;
            float along = Vector3.Dot(current, w);
            Vector3 across = current - w * along;
            float accel = Accel(load01), decel = Decel(load01), grip = Grip(load01);
            float cm = across.magnitude, kill = Mathf.Min(cm, grip * dt);
            across = cm > 1e-5f ? across * ((cm - kill) / cm) : Vector3.zero;
            float gain = (Legacy ? GripKeep : Mathf.Clamp01(1f - (1f - CutKeep) * CutScale)) * kill;
            if (along < 0f)                                                            // going against the wish: the grip brakes and the legs push
            {
                float rate = grip + accel, need = -along;
                if (rate * dt >= need) along = accel * (dt - need / rate); else along += rate * dt;
                along = Mathf.Min(s, along + gain);
            }
            else if (along < s) along = Mathf.Min(s, along + accel * dt + gain);
            else along = Mathf.Max(s, along - decel * dt);
            return across + w * along;
        }

        // The first motor (VectorMotor): the velocity moved toward the goal at a limited rate. Speeding up uses the acceleration; slowing uses the deceleration; turning (the goal pointing away from the
        // velocity) is braking the sideways part, so the rate runs from one to the other with the angle. Also the let-go and the skid of Approach.
        public static Vector3 ApproachVector(Vector3 current, Vector3 goal, float load01, float dt, bool skid)
        {
            float cm2 = current.sqrMagnitude, gm2 = goal.sqrMagnitude, rate;
            if (gm2 < cm2)
            {
                rate = Decel(load01);
                if (gm2 < 0.0004f)                                                     // let go: a glide that is longer the faster he was going
                {
                    rate /= 1f + SlideGain * SlideScale * Mathf.Clamp01(Mathf.Sqrt(cm2) / 8f);
                    if (skid) rate *= Mathf.Lerp(1f, SkidDecel, Mathf.Clamp01(SlideScale));
                }
            }
            else
            {
                float turn = 0f;                                                       // 0 straight on, 1 about face
                if (cm2 > 0.0001f && gm2 > 0.0001f) turn = Mathf.Clamp01(0.5f - 0.5f * Vector3.Dot(current, goal) / Mathf.Sqrt(cm2 * gm2));
                rate = Mathf.Lerp(Accel(load01), Decel(load01), turn);
            }
            return Vector3.MoveTowards(current, goal, rate * dt);
        }
    }
}
