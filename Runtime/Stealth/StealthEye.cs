using System;
using Ancient.Rts;
using UnityEngine;

namespace Saecula.Core.Sight
{
    // What a game answers for the watchers' eyes. Unset, nothing blocks the view and it is always day (Ancient Empires keeps its own watchers' world, Rts/Stealth.World.cs, and does not use these).
    public static class StealthHooks
    {
        public static Func<Vector3, Vector3, bool> Sight;        // is the straight line from the watcher's eye to the spy clear of anything solid?
        public static Func<float> Night;                          // 0 day .. 1 full night
    }

    // Fills in a Sense (Ancient.Rts) for one watcher from positions: the flat distance, the angle off the watcher's facing, the wall test and the hour. Pure sums over StealthTable's numbers, so Subura's guards
    // see the way Ancient Empires' do. The caller steps a WatcherBrain with the result (WatcherBrain.Step).
    public static class StealthEye
    {
        public static Sense Observe(Vector3 watcher, Vector3 facing, Vector3 spy, SpyPose pose, Disguise disguise, bool drawn, bool restricted)
        {
            return new Sense
            {
                dist = Stealth.Dist(watcher.x, watcher.z, spy.x, spy.z),
                offAxisDeg = Stealth.OffAxis(facing.x, facing.z, spy.x - watcher.x, spy.z - watcher.z),
                night = StealthHooks.Night != null ? StealthHooks.Night() : 0f,
                inSight = StealthHooks.Sight == null || StealthHooks.Sight(watcher, spy),
                drawn = drawn, restricted = restricted, pose = pose, disguise = disguise,
            };
        }

        // The pose from what the leader is doing: crouching beats the rest, then the pace (StealthTable.RunSpeed, StandSpeed).
        public static SpyPose PoseOf(float speed, bool crouching)
        {
            if (crouching) return SpyPose.Crouch;
            return speed > StealthTable.RunSpeed ? SpyPose.Run : speed < StealthTable.StandSpeed ? SpyPose.Stand : SpyPose.Walk;
        }
    }
}
