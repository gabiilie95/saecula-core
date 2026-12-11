using Ancient.Core;
using UnityEngine;

namespace Ancient.Rts
{
    // How ready for a fight a man with a drawn weapon stands (the owner, 2026-11-16: the wide, shield-forward fighting stance with no foe near looked aggressive). One state for every body:
    //   Relaxed  no threat: the civil stance and its idle variety (HumanoidBody.IdleLife, Loco2), the shield carried low at the side;
    //   Alert    a foe seen, or the weapon just drawn: the civil stance still, the shield raised a little in front, the soldier's ready idles;
    //   Combat   a guard, a blow given or taken, or a foe in reach: the sword stance (the pack's wide idle) and the guard, as ever.
    // BodyVisuals.Readiness decides the state (and the times); this part only takes the stance and the shield pose to it, blended. A body nobody drives stays in Combat: the old pose, bit for bit.
    public partial class HumanoidBody
    {
        public static Vector3 AlertShieldRaise = Vector3.zero;            // the carried board's middle moves by this in Alert (body frame, metres at scale 1): up and a little forward
        public static Vector3 RelaxedShieldDrop = Vector3.zero;          // (an extra on top of ShieldHold.RelaxedAt, for tuning)
        public static float RelaxedShieldYaw = -82f, RelaxedElbowMax = 165f;                    // the face of the board turns out to the side (negative yaw is to the left: a positive one faced it into his body, the rc10 picture), and the arm may hang straight to it        // ... and by this when Relaxed: lower and in against the leg
        public static float ReadyBlend = Ancient.Combat.ResponseTable.ShieldReady;                                                // seconds for the shield to follow a change of state

        Readiness ready = Readiness.Combat;
        float readyAlertW, readyRelaxW;
        public Readiness ReadyState => ready;
        bool ReadyBlending => readyAlertW != (ready == Readiness.Alert ? 1f : 0f) || readyRelaxW != (ready == Readiness.Relaxed ? 1f : 0f);
        public float ShieldCarryWeight => shieldCarryW;
        public float ReadyAlertWeight => readyAlertW;
        public float ShieldFaceDot => guardShield == null ? 1f : Vector3.Dot(guardShield.rotation * Vector3.left, transform.forward);          // (the painted face's direction against the body's front: above 0.5 when it points out; the tests and the pictures read it)
        public float ReadyRelaxedWeight => readyRelaxW;
        public static float ReadyRunFrom = 2.6f, ReadyRunBelow = 2.0f;          // m/s: at a jog or a run a man with a drawn weapon keeps the weapon's own gait whatever his readiness (the sword jog the owner picked for the leader, the sword run of the others), with hysteresis
        bool readyRunning;
        bool EaseStanceWanted => ready != Readiness.Combat && !readyRunning;                    // (the sword stance in Combat, and whenever he is running: readiness changes the arms and the shield, not the gait at speed)

        public void SetReadiness(Readiness r)
        {
            if (ready == r) return;
            bool stanceChanges = (ready == Readiness.Combat) != (r == Readiness.Combat);
            ready = r;
            if (stanceChanges) PickStance();
        }

        // Every frame from ApplyGuard: the shield's share of each state follows the state.
        void TickReadiness(float dt)
        {
            bool run = ready != Readiness.Combat && speedNow >= (readyRunning ? ReadyRunBelow : ReadyRunFrom);
            if (run != readyRunning) { readyRunning = run; PickStance(); }
            float k = dt / Mathf.Max(0.05f, StatePosture(Ancient.Combat.PostureKind.Ready, 0f, 1f, ReadyBlend));
            readyAlertW = Mathf.MoveTowards(readyAlertW, ready == Readiness.Alert ? 1f : 0f, k);
            readyRelaxW = Mathf.MoveTowards(readyRelaxW, ready == Readiness.Relaxed ? 1f : 0f, k);
            float raw = ReadyStillRaw;
            readyStillS = raw <= readyStillS ? ReadyStillFall(readyStillS, raw, dt) : Mathf.MoveTowards(readyStillS, raw, dt / Mathf.Max(0.02f, ReadyStillIn));          // (the fall is eased too: HumanoidBody.ReadyEase)
        }

