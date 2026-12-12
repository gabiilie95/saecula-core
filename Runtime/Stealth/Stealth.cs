using System;

namespace Ancient.Rts
{
    // The Spy's rules of being seen (owner note 62, docs/HERO_CLASSES.md): a detection meter 0..1 for each watcher and one overall (the worst of them), how fast it fills and drains, the three levels, and the town guard's
    // state machine (Patrol, Suspicious, Chase, Search). Plain C#: no engine types, so the numbers and the transitions can be run and tested outside Unity. The engine side (who the watchers are, what they can see, what
    // the guard is told to do, the HUD bar) is Rts/Stealth.World.cs; nothing here is saved or sent (the meter is transient state, single player only).

    public enum StealthLevel { Unseen, Suspicious, Alert }
    public enum GuardMood { Patrol, Suspicious, Chase, Search }
    public enum WatcherKind { Villager, Soldier, Guard }
    public enum Disguise { None, Plain, Perfect }          // None: seen for what he is; Plain: unarmed, in plain dress, at a walk; Perfect: the Infiltrate ability (a man of the town to everyone beyond arm's reach)
    public enum SpyPose { Stand, Walk, Run, Crouch }          // Crouch: the leader's crouch key (Ancient Empires' Rts/TraversalRules.cs): harder to see, a plain disguise holds as at a walk
    public enum StealthOrderKind { None, Look, Go, Chase }

    // Every number in one table, each with the one-line reason for it. They are first guesses for the owner to tune (docs/HERO_CLASSES.md has the abilities' own numbers).
    public static class StealthTable
    {
        // ---- what a watcher can see
        public const float GuardSight = 32f;            // a watchman's eye carries across a street and a gate yard
        public const float SoldierSight = 28f;          // a soldier at ease looks less keenly than one on watch
        public const float VillagerSight = 18f;         // people at their work glance up now and then
        public const float NearRange = 6f;              // inside this the whole fill applies; beyond it the fill falls in a straight line to nothing at the end of the watcher's sight
        public const float ConeHalfDeg = 75f;           // the cone ahead of a watcher is 150 degrees wide
        public const float BehindMult = 0.2f;           // out of the cone he is only a glimpse at the edge of the eye
        public const float HearRange = 3.5f;            // a step close to a man is heard whichever way he faces, so the cone does not count inside this

        // ---- how fast the meter fills (a second of being seen, walking, in daylight, within NearRange)
        public const float GuardFill = 0.30f;           // a guard has the full meter in about 3.3 s of a plain sight of an open man
        public const float SoldierFill = 0.30f;         // a soldier is as quick as a guard when he does look
        public const float VillagerFill = 0.15f;        // a villager is half as quick: he is busy
        public const float RunMult = 2.5f;              // a running man is a man with something to hide
        public const float StandMult = 0.5f;            // standing still draws the eye less than moving
        public const float RestrictedMult = 2.0f;       // a barracks, a guardhouse or a keep: nobody has any business there
        public const float DrawnMult = 1.6f;            // a drawn blade is noticed
        public const float NightMult = 0.55f;           // at full night (Climate.NightFactor 1) the fill is this share of the day's

        // ---- the disguise
        public const float PlainRange = 9f;             // in plain dress, unarmed, at a walk, he is a man of the town to anyone farther than this
        public const float PlainNearMult = 0.6f;        // closer than that a plain face is looked at twice, but not as hard as a stranger's
        public const float PerfectRange = 2.5f;         // the Infiltrate disguise holds to arm's reach
        public const float PerfectNearMult = 0.4f;      // and even there it only half-holds

        // ---- how fast it drains (a second not seen)
        public const float CalmDrain = 0.12f;           // a quiet watch forgets a shadow in about eight seconds
        public const float VillagerDrain = 0.20f;       // a villager forgets faster: he has work to do
        public const float ChaseDrain = 0.04f;          // a guard in the chase keeps the scent
        public const float SearchDrain = 0.06f;         // and loses it slowly when he searches

