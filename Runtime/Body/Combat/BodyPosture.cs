using UnityEngine;

namespace Ancient.Combat
{
    // The held postures of a body (the shield's guard, the guard with a weapon alone, the fists' guard, the shield's readiness, the legs' weapon stance) and how long each takes to come up and to go
    // down, looked up by the ONE state the body is in (Combat/BodyState.cs; docs/plans/anim-pipeline-streamline.md, stage A5 step 2). Each posture had its own flat time in its own file; they still
    // start from those (Combat/ResponseTable.cs), and one rule differs, for a reason:
    //   a guard LET GO by a man who then simply stands comes down unhurried (GuardRests): nothing asks the arm to snap back to his side, and the snap read as a pop.
    // A guard coming UP is never changed here (the control answers as it did), and a guard let go for a blow, a wound, work or because he moves off goes down at its flat time (the arm is wanted).
    // No engine in it: the pure-logic area `bodyposture` checks it.
    public enum PostureKind { Guard, Parry, Fists, Ready, Legs }

    public static class BodyPosture
    {
        public const int Count = 5;
        public const float GuardRests = 0.22f;          // seconds for a guard let go at rest to come down (the flat times are 0.12-0.14)

        /// <summary>Is the posture one of the three guards (the others have no rule of their own yet: they read the table so that there is one place to give them one).</summary>
        public static bool IsGuard(PostureKind k) => k == PostureKind.Guard || k == PostureKind.Parry || k == PostureKind.Fists;

        /// <summary>Seconds for the posture to come up (`rising`) or go down, with the body in `state`. `flat` is the time it had (returned with the switch off or where no rule applies).</summary>
        public static float Seconds(bool on, PostureKind kind, BodyStateId state, bool rising, float flat)
        {
            if (!on || rising) return flat;
            if (IsGuard(kind) && (state == BodyStateId.Stand || state == BodyStateId.Idle)) return Mathf.Max(flat, GuardRests);
            return flat;
        }
    }
}
