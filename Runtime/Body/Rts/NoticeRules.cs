using UnityEngine;

namespace Ancient.Rts
{
    // The rules of "the town notices you" (the audit's stage P4, findings T1, T5 and B2; docs/plans/town-notices-leader.md), with no engine in them: who notices the leader on foot, for how long, how far a head
    // may turn, how the turn is shared between the chest, the neck and the head, when a civilian is wary of him and how far he leans away, and who looks toward a blow that lands. The body's part is
    // Rts/HumanoidBody.Notice.cs; the checks are Dev/NoticePureChecks.cs (the pure-logic area `notice` and the editor section `noticeleader`).
    // Every number that differs from one person to the next comes from the body's seed (the unit's number) and a count, never from the random stream, so two machines that share the number agree.
    public static class NoticeRules
    {
        // ---- the look
        public const float LookRange = 4.5f;                    // metres (on the ground) within which the leader is noticed
        public const float LookNearest = 0.35f;                 // nearer than this the bearing means nothing (he stands in him)
        public const float LookCone = 100f;                     // degrees either side of the body's facing: farther round than this a head cannot follow
        public const float LookHeight = 3f;                     // metres up or down: a leader on a wall above is not looked at
        public const float YawMax = 55f, PitchMax = 15f;        // the most the head line turns, degrees
        public const float NeckShare = 0.4f, HeadShare = 0.6f;  // of the turn the chest does not take (the idle life's glance: 40% and 60%)
        public const float ChestFrom = 30f, ChestGain = 0.3f, ChestMax = 8f;      // past ChestFrom degrees the chest takes ChestGain of the rest, at most ChestMax
        public const float EaseIn = 0.35f, EaseOut = 0.6f;      // seconds for the weight to come in and to go out
        public const float Share = 0.6f;                        // of the people notice a leader who only walks by
        public const float RunPace = 3.5f, RunRange = 3f;       // m/s and metres: everybody notices one who runs past this near
        public const float HoldMin = 1.5f, HoldMax = 4f;        // seconds a look is held
        public const float PauseMin = 3f, PauseMax = 7f;        // seconds he then looks elsewhere (so a crowd does not stare)
        public const float SlewRate = 9f, SlewMost = 240f;      // the look's own angle follows its mark: 1/s, and at most degrees a second
        public const float ThinkEvery = 0.2f;                   // seconds between a body's decisions (the angles are every frame while the weight is up)

        // ---- wary
        public const float WaryPace = 4.5f, WaryRunRange = 3f, WaryDrawnRange = 2.5f;      // a run at him from this near, a drawn weapon this near
        public const float WaryClosing = 0.5f;                  // the share of the leader's pace that must be toward him ("coming at him", within 60 degrees)
        public const float WaryLeanMax = 5f, WaryLeanMin = 2.5f;                      // degrees the trunk leans away, at arm's length and at the edge of the range
        public const float WaryIn = 0.25f, WaryOut = 0.6f;      // seconds

        // ---- the look toward a blow
        public const float DangerRange = 9f, DangerNearest = 0.7f, DangerCone = 130f;
        public const float DangerMin = 1f, DangerMax = 2.5f;    // seconds

        // A number from 0 to 1 that is this seed's own for this purpose (the hash of HumanoidBody.LifeUnit).
        public static float Unit(uint seed, int salt)
        {
            uint h = (seed == 0 ? 0x9E3779B9u : seed) * 2654435761u + (uint)salt * 40503u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }

        // The leader cannot be ignored: he runs past close by, or his weapon is out.
        public static bool Forced(float dist, float pace, bool drawn) => drawn || (pace >= RunPace && dist <= RunRange);

        // Does this person notice him at this chance (`count`: the chances so far)? `share`: the share who notice a walker (Share; the tests set 1).
        public static bool Notices(uint seed, int count, float dist, float pace, bool drawn, float share)
        {
            if (dist > LookRange || dist < LookNearest) return false;
            return Forced(dist, pace, drawn) || Unit(seed, 300 + count) < share;
        }

