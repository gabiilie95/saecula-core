using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // A villager's axe or pick, carried: on the right shoulder, the haft across it and the head hanging behind, the right hand up at the shoulder holding it. It was
    // held down at the side like a stick, its head on the ground or through the hem of the skirt (docs/HUMAN_ART_PASS.md). Over whatever the legs are doing (standing, the walk
    // up to a stroll), after the animator and the fists: the right arm is solved to the shoulder, the hand turned a little to the haft's line, the tool put where the fist
    // holds it. It comes in and out over a quarter of a second; any action (a blow, a wound), work, a run, the saddle or a held guard puts it back in the hand at the side.
    // Only for people who are told to (BodyVisuals.shoulderTools: the working people).
    public partial class HumanoidBody
    {
        public static bool ShoulderCarryOn = true;
        public bool carryBlocked;                  // a load is on the back: the haft would go through it, so the tool stays in the hand at the side (RtsUnit.Load sets it)
        // The hand, from the right shoulder joint, in the body's own axes (right, up, forward; metres at body scale 1), and the haft's line from butt to head (the head behind).
        public static Vector3 CarryHand = new Vector3(0.02f, 0.06f, 0.22f), CarryShaft = new Vector3(0.07f, -0.14f, -1f);
        public static float CarryBlend = 4f, CarryMaxSpeed = 3.0f, CarryGripAngle = 55f;
        // The Dacian falx carried across the right shoulder like a scythe (docs/plans/shield-variety-findings.md section 5.3; the owner's decision: a visible carry): the fist low in front of the right hip, the haft resting on
        // the top of the shoulder 0.55 along it and the blade standing up behind and curling down over the back. In the body's own axes (right, up, forward; metres at body scale 1, the root at the feet): where the fist
        // closes (the weapon's origin), the haft's line from butt to blade and the way the hook bends (down, back and inward). The findings' first numbers (25 degrees back, 13 inward, rest point 0.12;1.58;-0.04) put the haft
        // 1.6 cm from the temple in the game (the sections' 5 cm rule), so it rests a little further out and back (rest point 0.15;1.58;-0.06) and leans 35 degrees back, straight in the side plane: the findings' own alternative
        // (their 6.1 numbers). 2026-11-21: the head's skin has grown about 2.8 cm at the side since (the reading fell from 5.2 to 2.4 cm with the same haft; the falx's own new collars are 0.3 cm of it), so the haft
        // also leans 4 degrees outward from the fist: rest point 0.19;1.58;-0.055, still on the top of the shoulder. Fighting puts it back in the hand for FalxFightSeconds.
        public static Vector3 FalxFist = new Vector3(0.15f, 1.13f, 0.26f), FalxHaft = new Vector3(0.07f, 0.819f, -0.574f), FalxHook = new Vector3(-0.35f, -0.5f, -0.75f);
        public static float FalxFightSeconds = 4f;
        float carryFightUntil;
        bool carryFalx;
        public static bool CarryReleaseOn = Switches.Raw("ANCIENT_CARRY_RELEASE") != "0";          // (the haft kept across the fist while the carry comes in or lets go: see ApplyCarry)
        public static float CarryReleaseAngle = 45f;          // degrees between the haft and the knuckles' line at most on the way (the checker's medium is 55; the carry and the rest are 37 for the falx)
        public static int CarryReleaseTurns;                  // (frames it turned the haft back, for the tests)
        public bool FalxCarried => carryFalx && carryW >= 1f;
        public void NoteFight() { if (carryFalx) carryFightUntil = Time.time + FalxFightSeconds; }          // (a blow struck or taken: the falx stays in the hand a few seconds)

        Transform carryTool, carryRest;
        float carrySlide, carryW;
        Vector3 carryRestPos; Quaternion carryRestRot;
        Transform shoulderR, elbowR, wristR, indexR, littleR;
        Vector3 acrossLocal; bool acrossKnown;      // from the little finger's knuckle to the forefinger's, in the hand's frame
        public float CarryWeight => carryW;

        // The tool carried this way (`slide` along its z from its origin to where the fist closes), or null for none. Called by whoever puts a tool in the hand, after it is placed
        // there (so its place in the hand is what it goes back to). With none the arm still comes down from the shoulder over a quarter of a second (it must not snap), the tool
        // being where the hand holds it.
        public void SetShoulderCarry(Transform tool, float slide, bool falx = false)
        {
            carryFalx = tool != null && falx;
            if (carryTool != null && carryTool != tool && carryToolMoved) { carryTool.localPosition = carryRestPos; carryTool.localRotation = carryRestRot; carryToolMoved = false; }
            carryTool = tool; carrySlide = slide; carryCached = false;
            if (tool != null) { carryRestPos = tool.localPosition; carryRestRot = tool.localRotation; carryToolMoved = false; }
        }
        bool carryToolMoved;

        // The arm's pose while the carry is steady, kept as the local turns of the three bones and put back on the frames between (the animator writes them every frame). Beyond
        // BodyVisuals.HoldDistance of the camera the arm is worked out only on every lodStep-th frame (each body on frames of its own) and held for the one or two in between, where it
        // is a centimetre or two off what the solve would have made, and a pixel or two at that distance; near, it is worked out every frame.
        Quaternion carryUp, carryFore, carryHand;
        bool carryCached; int carryCachedFrame;
        public int lodStep = 1;                    // 1 near the camera, then 2, 4 and 6 farther (BodyVisuals.UpdateLod)
        // How many frames apart an arm held in a pose by a solve (the carried tool, the carried shield) is worked out: lodStep, doubled for someone standing about (the trunk hardly moves).
        int ArmStep()
        {
            int k = FixAlways ? 1 : lodStep;
            if (k > 1 && speedNow < 0.1f && !Acting) k = Mathf.Min(8, k * 2);
            return k;
        }
        // Whether it is worked out this frame: every k-th, each body on frames of its own.
        bool ArmDue(int k, int frame) => k <= 1 || ((uint)frame + ownSeed) % (uint)k == 0;

        void ApplyCarry()
        {
            if (carryW <= 0f && (carryTool == null || !ShoulderCarryOn)) return;                     // (nobody carries anything, or it is switched off: nothing at all, not even the clock)
            // Steady: the same three turns again.
            int step = ArmStep(), frame = Time.frameCount;
            if (carryCached && step > 1 && carryW >= 1f && carryTool != null && shoulderR != null && !ArmDue(step, frame) && frame - carryCachedFrame < step
                && ShoulderCarryOn && !carryBlocked && !mounted && speedNow <= CarryMaxSpeed && guardW <= 0.01f && !Acting && !holding && workLen <= 0f && !InWork)
            {
                shoulderR.localRotation = carryUp; elbowR.localRotation = carryFore; wristR.localRotation = carryHand;
                return;
            }
            carryCached = false;
            bool have = carryTool != null && carryTool.gameObject.activeInHierarchy;
            // Whoever works, fights or guards places the tool then: only the arm fades out, and the tool is put back where the hand holds it.
            // (A blow or a wound only lets the carry go over its quarter of a second, the tool blending down with the arm: it was put into the hand's rest turn at once, the haft flipping 70 degrees.)
            if (have && (InWork || workLen > 0f || holding) && carryToolMoved) { carryTool.localPosition = carryRestPos; carryTool.localRotation = carryRestRot; carryToolMoved = false; }
            if (have && (InWork || workLen > 0f || holding)) have = false;
            bool want = have && ShoulderCarryOn && !carryBlocked && !mounted && !InWork && !Acting && workLen <= 0f && !holding && guardW <= 0.01f && speedNow <= CarryMaxSpeed && !(carryFalx && Time.time < carryFightUntil);
            float was = carryW;
            carryW = Mathf.MoveTowards(carryW, want ? 1f : 0f, Time.deltaTime * CarryBlend);
            if (carryW <= 0f)
            {
                if (was > 0f && have && carryToolMoved) { carryTool.localPosition = carryRestPos; carryTool.localRotation = carryRestRot; carryToolMoved = false; }
                return;
            }
            if (shoulderR == null)
            {
                shoulderR = Bone(HumanBodyBones.RightUpperArm); elbowR = Bone(HumanBodyBones.RightLowerArm); wristR = Bone(HumanBodyBones.RightHand);
                indexR = Bone(HumanBodyBones.RightIndexProximal); littleR = Bone(HumanBodyBones.RightLittleProximal);
            }
            if (shoulderR == null || elbowR == null || wristR == null) return;
            float s = ScaleY;
            var bodyRot = transform.rotation;
            Vector3 right = bodyRot * Vector3.right, up = bodyRot * Vector3.up, fwd = bodyRot * Vector3.forward;

            var parent = have ? carryTool.parent : null;

            // The arm: the wrist so that the middle of the fist is at the carry point, the elbow out and down.
            Vector3 toFist = FistMiddle(false) - wristR.position;
            Vector3 point = carryFalx ? transform.position + (right * FalxFist.x + up * FalxFist.y + fwd * FalxFist.z) * s : shoulderR.position + (right * CarryHand.x + up * CarryHand.y + fwd * CarryHand.z) * s;
            Vector3 pole = elbowR.position + (right * 0.5f - up * 0.6f + fwd * 0.1f) * s;
            SolveTwoBone(shoulderR, elbowR, wristR, point - toFist, pole, carryW);

            // The hand turned so that the haft lies across it within the grip's angle (the fingers stack along the haft).
            Vector3 shaft = carryFalx ? (right * FalxHaft.x + up * FalxHaft.y + fwd * FalxHaft.z).normalized : (right * CarryShaft.x + up * CarryShaft.y + fwd * CarryShaft.z).normalized;
            if (indexR != null && littleR != null)
            {
                if (!acrossKnown) { acrossLocal = Quaternion.Inverse(wristR.rotation) * (indexR.position - littleR.position).normalized; acrossKnown = true; }       // (the knuckles do not move in the hand)
                Vector3 across = wristR.rotation * acrossLocal;
                if (Vector3.Dot(across, shaft) < 0f) across = -across;
                float a = Vector3.Angle(across, shaft);
                if (a > CarryGripAngle)
                {
                    wristR.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(across, shaft), (a - CarryGripAngle) / a * carryW) * wristR.rotation;
                    if (carryFalx) SolveTwoBone(shoulderR, elbowR, wristR, wristR.position + (point - FistMiddle(false)), pole, carryW);          // (the turn of the hand moved the fist off the carry point: the arm takes it back)
                }
            }

            if (!have) return;                                                                       // (the arm's fade-out only)
            // The weapon's rest place in the hand as it is now (the arm has moved, the tool in the fist goes with it): taken after the arm, or on the way in and out the tool
            // stayed where the hand had been and the fist let go of it (25 cm off the haft a tenth of a second into the fade).
            Vector3 restPos = parent.TransformPoint(carryRestPos);
            Quaternion restRot = parent.rotation * carryRestRot;
            // The tool: the haft along that line (its y up, so the head's edge hangs down), the fist closed on it at `slide`.
            Quaternion rot = Quaternion.LookRotation(shaft, up);
            if (carryFalx)
            {
                Vector3 hook = Vector3.ProjectOnPlane(right * FalxHook.x + up * FalxHook.y + fwd * FalxHook.z, shaft);          // (the weapon's +x is the side the blade bends to: its y is then across both)
                if (hook.sqrMagnitude > 1e-6f) rot = Quaternion.LookRotation(shaft, Vector3.Cross(shaft, hook.normalized));
            }
            Quaternion pose = Quaternion.Slerp(restRot, rot, carryW);
            // On the way in and out the haft stays across the fist: the carry's turn is the body's and the rest's is the hand's, and while a blow's clip whips the hand in the quarter second the carry lets go,
            // the turn between the two stood the haft straight out of the fist for a frame (equippeoples, the falxman's attack: 86 degrees to the knuckles at carryW 0.67, 37 before and after; the ROG 2026-11-26).
            // The haft is turned back to within CarryReleaseAngle of the knuckles' line, the least turn that does it; the fist closes on it below as before. ANCIENT_CARRY_RELEASE=0: as it was.
            if (CarryReleaseOn && carryW < 1f && indexR != null && littleR != null && acrossKnown)
            {
                Vector3 across = wristR.rotation * acrossLocal, haft = pose * Vector3.forward;
                if (Vector3.Dot(across, haft) < 0f) across = -across;
                float a = Vector3.Angle(across, haft), most = CarryReleaseAngle;
                if (a > most) { pose = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(haft, across), (a - most) / a) * pose; CarryReleaseTurns++; }
            }
            Vector3 fist = FistMiddle(false);
            // The fist stays on the haft all the way: where it closes on the tool at rest (in the tool's own axes) goes over to where it closes for the carry as the turn does, so the
            // tool turns about the fist (the origin was moved straight from one place to the other while the haft turned, and the fist let go of it, up to 28 cm off, in between).
            Vector3 slideRest = Quaternion.Inverse(restRot) * (fist - restPos);
            Vector3 slideCarry = Vector3.Scale(new Vector3(0f, 0f, carrySlide), carryTool.lossyScale);
            carryTool.rotation = pose;
            carryTool.position = fist - pose * Vector3.Lerp(slideRest, slideCarry, carryW);
            carryToolMoved = true;
            if (carryW >= 1f && step > 1) { carryUp = shoulderR.localRotation; carryFore = elbowR.localRotation; carryHand = wristR.localRotation; carryCached = true; carryCachedFrame = frame; }
        }
    }
}