        public static float RelaxedHang = 0f;                                                   // metres at scale 1 the board hangs below the hand when Relaxed (0 since si1: the hand is on the grip and the board stands on it, Combat/ShieldHold.cs; 0.42 was the old dangle)
        public Ancient.Data.ShieldKind shieldKind = Ancient.Data.ShieldKind.Oval;          // the board's kind (BodyVisuals.SetShield): its size sets where it is held at ease
        Vector3 ReadyHang(float scale) => -transform.up * (RelaxedHang * scale * readyRelaxW * ReadyStill);


        public static float AlertElbowMax = 140f;                                              // the arm may stretch to this at the elbow in Alert (the board at the waist, forward: 112 drew it in to the chest)
        public float ReadyElbowMax(float elbowMax) { float k = ReadyStill * (1f - SideOnWeight); return Mathf.Lerp(Mathf.Lerp(elbowMax, AlertElbowMax, readyAlertW * k), RelaxedElbowMax, readyRelaxW * k); }          // (not in the side-on stance: its board is placed by HumanoidBody.SwordSide)
        public float ReadyStillNow => ReadyStill;
        float readyStillS;                                                                      // ReadyStillRaw as it is shown: it falls at once (a walker's or a blow's board is the guard's) and comes in over ReadyStillIn seconds (a dead stop jumped it 0 to 1 in a frame: the leaning board was 0.67 m from the shoulder against a 0.48 reach, rf28)
        public static float ReadyStillIn = Ancient.Combat.ResponseTable.ShieldReadyStill;
        float ReadyStill => readyStillS;
        float ReadyStillRaw => (1f - Mathf.Clamp01(PaceNow / 0.6f)) * (1f - shieldBackW) * (InWork || Time.time < stowUntil || StowWanted() ? 0f : 1f) * (Acting ? 0f : 1f);          // (not in a blow or a hit: the board of an action is the guard's, as the comment below says; gate triage 2026-11-22: at ease it turned the board 82 degrees to the side under a blow, the knuckles 90 degrees off the bar, the fist 5 to 7 cm short of the handle)          // (not at work: the board is slung on the back there, and the work rig has the arm)          // (standing: an idle gesture is no blow; a blow is Acting)

        public static float AlertShieldYaw = 0f, ReadyShieldLean = 0f;                     // Alert: the board upright and square to the front; Relaxed: upright, its face to the side

        void ReadyShield(ref Vector3 carryAt, ref float carryYaw, ref float carryLean)
        {
            float still = ReadyStill;          // (only standing and not in a blow: a walker's and a runner's board has its own place)
            if (still <= 0f) return;
            if (readyAlertW > 0f)          // (the places by the board's size: Combat/ShieldHold.cs; the baked board's own carry lift, shieldAtBias.y, is taken off them: it is added again below)
            {
                float w = readyAlertW * still * (1f - SideOnWeight);          // (the side-on stance sets the board's place itself, HumanoidBody.SwordSide: not moved by the idle places; the yaw is not scaled by it: SideOnShield replaces the yaw by its own at its weight, so the fade out of the stance is a clean blend of the two, not the baked board's own turn)
                carryAt = Vector3.Lerp(carryAt, Ancient.Combat.ShieldHold.AlertAt(shieldKind) + Vector3.down * shieldAtBias.y, w) + AlertShieldRaise * w; carryYaw = Mathf.Lerp(carryYaw, AlertShieldYaw, readyAlertW * still); carryLean = Mathf.Lerp(carryLean, ReadyShieldLean, w);
            }
            if (readyRelaxW > 0f)
            {
                float w = readyRelaxW * still * (1f - SideOnWeight);
                carryAt = Vector3.Lerp(carryAt, Ancient.Combat.ShieldHold.RelaxedAt(shieldKind) + Vector3.down * shieldAtBias.y, w) + RelaxedShieldDrop * w; carryYaw = Mathf.Lerp(carryYaw, RelaxedShieldYaw, readyRelaxW * still); carryLean = Mathf.Lerp(carryLean, ReadyShieldLean, w);
            }
        }
    }
}
