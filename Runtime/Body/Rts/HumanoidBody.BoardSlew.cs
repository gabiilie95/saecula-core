using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The board comes to the guard at a pace the arm can follow (docs/plans/leader-legs-findings.md, the arm faults; the shield solve is HumanoidBody.Solvers.Board). The guard's place is kept in the
    // root's frame. Out of a chain of blows the body is still a lunge ahead of its root (the pelvis 0.4 m forward, the board at the limit of the elbow 0.3 m BEHIND the shoulder) and comes back as the
    // blow's take fades, half a metre in five or six frames, while the guard rises in the same frames: the board passes the shoulder from behind to 0.25 m before it in five frames and the forearm
    // turns over, 104 to 106 degrees in one frame and 63 the next (measured: the audit's guard_then_chain f153, BOARDTRACE f805 to f810: the elbow 111, 87, 70 degrees).
    // While the guard is on its way up, the board's place against the SHOULDER (in the root's turn) may change by no more than BoardSlewSpeed a second; it goes on until the board has caught up with
    // where the state has it. The leader only, and only that passage: a blow, the carry, the stow, a bash and a guard that is up are as they were. ANCIENT_BOARD_SLEW=0: the old path.
    public partial class HumanoidBody
    {
        public static bool BoardSlewOn = Switches.Bool("ANCIENT_BOARD_SLEW", true, false);
        public static float BoardSlewSpeed = 2.6f;             // m/s at body scale 1, the board against the shoulder
        public static long BoardSlewFrames;                    // frames the board was held back (what was done)
        public float BoardSlewLag { get; private set; }        // how far the board is behind its state now (m; 0 when it is not held back)
        public float BoardSlewStep { get; private set; }       // how far it moved against the shoulder this frame while held back (m)

        Vector3 bsRel; int bsFrame = -10; bool bsHeld;

        // From the shield solve, once the state's place is known. Returns the place to solve for.
        Vector3 BoardSlew(Vector3 middle, Transform upper, float scale, float bashFree)
        {
            Quaternion inv = Quaternion.Inverse(transform.rotation);
            Vector3 rel = inv * (middle - upper.position);
            bool fresh = bsFrame == Time.frameCount - 1;
            bsFrame = Time.frameCount;
            bool rising = guardGoal > guardW + 0.001f;
            bool on = BoardSlewOn && legsFollow && fresh && !mounted && bashFree <= 0f && shieldBackW <= 0.001f && !shieldDropped && (rising || bsHeld);
            if (!on) { bsRel = rel; bsHeld = false; BoardSlewLag = 0f; BoardSlewStep = 0f; return middle; }
            Vector3 was = bsRel;
            bsRel = Vector3.MoveTowards(bsRel, rel, BoardSlewSpeed * scale * Time.deltaTime);
            BoardSlewStep = (bsRel - was).magnitude;
            BoardSlewLag = (rel - bsRel).magnitude;
            bsHeld = BoardSlewLag > 0.005f * scale;
            if (bsHeld) BoardSlewFrames++;
            return upper.position + transform.rotation * bsRel;
        }
    }
}