        // ---- the levels, and how a guard moves between them
        public const float SuspectAt = 0.25f;           // from here a guard turns to look
        public const float AlertAt = 0.70f;             // from here a guard gives chase and a soldier fights
        public const float CalmAt = 0.10f;              // a suspicious guard goes back to his round only below this
        public const float SuspiciousHold = 3f;         // and not before he has looked for this long
        public const float LookSeconds = 1.2f;          // he faces the place first, then walks to it
        public const float LoseSeconds = 2f;            // out of sight this long, the chase becomes a search
        public const float SearchMeter = 0.5f;          // and the meter drops to this (he has lost the man, he is not sure)
        public const float SearchSeconds = 14f;         // a search of the last place seen lasts this long
        public const float CatchRange = 1.8f;           // a spear's length: the chase ends here
        public const float ShowAt = 0.02f;              // the HUD bar shows while any watcher has more than this

        // ---- crouching (the leader's crouch key: Ancient Empires' Rts/TraversalRules.cs keeps these names as aliases of the numbers here)
        public const float CrouchFillMult = 0.4f;       // the spy's meter fills at this share of a walk's while he crouches (Stealth.Rate)
        public const float CrouchSightMult = 0.7f;      // and a watcher's sight reaches this share as far

        // ---- noise and shouts
        public const float SabotageNoise = 0.45f;       // spoiling a building is loud
        public const float SabotageNoiseRange = 40f;    // heard across a quarter
        public const float StrikeNoise = 0.30f;         // a blow struck
        public const float StrikeNoiseRange = 25f;
        public const float GateNoise = 0.10f;           // a latch lifted
        public const float GateNoiseRange = 15f;
        public const float WallMuffle = 0.5f;           // a noise behind a wall or a building is half as loud
        public const float ShoutRange = 45f;            // a villager who has seen a thief calls the guard from this far
        public const float ShoutCooldown = 8f;          // and does not shout every quarter second
        public const float ShoutPush = 0.40f;           // the guard who hears it is at least this suspicious, and looks where the villager was looking

        // ---- being caught
        public const float CaughtLockout = 25f;         // the abilities are out of reach for this long after he is taken
        public const float CaughtDisguiseLock = 40f;    // and he cannot pass for a man of the town again for this long
        public const float DriveOffDistance = 30f;      // the guards put him out of the town, this far away from where he was taken

        // ---- the engine's cadence and reach
        public const float TickEvery = 0.25f;           // the watchers are looked at four times a second, not every frame
        public const float ScanRadius = 64f;            // watchers within this of the spy are looked at (sight 32 and a shout of 45 from a villager 18 away)
        public const float OrderHold = 1.0f;            // a guard's order lapses this long after the last tick that gave it (the spy put down, the game paused)
        public const float RunSpeed = 6.5f;             // metres a second: the leader's walk is 5.2 (5 x 1.04); a sprint is 8
        public const float StandSpeed = 0.4f;           // below this he stands
        public const int MaxMarks = 16;                 // a Scout marks this many watchers at most (the nearest)
        public const int LosBudget = 12;                // at most this many wall tests a tick; the rest keep their last answer
    }

    // What one watcher can make of the spy at this moment: the engine fills it in from the world (distance, line of sight, which way the watcher faces), the spy's pose, dress and place, and the clock.
    public struct Sense
    {
        public float dist;                  // flat metres between them
        public float offAxisDeg;            // 0: the spy is dead ahead of the watcher, 180: directly behind him
        public float night;                 // 0 day .. 1 full night
        public bool inSight;                // nothing solid between them
        public bool drawn;                  // the spy has a weapon out
        public bool restricted;             // the spy is in a place of the rival's soldiers
        public SpyPose pose;
        public Disguise disguise;
    }

    // What a guard is told to do this tick.
    public struct StealthOrder
    {
        public StealthOrderKind kind;
        public float x, z;                  // Look: the place to face. Go: the place to walk to. Chase: the spy.
        public StealthOrder(StealthOrderKind kind, float x, float z) { this.kind = kind; this.x = x; this.z = z; }
    }

    public static class Stealth
    {
        // ------------------------------------------------------------ the rules of the meter

        public static float SightOf(WatcherKind k) => k == WatcherKind.Guard ? StealthTable.GuardSight : k == WatcherKind.Soldier ? StealthTable.SoldierSight : StealthTable.VillagerSight;
        public static float FillOf(WatcherKind k) => k == WatcherKind.Guard ? StealthTable.GuardFill : k == WatcherKind.Soldier ? StealthTable.SoldierFill : StealthTable.VillagerFill;

