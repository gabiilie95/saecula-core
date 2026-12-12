using Ancient.Combat;
using UnityEngine;

namespace Saecula.Core.Controls
{
    // The hill under a man on foot (moved from Ancient Empires' CommanderController.Slope into Saecula Core 0.23.0, the same sums in the same order; ANCIENT_FOOT_STEPS). The grade is what his body has
    // climbed over what it has walked, over the last half second or so (a stair's jumps are smoothed into its mean grade, a landing and a fall are left out), in degrees, positive uphill. The body takes it
    // for the lean and the stride (HumanoidBody.footSlope); the pace takes it (FootSteps.PaceMult: a tenth slower over 15 degrees uphill).
    public struct SlopeMeter
    {
        float rise, run, y;
        Vector3 pos;
        public float Deg;

        public static SlopeMeter Fresh => new SlopeMeter { y = float.NaN };

        public void Reset() { Deg = 0f; rise = run = 0f; y = float.NaN; }

        // One frame at `p`. `onFoot`: grounded and walking (not climbing, not on a ladder, not dead, not rising). `seconds`: how long the hill is remembered.
        public void Tick(Vector3 p, bool onFoot, float dt, float seconds)
        {
            if (!float.IsNaN(y) && onFoot)
            {
                float dx = p.x - pos.x, dz = p.z - pos.z, r = Mathf.Sqrt(dx * dx + dz * dz), up = p.y - y;
                if (r < 0.5f && Mathf.Abs(up) < 0.6f) { rise += up; run += r; }          // (a teleport or a drop is not a hill)
            }
            y = p.y; pos = p;
            float decay = Mathf.Exp(-dt / seconds);
            rise *= decay; run *= decay;
            float deg = FootSteps.Degrees(rise, run) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.25f, run));          // (standing, the hill fades out)
            Deg = Mathf.Clamp(deg, -60f, 60f);
        }

        public float Pace => FootSteps.On ? FootSteps.PaceMult(Deg) : 1f;
    }
}