        public static bool InCone(float bearing, float cone) => Mathf.Abs(bearing) <= cone;

        public static float HoldSeconds(uint seed, int count) => HoldMin + (HoldMax - HoldMin) * Unit(seed, 330 + count);
        public static float PauseSeconds(uint seed, int count) => PauseMin + (PauseMax - PauseMin) * Unit(seed, 360 + count);
        public static float DangerSeconds(uint seed, int clash) => DangerMin + (DangerMax - DangerMin) * Unit(seed, 390 + clash);

        public static float YawTarget(float bearing) => Mathf.Clamp(bearing, -YawMax, YawMax);
        public static float PitchTarget(float elevation) => Mathf.Clamp(elevation, -PitchMax, PitchMax);

        // The angle up to a mark `rise` metres above the eyes and `flat` metres away, degrees (positive: up).
        public static float Elevation(float rise, float flat) => Mathf.Atan2(rise, Mathf.Max(flat, 0.05f)) * Mathf.Rad2Deg;

        // The turn shared out: a few degrees of chest for a large angle, the rest 40% to the neck and 60% to the head. The three add up to `yaw`.
        public static void Split(float yaw, out float chest, out float neck, out float head)
        {
            float over = Mathf.Abs(yaw) - ChestFrom;
            chest = over > 0f ? Mathf.Sign(yaw) * Mathf.Min(over * ChestGain, ChestMax) : 0f;
            float rest = yaw - chest;
            neck = rest * NeckShare; head = rest * HeadShare;
        }

        // The weight a frame later: in over EaseIn, out over EaseOut.
        public static float Ease(float w, bool want, float dt) => Mathf.MoveTowards(w, want ? 1f : 0f, dt / (want ? EaseIn : EaseOut));
        public static float WaryEase(float w, bool want, float dt) => Mathf.MoveTowards(w, want ? 1f : 0f, dt / (want ? WaryIn : WaryOut));

        // The look's own angle a frame later: toward its mark, quickly and never faster than SlewMost.
        public static float Slew(float now, float mark, float dt)
        {
            float step = (mark - now) * (1f - Mathf.Exp(-SlewRate * Mathf.Max(dt, 0f)));
            float most = SlewMost * Mathf.Max(dt, 0f);
            return now + Mathf.Clamp(step, -most, most);
        }

        // What the notice adds to the head's yaw on top of what the idle life already turned it (`lifeYaw`, its drift, glance and own look): at full weight the total is the mark, and the notice never
        // takes the total past the cap.
        public static float Added(float lifeYaw, float mark, float w)
        {
            mark = Mathf.Clamp(mark, -YawMax, YawMax);
            return (mark - lifeYaw) * Mathf.Clamp01(w);
        }

        // An idle civilian is wary: the leader comes at him at a run (`closing`: m/s of the leader's pace that is toward him), or stands close with a drawn weapon.
        public static bool Wary(float dist, float pace, float closing, bool drawn)
        {
            if (dist < LookNearest) return false;
            if (drawn && dist <= WaryDrawnRange) return true;
            return pace >= WaryPace && dist <= WaryRunRange && closing >= pace * WaryClosing;
        }

        // Degrees the trunk leans away at this distance: the most at a metre and nearer, less at the edge of the range; never over WaryLeanMax.
        public static float WaryLean(float dist)
        {
            float k = Mathf.InverseLerp(WaryRunRange, 1f, dist);
            return Mathf.Min(WaryLeanMax, Mathf.Lerp(WaryLeanMin, WaryLeanMax, k));
        }

        // A civilian this far from a blow that landed `age` seconds ago looks toward it.
        public static bool DangerLooks(uint seed, int clash, float dist, float age)
        {
            if (clash == 0 || age < 0f || dist > DangerRange || dist < DangerNearest) return false;
            return age < DangerSeconds(seed, clash);
        }
    }
}