        // How much of the fill is left at this distance: all of it within NearRange, none at the end of the watcher's sight, a straight line between.
        public static float Falloff(float dist, float sight)
        {
            if (dist >= sight) return 0f;
            if (dist <= StealthTable.NearRange) return 1f;
            return (sight - dist) / (sight - StealthTable.NearRange);
        }

        // A plain disguise does not survive a run, a drawn weapon or a restricted place; the Infiltrate one only a blow (the engine ends it then).
        public static Disguise Effective(Disguise d, SpyPose pose, bool drawn, bool restricted)
        {
            if (d == Disguise.Plain && (pose == SpyPose.Run || drawn || restricted)) return Disguise.None;
            return d;
        }

        // The disguise's share of the fill at this distance: 1 for none, 0 beyond its range ("they ignore him").
        public static float DisguiseMult(Disguise d, float dist)
        {
            switch (d)
            {
                case Disguise.Plain: return dist > StealthTable.PlainRange ? 0f : StealthTable.PlainNearMult;
                case Disguise.Perfect: return dist > StealthTable.PerfectRange ? 0f : StealthTable.PerfectNearMult;
                default: return 1f;
            }
        }

        // The meter's rise in a second of being seen like this. 0 means he is not seen at all (out of sight or out of range, or passed over as a man of the town).
        public static float Rate(WatcherKind k, in Sense s)
        {
            if (!s.inSight) return 0f;
            float f = Falloff(s.dist, SightOf(k) * (s.pose == SpyPose.Crouch ? StealthTable.CrouchSightMult : 1f));
            if (f <= 0f) return 0f;
            float dm = DisguiseMult(Effective(s.disguise, s.pose, s.drawn, s.restricted), s.dist);
            if (dm <= 0f) return 0f;
            float cone = s.offAxisDeg <= StealthTable.ConeHalfDeg || s.dist <= StealthTable.HearRange ? 1f : StealthTable.BehindMult;
            float pose = s.pose == SpyPose.Run ? StealthTable.RunMult : s.pose == SpyPose.Stand ? StealthTable.StandMult : s.pose == SpyPose.Crouch ? StealthTable.CrouchFillMult : 1f;
            float place = s.restricted ? StealthTable.RestrictedMult : 1f;
            float arms = s.drawn ? StealthTable.DrawnMult : 1f;
            float light = 1f - (1f - StealthTable.NightMult) * Clamp01(s.night);
            return FillOf(k) * f * dm * cone * pose * place * arms * light;
        }

        // The meter's fall in a second of not being seen.
        public static float Drain(WatcherKind k, GuardMood mood)
        {
            if (k != WatcherKind.Guard) return k == WatcherKind.Villager ? StealthTable.VillagerDrain : StealthTable.CalmDrain;
            return mood == GuardMood.Chase ? StealthTable.ChaseDrain : mood == GuardMood.Search ? StealthTable.SearchDrain : StealthTable.CalmDrain;
        }

        // One step of dt seconds: up by the rate while he is seen, otherwise down by the drain. Always 0..1.
        public static float Advance(float meter, float dt, float rate, float drain)
        {
            meter = rate > 0f ? meter + rate * dt : meter - drain * dt;
            return Clamp01(meter);
        }

        public static StealthLevel Level(float meter) => meter >= StealthTable.AlertAt ? StealthLevel.Alert : meter >= StealthTable.SuspectAt ? StealthLevel.Suspicious : StealthLevel.Unseen;

        // The overall meter is the worst watcher's.
        public static float Worst(float[] meters, int count)
        {
            float w = 0f;
            for (int i = 0; i < count && i < meters.Length; i++) if (meters[i] > w) w = meters[i];
            return w;
        }

        public static bool Shown(float overall) => overall > StealthTable.ShowAt;

        // How much a noise adds to one watcher: its loudness, falling in a straight line to nothing at its range, and half as much behind a wall.
        public static float Noise(float dist, float loudness, float range, bool inSight)
        {
            if (range <= 0f || dist >= range) return 0f;
            float v = loudness * (1f - dist / range);
            return inSight ? v : v * StealthTable.WallMuffle;
        }

