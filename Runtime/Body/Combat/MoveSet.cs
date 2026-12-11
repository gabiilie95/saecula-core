using Ancient.Core;
using Ancient.Data;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    public enum WeaponClass { Sword, Spear, Axe, Falx, Tool }

    // One move of the leader's: a blow with its phases (docs/MELEE_FEEL.md). The times are for the Consul's swing (0.54 s, MeleeFeel.ConsulCooldown); a slower man's gear and people scale the
    // recovery (MeleeFeel.Tempo). Every number is a field so that it can be tuned from the environment (ANCIENT_FEEL_SET="sword1.a=0.2,spear3.lunge=1").
    public sealed class Move
    {
        public string name;
        public string clip;                    // the swing drawn (a Mixamo clip); none for the spear, which is thrust (ThrustRig)
        public string recClip;                 // the clip that settles the body after the blow when no other follows it (the UAL2 sword set's `_Rec`, Combat/Ual2Sword.cs); null for the tuned moves
        public bool thrust;
        public float a = 0.15f;                // anticipation: seconds from the click to the blade's contact
        public float aMax = 0.16f;             // ... never longer than this, whatever the tempo
        public bool light;                     // a light blow's tell is also kept within MeleeFeel.LightAnticipationMax
        public float r = 0.36f;                // recovery: seconds from contact until the leader is free (the chain's window opens in it)
        public float poseFrom = 0.35f;         // where in the clip's raise the pose begins at the click (0 the start of the raise, 1 contact): a short anticipation plays the last of it
        public float damage = 1f, reachAdd, minDot = 0.2f, knock = 2.5f, stagger;
        public float lunge = 0.5f;             // metres the leader steps into the blow (to a foe, stopping MeleeFeel.LungeStop short of him)
        public float freeze = 0.33f;           // the freeze at contact, as a share of MeleeFeel.HitStop (light 0.33, medium 0.55, heavy 1)
        public float kick = 0.04f;             // metres the view is thrown along the blow
        public float punch = 0.5f;             // degrees of field of view the picture narrows by
        public float shake = 0.05f;            // camera trauma (before the weapon's weight is added)
        public float cancelGuard = -1f;        // share of the recovery after which the guard may be raised (-1: MeleeFeel.GuardFrom)
        public float walkAnticipation = -1f;   // his pace in the anticipation (-1: MeleeFeel.WalkAnticipation)
        public bool keyed;                     // the clip is one of the leader's own (tools/blender/make_melee_clips.py): the weapon is held as the clip was keyed (HumanoidBody.Melee)
        public bool twoHanded;                 // ... with both fists on the shaft (when no shield is on the arm)
        public float easeIn = -1f, easeOut = -1f;   // the playback's curve (-1: MeleeFeel.EaseIn / EaseOut)
        public string signature;               // set on a people's own finisher (F4): the name of the people it belongs to
        public WeaponClass forClass;           // ... and the class of weapon whose third blow it replaces
        public Strike second;                  // a second contact `second.delay` seconds after the first (the shield bash and the thrust): this move's own numbers are the first's
        public Flavour flavour;                // what the first contact adds to the show (ImpactFx.Flavoured)
        public bool leftArm;                   // the clip drives the left arm even when a shield is on it (Rome's bash)

        public Move Copy() => (Move)MemberwiseClone();
    }

    // What a signature finisher's contact adds to the usual: a shield bash rings off the shield and thuds, a butt at the shins raises dust and drops the man, a hook scrapes and drags him in, a cleave
    // throws the blood and dust of a heavy blow. Shown with the impact effects (ImpactFx.Flavoured) and told to the joiner with the blow (HostEvents.Blow).
    public enum Flavour : byte { None = 0, Bash = 1, Trip = 2, Hook = 3, Cleave = 4, Kick = 5 }

    // The second contact of a move: the same fields as the move's own, for the second blow.
    public sealed class Strike
    {
        public float delay = 0.17f;            // seconds after the first contact
        public float damage = 1.4f, reachAdd = 0.5f, minDot = 0.3f, knock = 6f, stagger;
        public float freeze = 0.8f, kick = 0.07f, punch = 1.6f, shake = 0.2f;
        public Flavour flavour;
    }

    // The move sets by weapon class: sword (the short sword, the long sword, the La Tene sword, the falcata), spear (spear, javelin in hand), axe, falx, and tool (the hammer and the pick, which keep
    // the one-handed sword clips). Three blows each, and a drawn-back blow and the crushing blow (Q) that every class shares with its own profile (CombatTuning.Heavy) and its own clip.
    // F3 (docs/MELEE_FEEL.md): the axe, the falx, the spear's third blow and the gladius' second have clips of their own (tools/blender/make_melee_clips.py, `keyed` below), held with the weapon
    // in the keyed grip; the rest play the Mixamo sword clips as before. One signature finisher for each people (F4) replaces the third blow of a class: SignatureFinisher[people].
    public static class MoveSet
    {
        static Move M(string name, string clip, AttackTable.Leader t, float damage, float reach, float minDot, float knock, float lunge, float freeze, float kick, float punch, float shake, bool thrust = false)
            => new Move { name = name, clip = clip, a = t.tell, aMax = t.tellMax, r = t.recovery, poseFrom = t.poseFrom, damage = damage, reachAdd = reach, minDot = minDot, knock = knock, lunge = lunge, freeze = freeze, kick = kick, punch = punch, shake = shake, thrust = thrust };

        static Move K(Move m, bool two, float easeIn = -1f) { m.keyed = true; m.twoHanded = two; m.easeIn = easeIn; return m; }

        // (the lunge fields are set from MeleeFeel in Build, so that LungeSword and the others stay the fields to tune)
        static Move[] sword, spear, axe, falx, tool;
        static Move swordStab;                                   // the gladius' second blow
        static Move romeThrust;                                  // the Roman leader's first blow with the gladius (docs/MELEE_FEEL.md, the melee reference pass)
        static Move[] heavy, crush, crushChain;                  // by WeaponClass
        public static readonly Move[] SignatureFinisher = new Move[System.Enum.GetValues(typeof(FactionId)).Length];     // one per people (F4): null means the class's own third blow

        static readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Move>> byName = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Move>>();
        static void Name(Move m) { if (!byName.TryGetValue(m.name, out var l)) byName[m.name] = l = new System.Collections.Generic.List<Move>(); l.Add(m); }

        static MoveSet() { Build(); }

        static void Build()
        {
            const string S3 = "Sword_Slash3", A4 = "Sword_Attack4", A3 = "Sword_Attack3", S1 = "Sword_Slash1";
            //                 name     clip  (tell, tell cap, recovery, pose: Combat/AttackTable.cs section 2)  dmg  reach dot   knock lunge                    freeze kick   punch shake
            sword = new[]
            {
                M("sword1", S3, AttackTable.Sword1, 1.0f, 0.0f, 0.2f, 2.5f, MeleeFeel.LungeSword, 0.33f, 0.04f, 0.5f, 0.05f),
                M("sword2", A3, AttackTable.Sword2, 1.2f, 0.2f, 0.1f, 3.0f, MeleeFeel.LungeSword, 0.33f, 0.05f, 0.7f, 0.08f),
                M("sword3", S1, AttackTable.Sword3, 1.7f, 0.5f, -0.1f, 7.0f, MeleeFeel.LungeFinisher, 0.55f, 0.07f, 1.6f, 0.22f),
            };
            // The gladius is a stabbing sword: its second blow is a short thrust at the belly (a keyed clip, one hand, the shield arm left alone); the numbers are the sword's second blow's, the arc a thrust's.
            swordStab = K(M("stab", "Melee_Stab", AttackTable.Stab, 1.2f, 0.2f, 0.5f, 3.0f, MeleeFeel.LungeSpear * 0.7f, 0.33f, 0.05f, 0.7f, 0.08f), false);
            // Rome's first blow with the gladius is a thrust from behind the shield, the point at chest or shoulder height past the rim (the references teach the thrust as the main blow, the slash as the second): the
            // sword's first blow's numbers (A, R, damage, knock, lunge and the show are unchanged, so the lab's time to kill stays), its arc a thrust's (dot 0.5, like the stab's) and its reach a hand's breadth longer.
            romeThrust = K(M("thrust1", "Melee_Thrust", AttackTable.Thrust1, 1.0f, RomanThrustReach, 0.5f, 2.5f, MeleeFeel.LungeSword, 0.33f, 0.04f, 0.5f, 0.05f), false);
            spear = new[]
            {
                M("spear1", null, AttackTable.Spear1, 1.0f, 0.0f, 0.5f, 2.5f, MeleeFeel.LungeSpear, 0.33f, 0.04f, 0.5f, 0.05f, true),
                M("spear2", null, AttackTable.Spear2, 1.2f, 0.2f, 0.5f, 3.0f, MeleeFeel.LungeSpear, 0.33f, 0.05f, 0.7f, 0.08f, true),
                K(M("spear3", "Melee_SpearSweep", AttackTable.Spear3, 1.7f, 0.5f, 0.0f, 7.0f, MeleeFeel.LungeSpear, 0.55f, 0.07f, 1.6f, 0.22f), false),      // the shaft swept across the front
            };
            // The axe and the falx: both fists on the shaft; a diagonal chop, a sweep back across, and the overhead finisher.
            axe = new[]
            {
                K(M("axe1", "Melee_AxeDiag", AttackTable.Axe1, 1.0f, 0.0f, 0.2f, 3.5f, MeleeFeel.LungeAxe, 0.55f, 0.06f, 1.0f, 0.12f), true),
                K(M("axe2", "Melee_AxeSweep", AttackTable.Axe2, 1.2f, 0.2f, -0.1f, 4.0f, MeleeFeel.LungeAxe, 0.55f, 0.07f, 1.2f, 0.14f), true),
                K(M("axe3", "Melee_AxeOverhead", AttackTable.Axe3, 1.7f, 0.5f, -0.1f, 8.0f, MeleeFeel.LungeFinisher, 1.00f, 0.09f, 2.0f, 0.26f), true, 1.3f),
            };
            falx = new[]
            {
                K(M("falx1", "Melee_FalxCleave", AttackTable.Falx1, 1.0f, 0.0f, 0.0f, 3.5f, MeleeFeel.LungeAxe, 0.55f, 0.06f, 1.0f, 0.12f), true),
                K(M("falx2", "Melee_FalxBack", AttackTable.Falx2, 1.2f, 0.2f, -0.1f, 4.0f, MeleeFeel.LungeAxe, 0.55f, 0.07f, 1.2f, 0.14f), true),
                K(M("falx3", "Melee_FalxOverhead", AttackTable.Falx3, 1.7f, 0.5f, -0.1f, 8.0f, MeleeFeel.LungeFinisher, 1.00f, 0.09f, 2.0f, 0.26f), true, 1.3f),
            };
            // The hammer and the pick (rare in a leader's hand) keep the one-handed sword clips.
            tool = new[]
            {
                M("tool1", A3, AttackTable.Tool1, 1.0f, 0.0f, 0.2f, 3.5f, MeleeFeel.LungeAxe, 0.55f, 0.06f, 1.0f, 0.12f),
                M("tool2", S3, AttackTable.Tool2, 1.2f, 0.2f, -0.1f, 4.0f, MeleeFeel.LungeAxe, 0.55f, 0.07f, 1.2f, 0.14f),
                M("tool3", S1, AttackTable.Tool3, 1.7f, 0.5f, -0.1f, 8.0f, MeleeFeel.LungeFinisher, 1.00f, 0.09f, 2.0f, 0.26f),
            };
            BuildSignatures();
            sword[0].light = sword[1].light = swordStab.light = romeThrust.light = spear[0].light = spear[1].light = axe[0].light = falx[0].light = tool[0].light = true;
            // The drawn-back blow (let go from the raised weapon): its numbers (damage, reach, stagger, recovery) are CombatTuning.Heavy's for the weapon; here its timing and show. The crushing
            // blow (Q) is a move too. Each class has its own copy (the clip differs; a tuned number is set on all of them).
            var classes = (WeaponClass[])System.Enum.GetValues(typeof(WeaponClass));
            heavy = new Move[classes.Length]; crush = new Move[classes.Length]; crushChain = new Move[classes.Length];
            foreach (var c in classes)
            {
                string clip = c == WeaponClass.Axe ? "Melee_AxeOverhead" : c == WeaponClass.Falx ? "Melee_FalxOverhead" : S1;
                bool keyed = c == WeaponClass.Axe || c == WeaponClass.Falx;
                float pose = keyed ? AttackTable.CrushPoseKeyed : AttackTable.CrushPose;
                var h = M("heavy", clip, new AttackTable.Leader(MeleeFeel.HeavyAnticipation, AttackTable.HeavyTellMax, MeleeFeel.HeavyRecovery, AttackTable.HeavyPose), 1f, 0f, -0.1f, 8f, MeleeFeel.LungeHeavy, 1.00f, 0.09f, 2.5f, 0.42f);
                var q = M("crush", clip, new AttackTable.Leader(AttackTable.CrushTell, AttackTable.CrushTellMax, AttackTable.CrushRecovery, pose), 1f, 0.5f, -0.1f, 7f, MeleeFeel.LungeHeavy, 1.00f, 0.09f, 2.3f, 0.40f);
                var q2 = M("crush2", clip, new AttackTable.Leader(AttackTable.Crush2Tell, AttackTable.Crush2TellMax, AttackTable.Crush2Recovery, pose), 1f, 0.5f, -0.1f, 9f, MeleeFeel.LungeHeavy, 1.00f, 0.10f, 2.6f, 0.45f);
                if (keyed) { h.keyed = q.keyed = q2.keyed = true; h.twoHanded = q.twoHanded = q2.twoHanded = true; h.easeIn = q.easeIn = q2.easeIn = 1.3f; }
                if (c == WeaponClass.Spear) { q.poseFrom = q2.poseFrom = AttackTable.CrushPoseSpear; }
                heavy[(int)c] = h; crush[(int)c] = q; crushChain[(int)c] = q2;
            }
            byName.Clear();
            foreach (var set in new[] { sword, spear, axe, falx, tool }) foreach (var m in set) Name(m);
            Name(swordStab); Name(romeThrust);
            for (int i = 0; i < classes.Length; i++) { Name(heavy[i]); Name(crush[i]); Name(crushChain[i]); }
        }

        // The people's own finishers (F4): each replaces the third blow of one class of weapon for that people. The totals are the finisher's x1.7 (the first contact's share and the second's, which lands on a staggered man) and its
        // recovery is shorter by what the second contact added, so the chain's time and damage are the class's.
        const float Vuln = CombatTuning.StaggerVulnerability;      // a man staggered by the first contact takes the second this much harder: its x is the share of the finisher's 1.7 that is left, over this
        static void BuildSignatures()
        {
            for (int i = 0; i < SignatureFinisher.Length; i++) SignatureFinisher[i] = null;
            // Rome: the shield driven into the man (a stagger), then the gladius into the gap it made. (Sword, left arm free of the clip: the shield goes with it.)
            var rome = K(M("romefin", "Melee_RomeFinisher", AttackTable.RomeFin, 0.3f, 0.0f, 0.3f, 5.0f, MeleeFeel.LungeFinisher, 0.55f, 0.06f, 1.0f, 0.18f), false, 1f);
            rome.stagger = 0.7f; rome.flavour = Flavour.Bash; rome.signature = "Rome"; rome.forClass = WeaponClass.Sword; rome.leftArm = true;
            rome.second = new Strike { delay = AttackTable.RomeFinSecond, damage = (1.7f - rome.damage) / Vuln, reachAdd = 0.5f, minDot = 0.3f, knock = 6f, freeze = 0.8f, kick = 0.07f, punch = 1.6f, shake = 0.2f };
            // The Celts: the long sword up over the right shoulder in both hands and down in one wide cleaving cut that takes everything in front of him.
            var celts = K(M("celtsfin", "Melee_CeltsFinisher", AttackTable.CeltsFin, 1.7f, 0.5f, -0.35f, 9.0f, MeleeFeel.LungeFinisher, 1.00f, 0.09f, 2.2f, 0.30f), false, 1.3f);
            celts.stagger = 0.5f; celts.flavour = Flavour.Cleave; celts.signature = "Celts"; celts.forClass = WeaponClass.Sword;
            // Carthage: the spear turned and its butt swept at his shins (he is brought down), then the spearhead into him.
            var carth = K(M("carthfin", "Melee_CarthageFinisher", AttackTable.CarthFin, 0.3f, 0.2f, 0.2f, 1.0f, MeleeFeel.LungeSpear, 0.33f, 0.03f, 0.6f, 0.10f), false, 1f);
            carth.stagger = 1.0f; carth.flavour = Flavour.Trip; carth.signature = "Carthage"; carth.forClass = WeaponClass.Spear;
            carth.second = new Strike { delay = AttackTable.CarthFinSecond, damage = (1.7f - carth.damage) / Vuln, reachAdd = 0.6f, minDot = 0.5f, knock = 7f, freeze = 0.8f, kick = 0.07f, punch = 1.6f, shake = 0.2f };
            // The Dacians: the falx's hook catches him and drags him in (the knock is a pull), then it comes down through him.
            var dac = K(M("dacfin", "Melee_DacianFinisher", AttackTable.DacFin, 0.3f, 0.3f, 0.0f, -5.0f, MeleeFeel.LungeAxe, 0.55f, -0.04f, 0.8f, 0.12f), true, 1f);
            dac.stagger = 0.8f; dac.flavour = Flavour.Hook; dac.signature = "Dacians"; dac.forClass = WeaponClass.Falx;
            dac.second = new Strike { delay = AttackTable.DacFinSecond, damage = (1.7f - dac.damage) / Vuln, reachAdd = 0.5f, minDot = -0.1f, knock = 8f, freeze = 1.0f, kick = 0.09f, punch = 2.0f, shake = 0.26f };
            SignatureFinisher[(int)FactionId.Rome] = rome; SignatureFinisher[(int)FactionId.Celts] = celts; SignatureFinisher[(int)FactionId.Carthage] = carth; SignatureFinisher[(int)FactionId.Dacians] = dac;
            foreach (var m in new[] { rome, celts, carth, dac }) Name(m);
        }

        // ANCIENT_ROMAN_THRUST=0: the Roman leader's first blow with the gladius is the sword's slash again, exactly as before the melee reference pass (the stance has its own switch: HumanoidBody.Stance).
        public static bool RomanThrust = Switches.Raw("ANCIENT_ROMAN_THRUST") != "0";
        public const float RomanThrustReach = 0.1f;

        // For tests and pictures: the people whose finisher the leader makes, whoever he is.
        public static FactionId? PeopleOverride;

        public static WeaponClass ClassOf(WeaponKind k)
        {
            switch (k)
            {
                case WeaponKind.Spear: case WeaponKind.Javelin: return WeaponClass.Spear;
                case WeaponKind.Axe: return WeaponClass.Axe;
                case WeaponKind.Falx: return WeaponClass.Falx;
                case WeaponKind.Hammer: case WeaponKind.Pick: return WeaponClass.Tool;
                default: return WeaponClass.Sword;
            }
        }

        public static Move[] Chain(WeaponClass c) => c == WeaponClass.Spear ? spear : c == WeaponClass.Axe ? axe : c == WeaponClass.Falx ? falx : c == WeaponClass.Tool ? tool : sword;

        // The blow `index` (0 to 2) of the chain for this weapon; the third may be a people's own (SignatureFinisher).
        public static Move Blow(WeaponKind weapon, int index, FactionId people)
        {
            var stance = Ual2Sword.Blow(weapon, index);                           // (the UAL2 sword set's stance, when it is on and chosen: Combat/Ual2Sword.cs)
            if (stance != null) return stance;
            var chain = Chain(ClassOf(weapon));
            index = Mathf.Clamp(index, 0, chain.Length - 1);
            if (index == chain.Length - 1 && MeleeFeel.Signatures)
            {
                int p = (int)(PeopleOverride ?? people);
                if (p >= 0 && p < SignatureFinisher.Length && SignatureFinisher[p] != null && SignatureFinisher[p].forClass == ClassOf(weapon)) return Snapped(weapon, SignatureFinisher[p]);
            }
            if (index == 0 && weapon == WeaponKind.Gladius && RomanThrust && MeleeFeel.Keyed && (PeopleOverride ?? people) == FactionId.Rome) return romeThrust;
            if (index == 1 && weapon == WeaponKind.Gladius && MeleeFeel.Keyed) return swordStab;
            var plain = MeleeFeel.Keyed || !chain[index].keyed ? chain[index] : Unkeyed(chain, index);
            return index == chain.Length - 1 ? Snapped(weapon, plain) : plain;
        }

        // The gladius' finisher as a tuned copy (Combat/FinisherSnap.cs): quicker wind-up and recovery, an earlier second contact, a crisper contact. One copy per source move, made on first use and
        // remade when the switch or a tuned number changes the source; every other weapon's blow is returned as it is.
        static readonly System.Collections.Generic.Dictionary<Move, Move> snapped = new System.Collections.Generic.Dictionary<Move, Move>();
        static readonly System.Collections.Generic.Dictionary<Move, string> snappedKey = new System.Collections.Generic.Dictionary<Move, string>();
        static Move Snapped(WeaponKind weapon, Move m)
        {
            if (weapon != WeaponKind.Gladius || !FinisherSnap.On || m == null) return m;
            string key = m.a + "|" + m.aMax + "|" + m.r + "|" + m.freeze + "|" + m.kick + "|" + m.punch + "|" + (m.second != null ? m.second.delay : 0f);
            if (snapped.TryGetValue(m, out var c) && snappedKey[m] == key) return c;
            c = m.Copy();
            c.a = FinisherSnap.Tell(m.a); c.aMax = FinisherSnap.Tell(m.aMax); c.r = FinisherSnap.Recovery(m.r);
            c.freeze = FinisherSnap.Freeze(m.freeze); c.kick = FinisherSnap.Kick(m.kick); c.punch = FinisherSnap.Punch(m.punch);
            if (m.second != null) { c.second = new Strike { delay = FinisherSnap.SecondDelay(m.second.delay), damage = m.second.damage, reachAdd = m.second.reachAdd, minDot = m.second.minDot, knock = m.second.knock, stagger = m.second.stagger, freeze = m.second.freeze, kick = m.second.kick, punch = m.second.punch, shake = m.second.shake, flavour = m.second.flavour }; }
            snapped[m] = c; snappedKey[m] = key;
            return c;
        }

        // ANCIENT_FEEL_SET="keyed=0": the F2 moves with the Mixamo clips (for a comparison): the keyed moves' old clips.
        static Move Unkeyed(Move[] chain, int index) => (chain == axe ? tool : chain == falx ? tool : sword)[index];

        public static Move Heavy(WeaponKind weapon) { var c = ClassOf(weapon); var m = heavy[(int)(MeleeFeel.Keyed ? c : Plain(c))]; m.thrust = c == WeaponClass.Spear; return m; }
        public static Move Crush(WeaponKind weapon, bool endsChain) { var c = ClassOf(weapon); var m = (endsChain ? crushChain : crush)[(int)(MeleeFeel.Keyed ? c : Plain(c))]; m.thrust = c == WeaponClass.Spear; return m; }
        static WeaponClass Plain(WeaponClass c) => c == WeaponClass.Axe || c == WeaponClass.Falx ? WeaponClass.Tool : c;

        // The anticipation and recovery of a move for a leader whose swing takes `cooldown` seconds.
        public static void Timing(Move m, float cooldown, out float a, out float r)
        {
            float tempo = MeleeFeel.Tempo(cooldown);
            a = Mathf.Min(m.a * Mathf.Pow(tempo, MeleeFeel.AnticipationTempo), m.light ? Mathf.Min(m.aMax, MeleeFeel.LightAnticipationMax) : m.aMax);
            r = m.r * tempo;
            float pace = CombatTempo.Factor;                                        // (owner 2026-11-21, methodical: Combat/CombatTempo.cs)
            a *= pace; r *= pace;
            BlowTempo.Dress(ref a, ref r);                                           // (the preset on top: Combat/BlowTempo.cs; nothing at Brisk)
            if (OwnJab.IsOwn(m)) a = Mathf.Max(a, BlowTempo.JabTell(pace));        // (the own jab's raise is played near its captured speed: Combat/OwnJabTable.cs)
        }

        // The numbers that are fields of MeleeFeel (the lunges, the drawn-back blow's times) copied into the moves: when one has been tuned.
        public static void RefreshFromFeel()
        {
            sword[0].lunge = sword[1].lunge = MeleeFeel.LungeSword; sword[2].lunge = MeleeFeel.LungeFinisher;
            swordStab.lunge = MeleeFeel.LungeSpear * 0.7f; romeThrust.lunge = MeleeFeel.LungeSword;
            spear[0].lunge = spear[1].lunge = spear[2].lunge = MeleeFeel.LungeSpear;
            foreach (var set in new[] { axe, falx, tool }) { set[0].lunge = set[1].lunge = MeleeFeel.LungeAxe; set[2].lunge = MeleeFeel.LungeFinisher; }
            for (int i = 0; i < heavy.Length; i++)
            {
                heavy[i].lunge = crush[i].lunge = crushChain[i].lunge = MeleeFeel.LungeHeavy;
                heavy[i].a = MeleeFeel.HeavyAnticipation; heavy[i].r = MeleeFeel.HeavyRecovery;
            }
        }

        // "sword1.a" = 0.2: a move's field by name. Moves are sword1-3, stab, thrust1, spear1-3, axe1-3, falx1-3, tool1-3, heavy, crush and crush2 (the last three on every class's copy).
        public static bool Tune(string name, float v)
        {
            int dot = name.IndexOf('.');
            if (dot <= 0 || !byName.TryGetValue(name.Substring(0, dot), out var list)) return false;
            var f = typeof(Move).GetField(name.Substring(dot + 1), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase);
            if (f == null || f.FieldType != typeof(float)) return false;
            foreach (var m in list) f.SetValue(m, v);
            return true;
        }

        public static void ResetTunables() { Build(); }

        // For the docs and the lab: the table as text, one move a line.
        public static string Describe()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var set in new[] { sword, spear, axe, falx, tool })
                foreach (var m in set) sb.AppendLine(Line(m));
            sb.AppendLine(Line(swordStab)); sb.AppendLine(Line(romeThrust));
            foreach (var m in new[] { heavy[(int)WeaponClass.Sword], heavy[(int)WeaponClass.Axe], heavy[(int)WeaponClass.Falx], crush[(int)WeaponClass.Sword], crushChain[(int)WeaponClass.Sword] }) sb.AppendLine(Line(m));
            for (int p = 0; p < SignatureFinisher.Length; p++) if (SignatureFinisher[p] != null) sb.AppendLine(Line(SignatureFinisher[p]) + $"  (signature of {(FactionId)p})");
            return sb.ToString();
        }

        static string Line(Move m) => $"{m.name,-7} {(m.clip ?? "thrust"),-18} A {m.a:0.00} (<= {m.aMax:0.00})  R {m.r:0.00}  dmg x{m.damage:0.0}  reach +{m.reachAdd:0.0}  dot {m.minDot:0.0}  knock {m.knock:0.0}  lunge {m.lunge:0.0}  freeze {m.freeze:0.00}  kick {m.kick:0.00}  punch {m.punch:0.0}  shake {m.shake:0.00}{(m.keyed ? (m.twoHanded ? "  keyed 2h" : "  keyed") : "")}";
    }
}
