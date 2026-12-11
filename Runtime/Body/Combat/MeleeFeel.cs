using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // "Melee feel" (docs/MELEE_FEEL.md): the leader's third-person blows made weighty and move-based. A click begins a MOVE (anticipation, contact, recovery: MoveSet) whose damage lands
    // at the blade's contact, not at the click; the body lunges, turns and slows with it; the contact is felt (a freeze of the two bodies alone, the camera, sound, sparks, dust, blood).
    // Every number is a public field here (the moves' own are in MoveSet, addressed as "sword1.a"), and one switch turns the whole of it off:
    //
    //   ANCIENT_MELEEFEEL=0 (or MeleeFeel.On = false) gives the leader's combat as it was, exactly (the lab's "before").
    //   ANCIENT_MELEEFEEL=1 turns it on in a batch run. By default it is on when the game is played and off in a batch run (the smoke test, the soaks, the lab, the picture
    //   runs), so that nothing but a section that asks for it is moved by it.
    //   ANCIENT_FEEL_SET="hitstop=0.1,lungeSword=0.4,sword1.a=0.2" overrides numbers by name in a run (MeleeFeel.Tune); the names are the fields below and the moves' (MoveSet.Tune).
    //
    // Only the leader played on foot is dressed like this (the soldiers' fighting is Combat2's); it is all on the machine of the player: the host resolves the blows (the contact is a
    // timer of the leader's controller, the same on every machine that runs it), and what is felt (freeze, camera, sparks, blood) is the player's screen alone.
    public static partial class MeleeFeel
    {
        static int state;                                           // 0: not decided yet, 1: on, 2: off

        // What the switch is when nobody has set it: the environment's word, else on in play and off in a batch run.
        public static bool Default
        {
            get
            {
                string e = Switches.Raw("ANCIENT_MELEEFEEL");
                if (e == "0") return false;
                if (e == "1") return true;
                return !Application.isBatchMode || Switches.PlayProfile;
            }
        }

        public static bool On
        {
            get { if (state == 0) { state = Default ? 1 : 2; TuneFromEnvironment(); } return state == 1; }
            set { if (state == 0) TuneFromEnvironment(); state = value ? 1 : 2; }
        }

        // ---------------------------------------------------------------- the freeze at contact (seconds of real time; only the bodies of the two fighters stop, never the world)

        public static float HitStop = 0.09f;                         // a heavy blow's freeze (the drawn-back blow, the crushing blow); every move has its own share of it (light 0.33 = 0.03 s, two frames; medium 0.55 = 0.05 s)
        public static float KillFreeze = 0.04f;                      // on top, when the blow kills
        public static float KillSlowSeconds = 0.25f, KillSlowSpeed = 0.35f;        // after a kill the two bodies play on at this share of their speed for this long

        // ---------------------------------------------------------------- the camera at contact

        public static float KickScale = 1f, KickSeconds = 0.08f;               // a kick of the view along the blow (the move's metres times this; negative is a recoil), in over this long and back over twice it
        public static float PunchLight = 0.5f, PunchHeavy = 2.5f;              // degrees of field of view the picture narrows by
        public static float DollyIn = 0.12f, DollyRange = 5f, DollyEase = 3f;   // the view comes this share nearer while a foe is within the range; eased; the wheel wins (ThirdPersonCamera)
        public static float DollyScrollHold = 4f;                               // seconds the dolly stays out of the way after the wheel was turned
        public static float ShakeScale = 1f;                                    // all camera shake of the blows together

        // ---------------------------------------------------------------- how a blow is carried out (the moves' own numbers are in MoveSet)

        public static float ConsulCooldown = AttackTable.ConsulCooldown;                 // the swing time the move table is written for (the Consul with the short sword: 0.6 x 0.9); other leaders and gear scale it
        public static float TempoMin = AttackTable.TempoMin, TempoMax = AttackTable.TempoMax;      // the scale of recoveries by the leader's attackCooldown, kept within these
        public static float AnticipationTempo = AttackTable.AnticipationTempo;               // and the anticipation follows it by this power only (a slow man's wind-up is not as slow as his recovery)
        public static float LightAnticipationMax = AttackTable.LightAnticipationMax;           // the tell of a first blow never longer (online: the host resolves the blow, and a human reacts in about this)
        public static int KeyedClips = 1, SignatureFinishers = 1;  // 0: the axe, falx, spear sweep and gladius stab play the one-handed Mixamo clips as in F2 / no people's own finisher (ANCIENT_FEEL_SET="keyedclips=0"; for comparisons and the lab)
        public static bool Keyed => KeyedClips != 0;
        public static bool Signatures => SignatureFinishers != 0;
        public static float EaseIn = AttackTable.EaseIn, EaseOut = AttackTable.EaseOut;          // the clip's raise starts slowly and arrives quickly at the contact (1 is the clip's own pace), and leaves it quickly and settles
        public static float ActiveWindow = AttackTable.ActiveWindow;                   // seconds after contact the blade is still 'in the air' (turning slowly, blade trail on)
        public static float PreTurnMax = 25f;                       // degrees the leader snaps toward his aim at the click; the rest is turned at the rates below
        public static float TurnAnticipation = 360f, TurnActive = 60f, TurnRecovery = 240f;       // degrees a second he can turn in each phase (720 walking)
        public static float WalkAnticipation = 0.5f, WalkActive = 0.35f, WalkRecovery = 0.85f;      // his walking pace in each phase
        public static float LungeTime = 0.12f, LungeStop = 0.9f;            // the lunge is done in this long before contact, and ends this far (edge to edge) from the foe
        public static float LungeSword = 0.5f, LungeSpear = 0.9f, LungeAxe = 0.4f, LungeFinisher = 0.8f, LungeHeavy = 0.6f;       // metres
        public static float LungeEmpty = 0.5f;                      // with no foe in the cone the lunge is this share of the move's (the blow still commits him)
        public static float SoftRange = 4f, SoftCone = 35f;         // the foe he turns and lunges at: the nearest within this many metres in this many degrees of his aim
        public static float GuardFrom = AttackTable.GuardFrom;                      // the guard can be raised from this share of the recovery
        public static float RollBuffer = 0.15f, AttackBuffer = 0.22f;       // a press this recent is kept until the move lets it through (a roll pressed in an anticipation is kept all through it; the guard is a held button and comes up when the move allows)
        public static float HeavyAnticipation = AttackTable.HeavyTell, HeavyRecovery = AttackTable.HeavyRecovery, HeavyCommit = AttackTable.HeavyCommit;   // the drawn-back blow: contact this long after the release, then this recovery
        // ANCIENT_TAP_AT_PRESS (docs/plans/anim-pipeline-streamline.md, B0/B1): the light blow of a tap begins at the press (the older rule, CommanderController.Wind), not at the release. On in play (owner decided
        // 2026-12-10: the controls answer at once, the wind-up keeps its weight), off in a batch run (the recorded sections keep their rule): a tap answers a click's length sooner, a hold shows the light raise
        // waiting at the top before it turns heavy.
        public static bool TapAtPress { get => !PressDecides; set => PressDecides = !value; }
        public static bool PressDecides = !Switches.Bool("ANCIENT_TAP_AT_PRESS", true, false);                     // a click that may be a hold begins its light blow at the release, not the press: a hold goes straight to the heavy blow, no jab first (false: the old wait-at-the-top, CommanderController.Wind)
        // ANCIENT_QUICK_CANCEL (docs/plans/anim-pipeline-streamline.md, B2; Combat/CancelRules.cs): the leader gets out of a LIGHT blow sooner: the guard from 20% of its recovery, a roll in the first 40% of its
        // anticipation gives it up unstruck (its stamina back), the full pace in the last third of its recovery. On in play, off in a batch run. No tell, damage, cost or poise is changed.
        public static bool QuickCancel = Switches.Bool("ANCIENT_QUICK_CANCEL", true, false);
        public static float WindShare = AttackTable.WindShare;                       // a click still held when its blow's raise has gone this share of the anticipation waits there at the top: let go it strikes (a light blow), held to the heavy threshold it becomes the heavy blow's wind-up (0 turns this off: the light blow strikes at once, then the heavy follows)

        // ---------------------------------------------------------------- manual missile weapons (hold to draw, release to loose: CommanderController.Bow)

        public static float BowMinDraw = 0.18f;                     // a tap looses once the draw has been held this long (seconds): the shortest shot
        public static float TapDamage = 0.35f, TapRange = 0.5f, TapSpeed = 0.6f, TapSpread = 2.5f;       // a shot at the least draw: its damage, range and speed as shares of a full draw's, and its scatter as a multiple of it
        public static float DrawCurve = 1f;                         // the shot rises from the tap's numbers to the full draw's as (progress to this power): 1 straight, over 1 late
        public static float TapCostShare = 0.4f;                    // a tap's breath is this share of the shot's (the rest comes back at the release)
        public static float HoldTighten = 0.7f, HoldTightenSeconds = 1.2f;       // a full draw held on closes the scatter to this share, over this long
        public static float SteadySeconds = 4f, WaverRamp = 2f, WaverSpread = 2.5f;       // the arm holds this long at full draw, then gives out over this long; the scatter grows by this much times that
        public static float DrawHoldDrain = 0f, SteadyDrain = 0f;       // breath a second held at full draw, and holding RMB steady: nothing since 2026-11-02 (the owner: "bow aiming shouldnt drain stamina, just when I fire"; the shot still costs its wind). Were 3 and 5: ANCIENT_FEEL_SET="drawholddrain=3,steadydrain=5" brings the tiring arm back, with its waver (CommanderController.Bow: the arm only tires while the drain is above 0)
        public static float MinRecover = 0.35f, CancelRecover = 0.25f, MaxDrawHold = 60f;       // the least time after a shot, after a draw let down; the longest a draw may be held in the combat's books
        public static float ThrowDrawJavelin = 0.45f, ThrowDrawSling = 0.55f, ThrowRelease = 0.07f;       // a throw's wind-up (the bow's is its clip's 0.8 s), and from the release to the missile leaving the hand
        public static float DrawFov = 3f;                           // degrees the view narrows by at full draw (not with the effects off)

        // ---------------------------------------------------------------- sound

        public static float WhooshLead = 0.05f;                     // the swing's whoosh sounds this long before contact
        public static float WhooshGap = 0.12f, HitLayerGap = 0.05f, FallGap = 0.3f;       // seconds between two of the cue (a crowd must not stack them)
        public static float WhooshVolume = 0.5f, ArmourVolume = 0.6f, ClothVolume = 0.55f, FallVolume = 0.6f;

        // ---------------------------------------------------------------- sparks, dust, blood

        public static int SparksLight = 7, SparksHeavy = 18;       // sparks off armour or a shield, by weight
        public static int DustHeavy = 6;                           // puffs off the ground under a heavy blow
        public static int BloodLight = 4, BloodHeavy = 12, BloodKill = 18;          // droplets thrown by a wound, a heavy one, a killing blow
        public static float BloodFade = 40f;                       // seconds a stain lasts (it fades the last third)
        public static int DecalsMedium = 16, DecalsHigh = 40;      // stains kept at each graphics level (Low: none)
        public static float StainSize = 0.55f;                     // metres across, a middling splash
        public static float TrailSeconds = 0.12f, TrailWidth = 0.10f;          // the blade's streak: how long it lingers, how wide it starts
        public static float TrailFrom = 0.6f;                      // and it begins this far through the anticipation (the fast part of the swing)

        // ---------------------------------------------------------------- reading ANCIENT_FEEL_SET

        static void TuneFromEnvironment()
        {
            string set = Switches.Raw("ANCIENT_FEEL_SET");
            if (!string.IsNullOrEmpty(set)) Tune(set);
        }

        static readonly System.Collections.Generic.Dictionary<System.Reflection.FieldInfo, object> shipped = new System.Collections.Generic.Dictionary<System.Reflection.FieldInfo, object>();

        // "name=value,name=value": a float or integer field of this class by name (case-insensitive), or a move's number ("sword1.a", "spear3.lunge": MoveSet.Tune). Returns the number set.
        public static int Tune(string set)
        {
            int n = 0;
            var moves = new System.Collections.Generic.List<(string, float)>();
            foreach (var part in set.Split(new[] { ',', ';' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = part.Split('=');
                if (kv.Length != 2 || !float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) continue;
                string name = kv[0].Trim().ToLowerInvariant();
                if (name.Contains(".")) { moves.Add((name, v)); continue; }
                foreach (var f in typeof(MeleeFeel).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                {
                    if (f.IsLiteral || f.Name.ToLowerInvariant() != name) continue;
                    if (f.FieldType != typeof(float) && f.FieldType != typeof(int)) continue;
                    if (!shipped.ContainsKey(f)) shipped[f] = f.GetValue(null);
                    if (f.FieldType == typeof(float)) f.SetValue(null, v); else f.SetValue(null, Mathf.RoundToInt(v));
                    n++; break;
                }
            }
            MoveSet.RefreshFromFeel();                                            // (the lunges and the drawn-back blow's times are fields of this class, copied into the moves)
            foreach (var (name, v) in moves) if (MoveSet.Tune(name, v)) n++;
            return n;
        }

        // The numbers as shipped, after any Tune (the lab tries several in one run).
        public static void ResetTunables()
        {
            foreach (var kv in shipped) kv.Key.SetValue(null, kv.Value);
            shipped.Clear();
            MoveSet.ResetTunables();
        }

        // The paragraph of the help panel (F1) about the blows' feel.
        public static string BowHelp => "With the bow, sling or javelin out: press and hold the click to draw and let go to loose; nothing is loosed while you hold, a quick tap is a short weak shot and a full draw is a full one, holding it on steadies the aim a little. Aiming costs no wind, only the shot does. A roll, Esc, E, a blow taken, or the right button pressed in the draw lets it down without loosing (no round is used); the right button held before it steadies the aim as ever.";

        public static string HelpText => On
            ? BowHelp + " Blows have weight: the swing begins when you click and the blade lands a moment later, so choose the moment. A swing commits you: you walk slowly, turn slowly and step into the nearest foe in front of you. Roll and guard wait for the swing to let them through (a press just before it does is kept), and the second and third blows of a chain come on the rhythm of the first. A drawn-back blow (hold the click) and the crushing blow (Q) are slower and heavier still: a click held on goes straight into the wind-up, the sword stopping at the top of the swing with no light blow struck first, and strikes when you let go (let go before the heavy threshold and it is the light blow after all). Taps are one blow. " + ImpactSetting.Help
            : ImpactSetting.Help;

        // The leader's pace of recovery from his swing time (the Consul with the short sword is 1): gear and peoples still differ.
        public static float Tempo(float attackCooldown) => Mathf.Clamp(attackCooldown / Mathf.Max(0.05f, ConsulCooldown), TempoMin, TempoMax);
    }
}