        // Plain dress: no shield, no metal on the body, no metal on the head (a cap is not metal). The engine reads the worn pieces and asks.
        public static bool PlainDress(bool shield, bool metalArmour, bool metalHelm) => !shield && !metalArmour && !metalHelm;

        // ------------------------------------------------------------ geometry (flat, x and z)

        public static float Dist(float ax, float az, float bx, float bz) { float dx = bx - ax, dz = bz - az; return (float)Math.Sqrt(dx * dx + dz * dz); }

        // The angle in degrees between the way a watcher faces (fx, fz) and the way to the spy (tx, tz): 0 ahead, 180 behind.
        public static float OffAxis(float fx, float fz, float tx, float tz)
        {
            float fl = (float)Math.Sqrt(fx * fx + fz * fz), tl = (float)Math.Sqrt(tx * tx + tz * tz);
            if (fl < 1e-4f || tl < 1e-4f) return 0f;
            float c = (fx * tx + fz * tz) / (fl * tl);
            return (float)(Math.Acos(Math.Max(-1.0, Math.Min(1.0, c))) * 180.0 / Math.PI);
        }

        // A point in local terms of a rectangle centred at (cx, cz), turned `yawDeg` as Structure.Yaw is (its local x axis runs along (cos, -sin)).
        static void Local(float px, float pz, float cx, float cz, float yawDeg, out float lx, out float lz)
        {
            double a = yawDeg * Math.PI / 180.0, c = Math.Cos(a), s = Math.Sin(a);
            float dx = px - cx, dz = pz - cz;
            lx = (float)(dx * c - dz * s);
            lz = (float)(dx * s + dz * c);
        }

        public static bool PointInRect(float px, float pz, float cx, float cz, float halfX, float halfZ, float yawDeg)
        {
            Local(px, pz, cx, cz, yawDeg, out float lx, out float lz);
            return Math.Abs(lx) <= halfX && Math.Abs(lz) <= halfZ;
        }

        // Does the straight line from a to b pass through the rectangle? A line with an end inside it (a watcher at his own door, the spy in a doorway) is not blocked by it.
        public static bool SegmentHitsRect(float ax, float az, float bx, float bz, float cx, float cz, float halfX, float halfZ, float yawDeg)
        {
            Local(ax, az, cx, cz, yawDeg, out float x0, out float z0);
            Local(bx, bz, cx, cz, yawDeg, out float x1, out float z1);
            if ((Math.Abs(x0) <= halfX && Math.Abs(z0) <= halfZ) || (Math.Abs(x1) <= halfX && Math.Abs(z1) <= halfZ)) return false;
            float t0 = 0f, t1 = 1f, dx = x1 - x0, dz = z1 - z0;
            return Clip(-dx, x0 + halfX, ref t0, ref t1) && Clip(dx, halfX - x0, ref t0, ref t1) && Clip(-dz, z0 + halfZ, ref t0, ref t1) && Clip(dz, halfZ - z0, ref t0, ref t1);
        }

        static bool Clip(float p, float q, ref float t0, ref float t1)          // (Liang-Barsky: one slab of the box)
        {
            if (Math.Abs(p) < 1e-6f) return q >= 0f;
            float r = q / p;
            if (p < 0f) { if (r > t1) return false; if (r > t0) t0 = r; }
            else { if (r < t0) return false; if (r < t1) t1 = r; }
            return true;
        }

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    // One watcher's memory of the spy: the meter, and for a guard the state machine Patrol -> Suspicious -> Chase -> Search -> Patrol. The engine calls Step a few times a second with what the watcher can make of the spy and
    // carries out the order it returns. One transition at most per step, so a script of inputs gives exactly the same moods every time.
    public sealed class WatcherBrain
    {
        public readonly WatcherKind kind;
        public float fillMult = 1f;                 // the spy's Stealth skill: his meter fills this much (RoleSkills.StealthFillMult)
        public float meter;                         // 0..1
        public GuardMood mood;                      // a guard's; the others stay on Patrol
        public float moodFor;                       // seconds in this mood
        public float unseenFor;                     // seconds since the spy was last seen
        public bool hasSpot;                        // he knows a place to look
        public float spotX, spotZ;                  // the place the spy was last seen (or a noise, or a shout, came from)
        public float shoutedAt = -1000f;
        public bool seen, shout, caught;            // this step: the spy was seen; a villager called the guard; a guard has taken the spy
        public float lastRate;
        public bool lastInSight = true;             // the engine's cache of the last wall test (when its budget for a tick is spent)
        public bool touched;                        // the engine's mark for the tick
        public StealthOrder order;

