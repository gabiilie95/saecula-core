using Ancient.Combat;
using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The step into the blow, drawn (Combat/BlowSteps.cs has the rows, the curves and the reason; ANCIENT_BLOW_STEP, F1 of docs/plans/notleader-and-siege-infantry-plan.md section 7). A blow plays on the
    // arms and the trunk over legs that play the stance, while the body is carried 0.35 to 0.9 m by the lunge, so the feet slid under him. For a body near the camera at the Full level, from the click
    // to the end of the settle (and not otherwise):
    //   * the pelvis (the hips bone) goes forward and down and turns toward the cut, the trunk's heading kept (the spine turned back by what the hips turned): one position added and one rotation, before
    //     the foot IK, so the arms, the guard and the feet are all worked on the body where it now is;
    //   * the REAR foot's ball is pinned where it stood (its heel comes up), by the foot IK's own two-bone solve; when the pelvis goes further than the leg reaches it trails at the leg's full reach,
    //     lifted, instead of sliding, and steps up under the body after the contact;
    //   * the LEAD foot lifts, flies along a low arc over the lunge plus a hand's breadth and lands just before the contact, where it stays until the settle is over, and then the legs ease back to
    //     the clip's in 0.1 s.
    // Nothing of the host's: the hit, its timing and its reach. A body that is not near, or not at the Full level, never starts one; a foot the IK would pull down while it flies is let go (l2Air).
    // Cost: two table reads and two two-bone solves for a body in a blow near the camera; nothing else, nothing allocated. Off (the default of a batch run): not a line of it runs.
    public partial class HumanoidBody
    {
        public static bool BlowStepOn = Switches.Bool("ANCIENT_BLOW_STEP", true, false);

        bool bsActive, bsFresh;
        BlowStepRow bsRow; BlowTimes bsTimes;
        float bsClock, bsW, bsFeetW;
        Vector3 bsBallL, bsBallR, bsYawL, bsYawR;            // the balls of the feet at the click, and the way each foot pointed (flat, from ankle to ball)
        float bsBallH;                                        // how high the ball of a planted foot is over the floor (the lower of the two at the click)
        Vector3 bsRearOut;                                    // where the rear foot's ball was at the contact (it steps from there)
        bool bsRearOutSet, bsRearLandSet;
        Vector3 bsRearLand, bsRearLandYaw;                     // where the rear foot came down after its step up, and the way it pointed (it is held there to the end of the settle)
#if UNITY_EDITOR
        public static bool BlowTrace = Switches.Raw("ANCIENT_FEET_TRACE") == "2" || Switches.Bool("ANCIENT_FEET_TRACE", false, false);
#endif
        public static long BlowStepsBegun;                    // what was done (the tests count)

        public bool BlowStepActive => bsActive;
        bool BlowStepHoldsFeet => bsActive && !bsFresh && bsFeetW > 0.001f;
        public float BlowStepWeight => bsActive ? bsW : 0f;
        public float BlowStepFeetWeight => bsActive ? bsFeetW : 0f;
        public float BlowStepClock => bsClock;
        public BlowStepRow BlowStepRowNow => bsRow;
        // The ball of a foot now (the toes bone: the pictures' and the tests' measure of where a foot stands).
        public Vector3 FootBall(bool left) { if (toesL == null || toesR == null) FindFeet(); var t = left ? toesL : toesR; return t != null ? t.position : transform.position; }

        // A blow begins: `row` and its times, from now. A blow begun over another takes over from it.
        public void BlowStepBegin(BlowStepRow row, BlowTimes times)
        {
            if (!BlowStepOn || times.a < 0.04f) return;
            if (StepDeepOn) row = BlowSteps.Deepened(row);
            bsRow = row; bsTimes = times; bsClock = 0f; bsFresh = true; bsActive = true; bsRearOutSet = false; bsRearLandSet = false; bsExtra = bsExtraVel = 0f;
            if (animator != null && !mounted && FindLegs()) CaptureBlowFeet();                // (the feet as they were shown last frame, solved step included: a blow that follows another starts from where that left them)
            BlowStepsBegun++;
        }

        public void BlowStepBegin(string soldierKey, float a, float r) => BlowStepBegin(BlowSteps.Soldier(soldierKey), new BlowTimes(a, r, 0f, 0.12f));

        // The blow is given up: the step lets go (the usual fade) from where it is.
        public void BlowStepEnd()
        {
            if (!bsActive) return;
            bsClock = Mathf.Max(bsClock, BlowSteps.StepEnd(bsRow, bsTimes));
            bsFresh = false;
        }

        void BlowStepStop() { bsActive = false; bsFresh = false; bsW = 0f; }

        Vector3 BlowHeading() { Vector3 f = transform.forward; f.y = 0f; return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward; }

        // Before the foot IK: the clock, the pelvis, and (the first frame) where the feet stand.
        void ApplyBlowStepPelvis(bool near)
        {
            if (!bsActive) return;
            if (!near || mounted || animator == null || animBand != AnimLod.Full || InWork || OnLadder || !FindLegs()) { BlowStepStop(); return; }
            float s = ScaleY;
            if (bsFresh) CaptureBlowFeet();
            else bsClock += Time.deltaTime * LocalTime;
            if (bsClock > BlowSteps.AllEnd(bsRow, bsTimes)) { BlowStepStop(); return; }
            bsW = BlowSteps.Weight(bsRow, bsTimes, bsClock);
            bsFeetW = (1f - Mathf.SmoothStep(0f, 1f, (bsClock - (BlowSteps.AllEnd(bsRow, bsTimes) - 0.03f)) / 0.03f));          // (the feet go home by stepping, so they hold the step to the end of the fade)
            if (bsW <= 0.001f) return;
            if (hipsT == null) hipsT = Bone(HumanBodyBones.Hips);
            if (hipsT == null) return;
            Vector3 fwd = BlowHeading();
            hipsT.position += (fwd * (BlowSteps.PelvisAlong(bsRow, bsTimes, bsClock) * s) + Vector3.down * (BlowSteps.PelvisDrop(bsRow, bsTimes, bsClock) * s)) * bsW;
            float yaw = BlowSteps.PelvisYaw(bsRow, bsTimes, bsClock) * bsW * (bsRow.leadLeft ? -1f : 1f);         // (a right-handed cut brings the right hip through: toward his left)
            // The lead foot's reach: more of drop where the leg would be out of reach of the place the foot lands (never more than BlowDropMax in all), worked out for the landing and brought in over the tell so that the
            // leg has it when the foot comes down.
            float want = 0f;
            if (bsClock < BlowSteps.StepEnd(bsRow, bsTimes))
            {
                bool left = bsRow.leadLeft;
                Transform hp = left ? hipL : hipR, kn = left ? kneeL : kneeR, an = left ? ankleL : ankleR, to = left ? toesL : toesR;
                Vector3 aT = BlowLeadBall(s, 1f) + (an.position - to.position);
                float reach = ((kn.position - hp.position).magnitude + (an.position - kn.position).magnitude) * 0.985f;
                float hd = new Vector2(aT.x - hp.position.x, aT.z - hp.position.z).magnitude, allowed = reach * reach > hd * hd ? Mathf.Sqrt(reach * reach - hd * hd) : 0f;
                float need = Mathf.Clamp(hp.position.y - aT.y - allowed, 0f, Mathf.Max(0f, BlowDropMax * s - BlowSteps.PelvisDrop(bsRow, bsTimes, bsClock) * s));
                want = need * Mathf.SmoothStep(0f, 1f, bsClock / Mathf.Max(0.02f, BlowSteps.LandAt(bsRow, bsTimes)));
            }
            float dt = Time.deltaTime * LocalTime;
            bsExtra = dt > 0f ? Mathf.SmoothDamp(bsExtra, want, ref bsExtraVel, 0.02f, Mathf.Infinity, dt) : bsExtra;
            if (bsExtra > 0.0005f) hipsT.position += Vector3.down * (bsExtra * bsW);
            if (Mathf.Abs(yaw) > 0.05f)
            {
                TrunkApply();                                                                   // (a turn of the hips under the ledger's: the ledger goes on first, HumanoidBody.Solvers)
                var spine = Bone(HumanBodyBones.Spine);
                Quaternion q = Quaternion.AngleAxis(yaw, Vector3.up);
                hipsT.rotation = q * hipsT.rotation;
                if (spine != null) spine.rotation = Quaternion.Inverse(q) * spine.rotation;                    // (the trunk keeps the heading the blow was keyed to)
            }
        }

        // Where the lead foot's ball is now, and the deepest the pelvis may be asked to go to reach it (a lunge bends the knees: the leg of a standing man reaches 17 cm ahead of his hip).
        Vector3 BlowLeadBall(float s, float flightOverride = -1f)
        {
            bool left = bsRow.leadLeft;
            Vector3 ball0 = left ? bsBallL : bsBallR;
            float t = Mathf.Min(bsClock, BlowSteps.StepEnd(bsRow, bsTimes));
            Vector3 f = BlowHeading(), r = Vector3.Cross(Vector3.up, f);
            Vector3 target = ball0 + f * ((flightOverride >= 0f ? BlowSteps.Stride(bsRow, bsTimes) : BlowSteps.LeadAlong(bsRow, bsTimes, t)) * s);
            // The stance is wide (the guard's side-on feet stand a third of a metre off the hip): a foot stepped into a blow lands more in line, half the way to under the hip, so a leg can reach it.
            Transform hip = left ? hipL : hipR;
            float lateral = Vector3.Dot(hip.position - target, r) * LeadNarrow * Mathf.SmoothStep(0f, 1f, flightOverride >= 0f ? flightOverride : BlowSteps.Flight(bsRow, bsTimes, t));
            target += r * lateral;
            float h0 = left ? bsCapL : bsCapR;
            target.y = FloorAt(target) + Mathf.Lerp(h0, bsBallH, Mathf.SmoothStep(0f, 1f, bsClock / 0.1f)) + BlowSteps.LeadHeight(bsRow, bsTimes, t) * s;
            return target;
        }
        public static float LeadNarrow = 0.6f;               // the share of the foot's lateral distance from its hip taken out by the step
        public static bool StepDeepOn = Switches.Bool("ANCIENT_STEP_DEEP", true, false);          // the pelvis 8 to 12 cm into the blow, not 3 to 6 (BlowSteps.Deepened)
        public static float BlowDropMax = 0.12f;             // metres the pelvis may go down in all (the row's own 3 to 5 cm and what the lead foot's reach asks)
        float bsExtra, bsExtraVel;

        // Where the feet stand and how they point, and how high the balls are over the floor (the lower foot's is the planted one's).
        void CaptureBlowFeet()
        {
            bsFresh = false;
            float s = ScaleY;
            bsBallL = toesL.position; bsBallR = toesR.position;
            bsYawL = FlatTo(toesL.position - ankleL.position); bsYawR = FlatTo(toesR.position - ankleR.position);
            bsCapL = Mathf.Clamp(bsBallL.y - FloorAt(bsBallL), 0f, 0.3f * s); bsCapR = Mathf.Clamp(bsBallR.y - FloorAt(bsBallR), 0f, 0.3f * s);
            bsBallH = Mathf.Clamp(Mathf.Min(bsCapL, bsCapR), 0f, 0.07f * s);
        }
        float bsCapL, bsCapR;                                // each foot's ball over the floor at the click: a foot in the air comes down to the planted height over a tenth of a second

        static Vector3 FlatTo(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-8f ? v.normalized : Vector3.forward; }

        // After the knee and foot fixes, before the ground: the two feet where the step has them.
        void ApplyBlowStepFeet()
        {
            if (!bsActive || bsFeetW <= 0.001f || bsFresh) return;
            float s = ScaleY, t = bsClock, w = bsFeetW;
            bool leadLeft = bsRow.leadLeft;
            Vector3 fwd = BlowHeading();
            // The lead foot: from where it stood along the heading to where the lunge and the step put it; planted there from the landing to the end of the settle, then stepped home.
            {
                bool left = leadLeft;
                Vector3 ball0 = left ? bsBallL : bsBallR, yaw0 = left ? bsYawL : bsYawR;
                float flight = BlowSteps.Flight(bsRow, bsTimes, t), up = BlowSteps.LeadHeight(bsRow, bsTimes, t) * s;
                Vector3 target = BlowLeadBall(s);
                Vector3 yaw = yaw0; float homeK = 0f;
                float stepEnd = BlowSteps.StepEnd(bsRow, bsTimes);
                if (t > stepEnd)
                {
                    homeK = Mathf.Clamp01((t - stepEnd) / BlowSteps.Fade);
                    float along = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(homeK / 0.7f)); along *= along;
                    Vector3 landed = BlowLeadBall(s), home = FootBall(left);
                    landed.y = FloorAt(landed) + bsBallH;
                    target = Vector3.Lerp(landed, home, along);
                    up = homeK >= 0.8f ? 0f : 0.04f * s * Mathf.Pow(Mathf.Sin(homeK / 0.8f * Mathf.PI), 0.4f);
                    target.y = FloorAt(target) + bsBallH + up;
                    yaw = Vector3.Slerp(yaw0, FlatTo(FootBall(left) - (left ? ankleL.position : ankleR.position)), along);
                }
                PlaceFoot(left, target, 0f, w, yaw, out float over);
#if UNITY_EDITOR
                if (BlowTrace) { Vector3 got = FootBall(left); Debug.Log($"BSLEAD t {t:0.000} target {target.x:0.00}/{target.y:0.00}/{target.z:0.00} got {got.x:0.00}/{got.y:0.00}/{got.z:0.00} over {over:0.000} hip {(left ? hipL : hipR).position.x:0.00}/{(left ? hipL : hipR).position.y:0.00}/{(left ? hipL : hipR).position.z:0.00} reachLeg {(((left ? kneeL : kneeR).position - (left ? hipL : hipR).position).magnitude + ((left ? ankleL : ankleR).position - (left ? kneeL : kneeR).position).magnitude):0.000} fwd {fwd.x:0.00}/{fwd.z:0.00}"); }
#endif
                float air = Mathf.Clamp01(up / (0.03f * s));
                if (left) l2AirL = Mathf.Max(l2AirL, air * w); else l2AirR = Mathf.Max(l2AirR, air * w);
            }
            // The rear foot: its ball pinned (the heel up), trailing lifted when the leg is out of reach, stepping home after the contact.
            {
                bool left = !leadLeft;
                Vector3 pin = left ? bsBallL : bsBallR, yaw0 = left ? bsYawL : bsYawR;
                pin.y = FloorAt(pin) + Mathf.Lerp(left ? bsCapL : bsCapR, bsBallH, Mathf.SmoothStep(0f, 1f, t / 0.1f));
                float heel = BlowSteps.HeelUp(bsRow, bsTimes, t) * s;
                float lift = 0f;
                if (t <= bsTimes.a)
                {
                    PlaceFoot(left, pin, heel, w, yaw0, out float over, true);       // (over: how far past its reach the pin was, metres: the foot trails by that, lifted)
                    lift = BlowSteps.TrailLift * s * Mathf.SmoothStep(0f, 1f, over / (BlowSteps.TrailRamp * s));
                    bsRearOut = FootBall(left); bsRearOutSet = true;
                }
                else
                {
                    // Stepping up: from where it trailed (or stood) to where the clip's legs have it now, slow off the ground and done before it lands; held where it lands to the end of the settle, then stepped home.
                    float u = (t - bsTimes.a) / BlowSteps.RearStepDur(bsRow), k = Mathf.Clamp01(u / 0.8f);
                    Vector3 from = bsRearOutSet ? bsRearOut : pin, home = FootBall(left);
                    Vector3 target, yaw;
                    float stepEnd = BlowSteps.StepEnd(bsRow, bsTimes);
                    if (u < 0.8f)
                    {
                        float along = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.7f)); along *= along;          // (over before the foot is down)
                        target = Vector3.Lerp(from, home, along);
                        float hA = bsRearOutSet ? Mathf.Max(0f, from.y - (FloorAt(from) + bsBallH)) : 0f;
                        lift = Mathf.Max(hA * (1f - Mathf.SmoothStep(0f, 1f, k)), 1.1f * bsRow.arc * s * Mathf.Pow(Mathf.Sin(k * Mathf.PI), 0.4f));
                        yaw = Vector3.Slerp(yaw0, FlatTo(home - (left ? ankleL.position : ankleR.position)), along);
                    }
                    else
                    {
                        if (!bsRearLandSet) { bsRearLandSet = true; bsRearLand = home; bsRearLandYaw = FlatTo(home - (left ? ankleL.position : ankleR.position)); }
                        target = bsRearLand; yaw = bsRearLandYaw;
                        if (t > stepEnd)
                        {
                            float homeK = Mathf.Clamp01((t - stepEnd) / BlowSteps.Fade), along = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(homeK / 0.7f)); along *= along;
                            target = Vector3.Lerp(bsRearLand, home, along);
                            lift = homeK >= 0.8f ? 0f : 0.04f * s * Mathf.Pow(Mathf.Sin(homeK / 0.8f * Mathf.PI), 0.4f);
                            yaw = Vector3.Slerp(bsRearLandYaw, FlatTo(home - (left ? ankleL.position : ankleR.position)), along);
                        }
                    }
                    target.y = FloorAt(target) + bsBallH + lift;
                    PlaceFoot(left, target, 0f, w, yaw, out float over);
                }
                float air = Mathf.Clamp01(lift / (0.03f * s));
                if (left) l2AirL = Mathf.Max(l2AirL, air * w); else l2AirR = Mathf.Max(l2AirR, air * w);
            }
        }

        // One foot's ball to `ballTarget` (its heel up by `heel`), the foot pointing along `yaw` (flat), by the two-bone solve of the leg at `w`. `over` is how far past the leg's reach the target was
        // (the ankle was pulled back toward the hip by that): the foot trails.
        void PlaceFoot(bool left, Vector3 ballTarget, float heel, float w, Vector3 yaw, out float over, bool trails = false)
        {
            Transform hip = left ? hipL : hipR, knee = left ? kneeL : kneeR, ankle = left ? ankleL : ankleR, toes = left ? toesL : toesR;
            Vector3 v = ankle.position - toes.position;                         // ball to ankle as the clip has the foot
            float flat = new Vector2(v.x, v.z).magnitude;
            Vector3 v2 = -yaw * flat + Vector3.up * v.y;                         // the foot pointing the pinned way (the ankle behind the ball)
            v2.y += heel;
            float len = v.magnitude; if (v2.sqrMagnitude > 1e-8f) v2 = v2.normalized * len;
            Vector3 ankleTarget = ballTarget + v2;
            float reach = ((knee.position - hip.position).magnitude + (ankle.position - knee.position).magnitude) * 0.985f;
            over = 0f;
            // Out of the leg's reach the foot stays at its height and is drawn in toward the hip along its heading (it trails, keeping its lateral place), not up the line to the hip (that would lift it a quarter of a metre).
            Vector3 hv = ankleTarget - hip.position, flatV = new Vector3(hv.x, 0f, hv.z);
            float dy = hv.y, hmax = reach * reach > dy * dy ? Mathf.Sqrt(reach * reach - dy * dy) : 0f;
            if (flatV.magnitude > hmax)
            {
                over = flatV.magnitude - hmax;
                if (trails)
                {
                    // (a trailing foot is lifted by how far it is drawn from its pin, in the clamp itself: a leg at full stretch cannot lift the ankle straight up)
                    ankleTarget.y += BlowSteps.TrailLift * ScaleY * Mathf.SmoothStep(0f, 1f, over / (BlowSteps.TrailRamp * ScaleY));
                    dy = ankleTarget.y - hip.position.y; hmax = reach * reach > dy * dy ? Mathf.Sqrt(reach * reach - dy * dy) : 0f;
                }
                Vector3 f = BlowHeading(), r = Vector3.Cross(Vector3.up, f);
                float along = Vector3.Dot(flatV, f), side = Mathf.Clamp(Vector3.Dot(flatV, r), -hmax, hmax);
                float newAlong = Mathf.Sign(along == 0f ? 1f : along) * Mathf.Sqrt(Mathf.Max(0f, hmax * hmax - side * side));
                Vector3 p2 = hip.position + f * newAlong + r * side;
                ankleTarget = new Vector3(p2.x, reach * reach > dy * dy ? ankleTarget.y : hip.position.y - reach, p2.z);
            }
#if UNITY_EDITOR
            if (BlowTrace) Debug.Log($"BSPF {(left ? "L" : "R")} t {bsClock:0.000} over {over:0.000} reach {reach:0.000} dy {dy:0.000} hmax {hmax:0.000} flat {flatV.magnitude:0.000} ballT {ballTarget.x:0.00}/{ballTarget.y:0.00}/{ballTarget.z:0.00} ankleT {ankleTarget.x:0.00}/{ankleTarget.y:0.00}/{ankleTarget.z:0.00} hip {hip.position.x:0.00}/{hip.position.y:0.00}/{hip.position.z:0.00} v {v.x:0.00}/{v.y:0.00}/{v.z:0.00} heel {heel:0.00} w {w:0.00}");
#endif
            Quaternion keep = ankle.rotation;
            Quaternion pitch = Quaternion.FromToRotation(v, v2);
            SolveTwoBone(hip, knee, ankle, ankleTarget, knee.position + LegsForward * 0.3f * ScaleY, w);
            ankle.rotation = Quaternion.Slerp(keep, pitch * keep, w);
        }
    }
}
