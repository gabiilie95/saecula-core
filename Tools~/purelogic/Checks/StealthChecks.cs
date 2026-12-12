using Ancient.Rts;
using UnityEngine;

namespace Saecula.PureChecks
{
    // Runtime/Stealth: the Spy's rules of being seen (Ancient.Rts.Stealth, StealthTable, WatcherBrain), the distraction numbers and the eye helper. The rate, meter, noise and geometry sums and the guard's moods are the
    // checks Ancient Empires ran on them before the move (Dev/StealthChecks.cs there still runs them, against this package's file).
    static class StealthChecks
    {
        static void Check(bool ok, string what) => Saecula.PureChecks.Check.That(ok, what);
        static bool StClose(float a, float b, float e = 1e-4f) => Mathf.Abs(a - b) <= e;
        static Sense StBase(float dist) => new Sense { dist = dist, inSight = true, offAxisDeg = 0f, night = 0f, pose = SpyPose.Walk, disguise = Disguise.None };

        [Area("stealth")]
        static void Rules()
        {
            // ---- rates
            var s = StBase(6f);
            Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.30f), "guard near walk");
            s = StBase(19f); Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.15f), "guard halfway");
            s = StBase(32f); Check(Stealth.Rate(WatcherKind.Guard, s) == 0f, "guard at sight end");
            s = StBase(40f); Check(Stealth.Rate(WatcherKind.Guard, s) == 0f, "guard beyond");
            s = StBase(6f); s.pose = SpyPose.Run; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.75f), "run x2.5");
            s = StBase(6f); s.pose = SpyPose.Stand; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.15f), "stand x0.5");
            s = StBase(6f); s.restricted = true; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.60f), "restricted x2");
            s = StBase(6f); s.drawn = true; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.48f), "drawn x1.6");
            s = StBase(6f); s.drawn = true; s.restricted = true; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.96f), "drawn and restricted");
            s = StBase(6f); s.night = 1f; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.165f), "full night x0.55");
            s = StBase(6f); s.night = 0.5f; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.30f * 0.775f), "half night");
            s = StBase(6f); s.offAxisDeg = 90f; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.06f), "behind x0.2");
            s = StBase(3f); s.offAxisDeg = 90f; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.30f), "heard close behind");
            s = StBase(6f); s.offAxisDeg = 75f; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.30f), "cone edge in");
            s = StBase(6f); s.inSight = false; Check(Stealth.Rate(WatcherKind.Guard, s) == 0f, "no sight no fill");
            s = StBase(6f); Check(StClose(Stealth.Rate(WatcherKind.Villager, s), 0.15f), "villager near");
            s = StBase(12f); Check(StClose(Stealth.Rate(WatcherKind.Villager, s), 0.075f), "villager halfway");
            s = StBase(18f); Check(Stealth.Rate(WatcherKind.Villager, s) == 0f, "villager sight end");
            s = StBase(6f); Check(StClose(Stealth.Rate(WatcherKind.Soldier, s), 0.30f), "soldier near");
            s = StBase(28f); Check(Stealth.Rate(WatcherKind.Soldier, s) == 0f, "soldier sight end");
            // disguise
            s = StBase(8f); s.disguise = Disguise.Plain; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.3f * (24f / 26f) * 0.6f), "plain near 8 m");
            s = StBase(10f); s.disguise = Disguise.Plain; Check(Stealth.Rate(WatcherKind.Guard, s) == 0f, "plain beyond 9 m ignored");
            s = StBase(9f); s.disguise = Disguise.Plain; Check(Stealth.Rate(WatcherKind.Guard, s) > 0f, "plain at 9 m still looked at");
            s = StBase(10f); s.disguise = Disguise.Plain; s.pose = SpyPose.Run; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.3f * (22f / 26f) * 2.5f), "plain broken by a run");
            s = StBase(10f); s.disguise = Disguise.Plain; s.drawn = true; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.3f * (22f / 26f) * 1.6f), "plain broken by a drawn weapon");
            s = StBase(10f); s.disguise = Disguise.Plain; s.restricted = true; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.3f * (22f / 26f) * 2f), "plain broken by a restricted place");
            s = StBase(10f); s.disguise = Disguise.Plain; s.pose = SpyPose.Stand; Check(Stealth.Rate(WatcherKind.Guard, s) == 0f, "plain standing still stays plain");
            s = StBase(2f); s.disguise = Disguise.Perfect; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.12f), "perfect at arm's reach");
            s = StBase(3f); s.disguise = Disguise.Perfect; Check(Stealth.Rate(WatcherKind.Guard, s) == 0f, "perfect beyond 2.5 m ignored");
            s = StBase(2f); s.disguise = Disguise.Perfect; s.drawn = true; s.pose = SpyPose.Run; Check(StClose(Stealth.Rate(WatcherKind.Guard, s), 0.12f * 1.6f * 2.5f), "perfect is not broken by a run or a blade");
            Check(Stealth.Effective(Disguise.Perfect, SpyPose.Run, true, true) == Disguise.Perfect && Stealth.Effective(Disguise.Plain, SpyPose.Walk, false, false) == Disguise.Plain && Stealth.Effective(Disguise.None, SpyPose.Walk, false, false) == Disguise.None, "effective disguise");
            // monotone in distance, never negative, for many poses
            bool mono = true, nonneg = true;
            foreach (WatcherKind k in new[] { WatcherKind.Villager, WatcherKind.Soldier, WatcherKind.Guard })
                foreach (Disguise d in new[] { Disguise.None, Disguise.Plain, Disguise.Perfect })
                    foreach (SpyPose p in new[] { SpyPose.Stand, SpyPose.Walk, SpyPose.Run })
                    {
                        float last = float.MaxValue;
                        for (float dist = 0f; dist <= 60f; dist += 0.5f)
                        {
                            var q = StBase(dist); q.disguise = d; q.pose = p;
                            float r = Stealth.Rate(k, q);
                            if (r < 0f) nonneg = false;
                            if (r > last + 1e-6f) mono = false;
                            last = r;
                        }
                    }
            Check(mono && nonneg, "rate never rises with distance and is never negative");

            // ---- advance, levels, worst, shown
            Check(StClose(Stealth.Advance(0f, 0.25f, 0.3f, 0.12f), 0.075f) && StClose(Stealth.Advance(0.5f, 1f, 0f, 0.12f), 0.38f) && Stealth.Advance(0.99f, 1f, 5f, 0f) == 1f && Stealth.Advance(0.05f, 1f, 0f, 0.5f) == 0f, "advance fills, drains, clamps");
            Check(Stealth.Level(0.24f) == StealthLevel.Unseen && Stealth.Level(0.25f) == StealthLevel.Suspicious && Stealth.Level(0.6999f) == StealthLevel.Suspicious && Stealth.Level(0.70f) == StealthLevel.Alert && Stealth.Level(1f) == StealthLevel.Alert && Stealth.Level(0f) == StealthLevel.Unseen, "levels");
            Check(StClose(Stealth.Worst(new[] { 0.1f, 0.6f, 0.3f }, 3), 0.6f) && StClose(Stealth.Worst(new[] { 0.1f, 0.6f, 0.3f }, 1), 0.1f) && Stealth.Worst(new float[0], 0) == 0f, "worst of the meters");
            Check(!Stealth.Shown(0.02f) && Stealth.Shown(0.021f) && !Stealth.Shown(0f), "shown above 0.02");
            Check(Stealth.Drain(WatcherKind.Villager, GuardMood.Patrol) == 0.20f && Stealth.Drain(WatcherKind.Guard, GuardMood.Patrol) == 0.12f && Stealth.Drain(WatcherKind.Guard, GuardMood.Suspicious) == 0.12f && Stealth.Drain(WatcherKind.Guard, GuardMood.Chase) == 0.04f && Stealth.Drain(WatcherKind.Guard, GuardMood.Search) == 0.06f && Stealth.Drain(WatcherKind.Soldier, GuardMood.Chase) == 0.12f, "drain rates");
            // noise
            Check(StClose(Stealth.Noise(8f, 0.45f, 40f, true), 0.36f) && StClose(Stealth.Noise(8f, 0.45f, 40f, false), 0.18f) && Stealth.Noise(40f, 0.45f, 40f, true) == 0f && Stealth.Noise(0f, 0.45f, 40f, true) == 0.45f && Stealth.Noise(1f, 1f, 0f, true) == 0f, "noise falls with distance and is muffled by a wall");
            Check(Stealth.PlainDress(false, false, false) && !Stealth.PlainDress(true, false, false) && !Stealth.PlainDress(false, true, false) && !Stealth.PlainDress(false, false, true), "plain dress");
            // geometry
            Check(Stealth.SegmentHitsRect(-5, 0, 5, 0, 0, 0, 2, 1, 0), "segment through a rect");
            Check(!Stealth.SegmentHitsRect(-5, 3, 5, 3, 0, 0, 2, 1, 0), "segment past a rect");
            Check(!Stealth.SegmentHitsRect(0, 0, 5, 0, 0, 0, 2, 1, 0), "an end inside is not blocked");
            Check(!Stealth.SegmentHitsRect(-5, 0, -3, 0, 0, 0, 2, 1, 0), "segment short of the rect");
            Check(Stealth.SegmentHitsRect(-5, 1.5f, 5, 1.5f, 0, 0, 2, 1, 90) && !Stealth.SegmentHitsRect(-5, 2.5f, 5, 2.5f, 0, 0, 2, 1, 90), "the rect turned 90 degrees: long side along z");
        
            Check(!Stealth.SegmentHitsRect(1.5f, -5, 1.5f, 5, 0, 0, 2, 1, 90) && Stealth.SegmentHitsRect(0.5f, -5, 0.5f, 5, 0, 0, 2, 1, 90), "the turned rect: along z at x 1.5 misses, at 0.5 hits");
        
            Check(Stealth.PointInRect(1.9f, 0.9f, 0, 0, 2, 1, 0) && !Stealth.PointInRect(1.9f, 1.1f, 0, 0, 2, 1, 0), "point in rect");
            Check(StClose(Stealth.OffAxis(0, 1, 1, 0), 90f, 0.01f) && StClose(Stealth.OffAxis(0, 1, 0, -3), 180f, 0.01f) && StClose(Stealth.OffAxis(0, 1, 0, 5), 0f, 0.01f) && Stealth.OffAxis(0, 0, 1, 1) == 0f && StClose(Stealth.OffAxis(1, 1, 1, 0), 45f, 0.01f), "off-axis angle");
            Check(StClose(Stealth.Dist(0, 0, 3, 4), 5f), "dist");

            // ---- the guard state machine, scripted
            var g = new WatcherBrain(WatcherKind.Guard);
            float now = 0f; const float dt = 0.25f;
            var seen = StBase(6f);
            var gone = StBase(6f); gone.inSight = false;
            float spyX = 6f, spyZ = 0f;
            int step = 0;
            void Run(Sense sense, float sx = 6f, float sz = 0f, float wx = 0f, float wz = 0f) { now += dt; step++; g.Step(dt, now, sense, sx, sz, wx, wz); }
            for (int i = 1; i <= 3; i++) { Run(seen); }
            Check(g.mood == GuardMood.Patrol && StClose(g.meter, 0.225f) && g.order.kind == StealthOrderKind.None, "guard: three seconds-quarters in, still on his round (0.225)");
            Run(seen);
            Check(g.mood == GuardMood.Suspicious && StClose(g.meter, 0.30f) && g.moodFor == 0f && g.order.kind == StealthOrderKind.Look && StClose(g.order.x, 6f), "guard: at 0.30 he turns to look at the place");
            for (int i = 0; i < 4; i++) Run(seen);
            Check(g.mood == GuardMood.Suspicious && g.order.kind == StealthOrderKind.Look, "guard: 1.0 s of looking, still facing the place");
            Run(seen);
            Check(g.mood == GuardMood.Suspicious && g.order.kind == StealthOrderKind.Go && StClose(g.order.x, 6f), "guard: after 1.25 s of looking he walks to the last spot");
            for (int i = 0; i < 0; i++) Run(seen);
            Check(g.mood == GuardMood.Suspicious && StClose(g.meter, 0.675f), "guard: 0.675 is still suspicious");
            Run(seen);
            Check(g.mood == GuardMood.Chase && StClose(g.meter, 0.75f) && g.order.kind == StealthOrderKind.Chase && StClose(g.order.x, 6f), "guard: 0.75 and he gives chase");
            for (int i = 0; i < 4; i++) Run(seen);
            Check(g.meter == 1f && g.mood == GuardMood.Chase, "guard: the meter stops at 1");
            // lose him: out of sight for 2 s
            spyX = 14f;
            Run(seen, spyX, 0f);   // last seen spot is 14
            for (int i = 0; i < 7; i++) { Run(gone, spyX); Check(g.mood == GuardMood.Chase && g.order.kind == StealthOrderKind.Chase && StClose(g.order.x, 14f), "guard: out of sight but still chasing to the last spot (" + i + ")"); }
            Run(gone, spyX);
            Check(g.mood == GuardMood.Search && StClose(g.meter, 0.5f) && g.moodFor == 0f && g.order.kind == StealthOrderKind.Go && StClose(g.order.x, 14f), "guard: 2 s out of sight: Search, meter dropped to 0.5, walks to the last place seen");
            // search runs out
            for (int i = 0; i < 55; i++) Run(gone, spyX);
            Check(g.mood == GuardMood.Search && g.meter == 0f, "guard: searching 13.75 s, meter gone, still searching");
            Run(gone, spyX);
            Check(g.mood == GuardMood.Patrol && g.order.kind == StealthOrderKind.None, "guard: 14 s and he is back on his round");
            // seen again in a search goes back to the chase
            var g2 = new WatcherBrain(WatcherKind.Guard) { meter = 0.4f, mood = GuardMood.Search, hasSpot = true, spotX = 3, spotZ = 3 };
            var run6 = StBase(6f); run6.pose = SpyPose.Run;
            g2.Step(dt, 100f, run6, 6, 0, 0, 0);          // 0.4 + 0.75*0.25 = 0.5875
            Check(g2.mood == GuardMood.Search && StClose(g2.meter, 0.5875f), "search: seen, 0.5875, still searching");
            g2.Step(dt, 100.25f, run6, 6, 0, 0, 0);       // 0.775
            Check(g2.mood == GuardMood.Chase && StClose(g2.meter, 0.775f), "search: seen running, 0.775, chase again");
            // caught
            var g3 = new WatcherBrain(WatcherKind.Guard) { meter = 0.9f, mood = GuardMood.Chase, hasSpot = true };
            g3.Step(dt, 1f, StBase(1.5f), 1.5f, 0f, 0f, 0f);
            Check(g3.caught && g3.mood == GuardMood.Search && g3.meter == 0.5f && g3.moodFor == 0f, "caught: within 1.8 m and seen: Search, meter 0.5");
            g3.Step(dt, 1.25f, StBase(1.5f), 1.5f, 0f, 0f, 0f);
            Check(!g3.caught, "caught is reported once");
            var g4 = new WatcherBrain(WatcherKind.Guard) { meter = 0.9f, mood = GuardMood.Chase, hasSpot = true };
            g4.Step(dt, 1f, StBase(2.5f), 2.5f, 0f, 0f, 0f);
            Check(!g4.caught && g4.mood == GuardMood.Chase, "not caught at 2.5 m");
            var g5 = new WatcherBrain(WatcherKind.Guard) { meter = 0.9f, mood = GuardMood.Chase, hasSpot = true };
            var sUnseen = StBase(1.5f); sUnseen.inSight = false;
            g5.Step(dt, 1f, sUnseen, 1.5f, 0f, 0f, 0f);
            Check(!g5.caught, "not caught when he cannot see the man (a wall between)");
            // suspicious calms down
            var g6 = new WatcherBrain(WatcherKind.Guard);
            for (int i = 0; i < 4; i++) g6.Step(dt, i * dt, seen, 6, 0, 0, 0);
            Check(g6.mood == GuardMood.Suspicious && StClose(g6.meter, 0.30f), "calm: suspicious at 0.30");
            int calmSteps = 0;
            while (g6.mood == GuardMood.Suspicious && calmSteps < 100) { g6.Step(dt, 10f + calmSteps * dt, gone, 6, 0, 0, 0); calmSteps++; }
            Check(g6.mood == GuardMood.Patrol && calmSteps == 12 && g6.meter == 0f, "calm: unseen he forgets and goes back after 3 s (" + calmSteps + " steps)");
            var g7 = new WatcherBrain(WatcherKind.Guard) { meter = 0.4f, mood = GuardMood.Suspicious, hasSpot = true };
            for (int i = 0; i < 20; i++) g7.Step(dt, i * dt, gone, 6, 0, 0, 0);
            Check(g7.mood == GuardMood.Patrol && g7.meter == 0f, "calm: 0.4 drains to nothing in 3.4 s and the 3 s hold is over");
            var g8 = new WatcherBrain(WatcherKind.Guard) { meter = 0.4f, mood = GuardMood.Suspicious, hasSpot = true };
            for (int i = 0; i < 11; i++) g8.Step(dt, i * dt, gone, 6, 0, 0, 0);
            Check(g8.mood == GuardMood.Suspicious, "calm: not before the 3 s hold is over (11 steps)");
            // a noise raises a patrolling guard
            var g9 = new WatcherBrain(WatcherKind.Guard);
            g9.Hear(5f, 5f, Stealth.Noise(8f, 0.45f, 40f, true));
            Check(StClose(g9.meter, 0.36f) && g9.hasSpot, "noise: 0.36 and a place to look");
            g9.Step(dt, 1f, gone, 6, 0, 0, 0);
            Check(g9.mood == GuardMood.Suspicious && g9.order.kind == StealthOrderKind.Look && StClose(g9.order.x, 5f) && StClose(g9.order.z, 5f), "noise: the guard turns to the place of the noise");
            // a shout
            var g10 = new WatcherBrain(WatcherKind.Guard);
            g10.Raise(7f, 8f, StealthTable.ShoutPush);
            Check(StClose(g10.meter, 0.40f) && g10.spotX == 7f, "shout: at least 0.40");
            g10.meter = 0.6f; g10.Raise(1f, 1f, StealthTable.ShoutPush);
            Check(StClose(g10.meter, 0.6f), "shout: never lowers the meter");
            // release
            var g11 = new WatcherBrain(WatcherKind.Guard) { meter = 1f, mood = GuardMood.Chase };
            g11.Release();
            Check(g11.mood == GuardMood.Search && g11.meter == 0.5f, "release: a guard in the chase searches instead");
            var g12 = new WatcherBrain(WatcherKind.Guard) { meter = 0.1f, mood = GuardMood.Patrol };
            g12.Release();
            Check(g12.mood == GuardMood.Patrol && StClose(g12.meter, 0.1f), "release: a guard on his round is not moved");
            // villager
            var v = new WatcherBrain(WatcherKind.Villager);
            int shoutStep = -1; int shouts = 0;
            for (int i = 1; i <= 60; i++)
            {
                v.Step(dt, i * dt, StBase(6f), 6, 0, 0, 0);
                if (v.shout) { shouts++; if (shoutStep < 0) shoutStep = i; }
            }
            Check(shoutStep == 19 && v.mood == GuardMood.Patrol && v.order.kind == StealthOrderKind.None, "villager: 0.7 at the 19th step (" + shoutStep + "), calls out, moves no mood");
            Check(shouts == 2 || shouts == 1 || shouts == 2, "villager: shouts are spaced (" + shouts + ")");
            // after 15 s: 60 steps -> shouts at 19 (4.75 s), and 8 s later: 4.75+8 = 12.75 s (step 51)
            Check(shouts == 2, "villager: two shouts in 15 s, 8 s apart (" + shouts + ")");
            var so = new WatcherBrain(WatcherKind.Soldier);
            for (int i = 1; i <= 10; i++) so.Step(dt, i * dt, StBase(6f), 6, 0, 0, 0);
            Check(so.mood == GuardMood.Patrol && so.Level == StealthLevel.Alert && !so.shout && so.order.kind == StealthOrderKind.None, "soldier: only the meter; at 0.75 he is Alert");

            // ---- determinism: the same script twice gives the same states
            string Script()
            {
                var b = new WatcherBrain(WatcherKind.Guard); var sb = new System.Text.StringBuilder();
                for (int i = 0; i < 200; i++)
                {
                    var sn = StBase(4f + (i % 40)); sn.inSight = (i % 7) != 0; sn.pose = (SpyPose)(i % 3);
                    b.Step(dt, i * dt, sn, 10f, 0f, 0f, 0f);
                    sb.Append((int)b.mood).Append(':').Append(b.meter.ToString("0.0000")).Append(';');
                }
                return sb.ToString();
            }
            Check(Script() == Script(), "the same inputs always give the same moods and meters");
            // meter invariants under random inputs
            var rng = new System.Random(7); bool inRange = true, oneStep = true;
            var rb = new WatcherBrain(WatcherKind.Guard);
            for (int i = 0; i < 5000; i++)
            {
                var sn = StBase((float)rng.NextDouble() * 50f); sn.inSight = rng.Next(3) != 0; sn.pose = (SpyPose)rng.Next(3); sn.drawn = rng.Next(4) == 0; sn.restricted = rng.Next(5) == 0; sn.disguise = (Disguise)rng.Next(3); sn.night = (float)rng.NextDouble(); sn.offAxisDeg = (float)rng.NextDouble() * 180f;
                var was = rb.mood;
                rb.Step(dt, i * dt, sn, 10f, 0f, 0f, 0f);
                if (rb.meter < 0f || rb.meter > 1f) inRange = false;
                bool legal = rb.mood == was || (was == GuardMood.Patrol && rb.mood == GuardMood.Suspicious) || (was == GuardMood.Suspicious && (rb.mood == GuardMood.Chase || rb.mood == GuardMood.Patrol)) || (was == GuardMood.Chase && rb.mood == GuardMood.Search) || (was == GuardMood.Search && (rb.mood == GuardMood.Chase || rb.mood == GuardMood.Patrol));
                if (!legal) oneStep = false;
            }
            Check(inRange, "random inputs: the meter always stays within 0..1");
            Check(oneStep, "random inputs: every move between moods is one of the six legal ones");

            // ---- table sanity
            Check(StealthTable.SuspectAt < StealthTable.AlertAt && StealthTable.CalmAt < StealthTable.SuspectAt && StealthTable.PlainRange > StealthTable.NearRange && StealthTable.PerfectRange < StealthTable.PlainRange && StealthTable.ShoutRange >= StealthTable.GuardSight && StealthTable.ScanRadius >= StealthTable.VillagerSight + StealthTable.ShoutRange, "table: the thresholds and ranges are in order");
            Check(StealthTable.RunSpeed > 5.2f && StealthTable.RunSpeed < 8f, "table: a walk (5 x 1.04 = 5.2) is under the run line, a sprint (8) over");
        }

        [Area("stealtheye")]
        static void Eye()
        {
            Saecula.Core.Sight.StealthHooks.Sight = null; Saecula.Core.Sight.StealthHooks.Night = null;
            var s = Saecula.Core.Sight.StealthEye.Observe(new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(3, 1, 4), SpyPose.Walk, Disguise.None, false, false);
            Check(StClose(s.dist, 5f) && s.inSight && s.night == 0f && StClose(s.offAxisDeg, Stealth.OffAxis(0, 1, 3, 4), 1e-3f), "eye: flat distance, angle off the facing, open view, day");
            Saecula.Core.Sight.StealthHooks.Sight = (a, b) => false; Saecula.Core.Sight.StealthHooks.Night = () => 1f;
            s = Saecula.Core.Sight.StealthEye.Observe(new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 0, 4), SpyPose.Walk, Disguise.None, false, false);
            Check(!s.inSight && s.night == 1f && Stealth.Rate(WatcherKind.Guard, s) == 0f, "eye: the game's wall test and hour are asked");
            Saecula.Core.Sight.StealthHooks.Sight = null; Saecula.Core.Sight.StealthHooks.Night = null;
            Check(Saecula.Core.Sight.StealthEye.PoseOf(0.1f, false) == SpyPose.Stand && Saecula.Core.Sight.StealthEye.PoseOf(3f, false) == SpyPose.Walk && Saecula.Core.Sight.StealthEye.PoseOf(7f, false) == SpyPose.Run && Saecula.Core.Sight.StealthEye.PoseOf(7f, true) == SpyPose.Crouch, "eye: pose from pace and the crouch key");
            var l = StealthDistract.Landing(1f, 2f, 0f, 3f);
            Check(StClose(l.x, 1f) && StClose(l.y, 16f), "distract: a stone lands 14 m ahead of the facing");
            l = StealthDistract.Landing(0f, 0f, 0f, 0f);
            Check(StClose(l.x, 0f) && StClose(l.y, 14f), "distract: no facing throws straight ahead (+z)");
            // the crouch numbers Ancient Empires' TraversalRules aliases
            Check(StealthTable.CrouchFillMult == 0.4f && StealthTable.CrouchSightMult == 0.7f, "crouch numbers");
        }
    }
}