        public WatcherBrain(WatcherKind kind) { this.kind = kind; }

        public StealthLevel Level => Stealth.Level(meter);
        public bool Idle => meter <= 0f && mood == GuardMood.Patrol;

        // A noise he heard: the meter up by `amount`, and a place to go and look at.
        public void Hear(float x, float z, float amount)
        {
            if (amount <= 0f) return;
            meter = Math.Min(1f, meter + amount);
            hasSpot = true; spotX = x; spotZ = z;
        }

        // A shout from a villager who saw the thief: at least ShoutPush suspicious, and the place to look at.
        public void Raise(float x, float z, float least)
        {
            if (meter < least) meter = Math.Min(1f, least);
            hasSpot = true; spotX = x; spotZ = z;
        }

        // The spy was taken and driven off: whoever was after him searches the place and no more.
        public void Release()
        {
            if (kind != WatcherKind.Guard) return;
            if (mood == GuardMood.Chase || mood == GuardMood.Suspicious) { mood = GuardMood.Search; moodFor = 0f; }
            meter = Math.Min(meter, StealthTable.SearchMeter);
        }

        void Enter(GuardMood m) { mood = m; moodFor = 0f; }

        // One step of dt seconds at game time `now`. `s` is what this watcher can make of the spy (the spy at sx, sz; the watcher at wx, wz). Returns what a guard does next (None for the rest).
        public StealthOrder Step(float dt, float now, in Sense s, float sx, float sz, float wx, float wz)
        {
            shout = caught = false;
            float rate = Stealth.Rate(kind, s) * fillMult;
            lastRate = rate;
            seen = rate > 0f;
            meter = Stealth.Advance(meter, dt, rate, Stealth.Drain(kind, mood));
            if (seen) { unseenFor = 0f; hasSpot = true; spotX = sx; spotZ = sz; } else unseenFor += dt;
            moodFor += dt;

            if (kind != WatcherKind.Guard)
            {
                if (kind == WatcherKind.Villager && meter >= StealthTable.AlertAt && now - shoutedAt >= StealthTable.ShoutCooldown) { shoutedAt = now; shout = true; }
                return order = default;
            }

            switch (mood)
            {
                case GuardMood.Patrol:
                    if (meter >= StealthTable.SuspectAt) Enter(GuardMood.Suspicious);
                    break;
                case GuardMood.Suspicious:
                    if (meter >= StealthTable.AlertAt) Enter(GuardMood.Chase);
                    else if (meter < StealthTable.CalmAt && moodFor >= StealthTable.SuspiciousHold) Enter(GuardMood.Patrol);
                    break;
                case GuardMood.Chase:
                    if (seen && Stealth.Dist(wx, wz, sx, sz) <= StealthTable.CatchRange) { caught = true; Enter(GuardMood.Search); meter = Math.Min(meter, StealthTable.SearchMeter); }
                    else if (unseenFor >= StealthTable.LoseSeconds) { Enter(GuardMood.Search); meter = Math.Min(meter, StealthTable.SearchMeter); }
                    break;
                case GuardMood.Search:
                    if (seen && meter >= StealthTable.AlertAt) Enter(GuardMood.Chase);
                    else if (moodFor >= StealthTable.SearchSeconds) Enter(GuardMood.Patrol);
                    break;
            }

            switch (mood)
            {
                case GuardMood.Suspicious:
                    order = !hasSpot ? default : moodFor < StealthTable.LookSeconds ? new StealthOrder(StealthOrderKind.Look, spotX, spotZ) : new StealthOrder(StealthOrderKind.Go, spotX, spotZ);
                    break;
                case GuardMood.Chase:
                    order = seen ? new StealthOrder(StealthOrderKind.Chase, sx, sz) : hasSpot ? new StealthOrder(StealthOrderKind.Chase, spotX, spotZ) : default;
                    break;
                case GuardMood.Search:
                    order = hasSpot ? new StealthOrder(StealthOrderKind.Go, spotX, spotZ) : default;
                    break;
                default:
                    order = default;
                    break;
            }
            return order;
        }
    }
}
