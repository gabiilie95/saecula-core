using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    public enum Readiness { Relaxed = 0, Alert = 1, Combat = 2 }
}

namespace Ancient.Combat
{
    // Who a body is for the readiness rules (BodyVisuals.Readiness picks it once from the unit).
    public enum ReadyKind { Leader = 0, Soldier = 1, Townsfolk = 2 }

    // The per-type rules of the one readiness state machine, as data (the owner, 2026-11-25: one model for the leader, the soldiers and the fighting townsfolk). Every row is the same today, which is
    // how it played before: the numbers moved here from BodyVisuals.Readiness, bit for bit. A change for one kind of body is a change to its row and nothing else.
    //   CombatHold / AlertHold / DrawAlert   seconds: Combat holds this long after the last threat, then Alert this long, then Relaxed; a weapon just drawn is Alert this long
    //   AlertRange / CombatRange / ScanEvery metres to a foe that puts him on Alert, and in Combat; seconds between looks
    //   CapitalQuiet                         in the capital (a visit, no bout) a sight or a draw alerts nobody: only a guard or a blow does
    //   SheatheMoving                        the weapon is put away while he moves to an order and is not in Combat (the squads' swords sheathed on the march). ON for the soldiers' row in play since
    //                                        feature/sheathe-on-march (ANCIENT_SHEATHE_ON_MARCH, off in a batch run), off for the leader (his own R key) and the townsfolk
    public sealed class ReadyRule
    {
        public float CombatHold = 4f, AlertHold = 6f, DrawAlert = 3f;
        public float AlertRange = 14f, CombatRange = 3.5f, ScanEvery = 0.5f;
        public bool CapitalQuiet = true;
        public bool SheatheMoving = false;
    }

    public static class ReadinessRules
    {
        // The rows (live: a test or the debug menu may tune one). Every kind starts as the old shared numbers.
        public static readonly ReadyRule[] Rows = { new ReadyRule(), new ReadyRule(), new ReadyRule() };
        public static ReadyRule For(ReadyKind k) => Rows[(int)k];

        // The soldiers' row sheathes on the march (owner 2026-11-25: "squads moving to orders out of combat sheathe their weapons"; BodyVisuals.MarchSheathe.cs). The Dev row "Sheathe on the march" sets it live.
        public static bool SoldiersSheatheOnMarch { get => Rows[(int)ReadyKind.Soldier].SheatheMoving; set => Rows[(int)ReadyKind.Soldier].SheatheMoving = value; }
        static ReadinessRules() { SoldiersSheatheOnMarch = Switches.Bool("ANCIENT_SHEATHE_ON_MARCH", true, false); }

        // What the state is this long after the last threat and the last alert (the rule, with no clock of its own).
        public static Ancient.Rts.Readiness StateFor(ReadyRule r, float sinceCombat, float sinceAlert)
            => sinceCombat < r.CombatHold ? Ancient.Rts.Readiness.Combat : Mathf.Min(sinceCombat, sinceAlert) < r.AlertHold ? Ancient.Rts.Readiness.Alert : Ancient.Rts.Readiness.Relaxed;

        // THE place for "a squad moving to an order out of combat sheathes": true when this row sheathes at this state, on the move to an order. BodyVisuals.TickReadiness asks it after the state is
        // decided (and calls SetSheathedNow with the answer); it is false for every row today, so nothing is asked of the body yet.
        public static bool WantsSheathed(ReadyRule r, Ancient.Rts.Readiness state, bool movingToOrder) => r.SheatheMoving && movingToOrder && state != Ancient.Rts.Readiness.Combat;

        public enum MarchAct { Keep, Sheathe, Draw }

        // One body's step on the march, each frame (BodyVisuals.MarchSheathe.cs). `byMarch`: this rule put his weapon away (a weapon put away by anything else is never touched here). `foeNow`: the last look found a foe
        // within AlertRange, or he has a target; `foeRecent`: a foe was seen within the last AlertHold seconds. `busy`: a sheathe or draw clip is still playing.
        //   drawn:   put it away when the row sheathes on a move to an order out of combat (WantsSheathed) and no foe was seen for AlertHold seconds (so a foe at the edge of sight does not make him sheathe and draw by turns);
        //   sheathed by the march: draw at once on Combat or a foe seen now, or when the row stops sheathing (the switch turned off); arriving at the order keeps it put away (a relaxed squad at rest, not a draw at every halt).
        public static MarchAct March(ReadyRule r, Ancient.Rts.Readiness state, bool movingToOrder, bool byMarch, bool foeNow, bool foeRecent, bool busy)
        {
            if (busy) return MarchAct.Keep;
            if (byMarch) return !r.SheatheMoving || state == Ancient.Rts.Readiness.Combat || foeNow ? MarchAct.Draw : MarchAct.Keep;
            return WantsSheathed(r, state, movingToOrder) && !foeNow && !foeRecent ? MarchAct.Sheathe : MarchAct.Keep;
        }
    }

    // The clock of one body's readiness: when the last threat and the last alert were. Inputs: a guard / a blow / a hit / a stagger (Threat), a foe seen (Sighted), the weapon drawn (Drawn).
    public struct ReadyClock
    {
        public float combatAt, alertAt;
        public static ReadyClock Fresh => new ReadyClock { combatAt = -100f, alertAt = -100f };
        public void Threat(float now) { combatAt = now; }
        public void Drawn(float now) { alertAt = now; }
        public void Sighted(ReadyRule r, float now, float distance) { alertAt = now; if (distance < r.CombatRange) combatAt = now; }
        public Ancient.Rts.Readiness Want(ReadyRule r, float now, bool capital)
        {
            if (capital && r.CapitalQuiet) alertAt = Mathf.Min(alertAt, combatAt);          // (the capital: no alert from sights or the draw, only a guard or a blow; kept, as it always was)
            return ReadinessRules.StateFor(r, now - combatAt, now - alertAt);
        }
    }
}
