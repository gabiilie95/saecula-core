using Ancient.Combat;
using Ancient.Core;

using Saecula.Core.Settings;
namespace Ancient.Rts
{
    // The held postures read their times by the body's one state (Combat/BodyPosture.cs; stage A5 step 2 of docs/plans/anim-pipeline-streamline.md): the shield's guard (HumanoidBody.Guard and the
    // board solver), the guard with a weapon alone (NoShieldBlock), the fists' guard (FistGuard), the shield's readiness (Readiness) and the legs' weapon stance (Gait) each ask here in place of using
    // their own flat time. One pair differs from the flat times today: a guard let go at rest comes down in 0.22 s. Cosmetic and local (the guard's rules are the controller's, not the arm's).
    //   ANCIENT_STATE_POSTURES=0: every posture moves at its flat time, as before.
    public partial class HumanoidBody
    {
        public static bool StatePosturesOn = Switches.Bool("ANCIENT_STATE_POSTURES", true, false);
        public static long StatePosturesUsed;          // times a looked-up time differed from the flat one (the tests count)

        // Seconds for a posture whose weight is `now` to move toward `goal`.
        float StatePosture(PostureKind kind, float now, float goal, float flat)
        {
            if (now == goal) return flat;
            float t = BodyPosture.Seconds(StatePosturesOn, kind, bodyState, goal > now, flat);
            if (t != flat) StatePosturesUsed++;
            return t;
        }

        // The legs' weapon stance: a share a second (a change of weapon blends over a fifth of a second; no pair has a rule yet).
        float StateLegRate() => ResponseTable.LegStanceRate;
    }
}
