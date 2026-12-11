using System;
using System.Diagnostics;

namespace Saecula.Core.Settings
{
    // A slow step named in the log as it ends (`using (CoreWatch.Watch("load the animation library", 60)) ...`): the game plugs in its start-up
    // watcher (Active: is the start-up still being watched; Slow: told of a step that took at least its limit, in ms). Costs two clock reads.
    public static class CoreWatch
    {
        public static Func<bool> Active;
        public static Action<string, double> Slow;

        public static Watcher Watch(string what, double limitMs = 50.0) => new Watcher(what, limitMs);

        public readonly struct Watcher : IDisposable
        {
            readonly string what; readonly double limit; readonly long start;
            public Watcher(string what, double limitMs) { this.what = what; limit = limitMs; start = Stopwatch.GetTimestamp(); }
            public void Dispose()
            {
                var slow = Slow; var active = Active;
                if (slow == null || active == null || !active()) return;
                double took = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
                if (took >= limit) slow(what, took);
            }
        }
    }
}
