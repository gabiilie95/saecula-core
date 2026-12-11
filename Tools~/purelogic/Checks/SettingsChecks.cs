using System;
using System.Collections.Generic;
using Saecula.Core.Settings;

namespace Saecula.PureChecks
{
    // Runtime/Settings/Pure: the switches shared code reads through its game's table, the slow-step watcher and the profiler slots.
    static class SettingsChecks
    {
        sealed class Counting : CoreMarks.IMark { public int begun, ended; public void Begin() { begun++; } public void End() { ended++; } }

        [Area("switches")]
        static void Run()
        {
            var resolveWas = Switches.Resolve; var batchWas = Switches.BatchDefaultsNow; var playWas = Switches.PlayProfileNow;
            try
            {
                var table = new Dictionary<string, string> { { "K_ON", "on" }, { "K_OFF", "0" }, { "K_ODD", "maybe" }, { "K_INT", "42" }, { "K_F", "1.5" }, { "K_EMPTY", "" } };
                Switches.Resolve = k => table.TryGetValue(k, out var v) ? v : null;
                Switches.BatchDefaultsNow = () => false;
                Check.That(Switches.Bool("K_ON", false, false) && !Switches.Bool("K_OFF", true, true), "a set switch wins over both defaults");
                Check.That(Switches.Bool("K_ODD", true, false) && Switches.Bool("K_MISSING", true, false), "an unreadable or missing switch takes the play default in play");
                Switches.BatchDefaultsNow = () => true;
                Check.That(!Switches.Bool("K_ODD", true, false) && !Switches.Bool("K_MISSING", true, false), "... and the batch default in a batch run");
                Check.That(Switches.Int("K_INT", 1) == 42 && Switches.Int("K_ON", 7) == 7 && Math.Abs(Switches.Float("K_F", 0f) - 1.5f) < 1e-6f, "numbers parse invariantly, with a fallback");
                Check.That(Switches.Get("K_EMPTY", "fb") == "fb" && Switches.Str("K_MISSING") == null && Switches.Raw("K_ON") == "on", "empty text takes the fallback; Raw is the table's text");
                Switches.PlayProfileNow = () => true;
                Check.That(Switches.PlayProfile, "the game's play profile is read through its hook");
                Switches.BatchDefaultsNow = null; Switches.PlayProfileNow = null;
                Check.That(!Switches.BatchDefaults, "unplugged: a run without -batchmode reads play defaults");
            }
            finally { Switches.Resolve = resolveWas; Switches.BatchDefaultsNow = batchWas; Switches.PlayProfileNow = playWas; }

            var slow = new List<string>();
            CoreWatch.Active = () => true; CoreWatch.Slow = (w, ms) => slow.Add(w);
            using (CoreWatch.Watch("fast", 1e6)) { }
            using (CoreWatch.Watch("always", -1)) { }
            CoreWatch.Active = () => false;
            using (CoreWatch.Watch("after the start-up", -1)) { }
            CoreWatch.Active = null; CoreWatch.Slow = null;
            using (CoreWatch.Watch("unplugged", -1)) { }
            Check.That(slow.Count == 1 && slow[0] == "always", "a step is named only past its limit, while the start-up is watched (" + string.Join(",", slow) + ")");

            var m = new Counting();
            using (CoreMarks.BodyUpdate.Auto()) { }
            CoreMarks.BodyUpdate.Mark = m;
            using (CoreMarks.BodyUpdate.Auto()) { using (CoreMarks.BodyUpdate.Auto()) { } }
            CoreMarks.BodyUpdate.Mark = null;
            Check.That(m.begun == 2 && m.ended == 2, "a plugged slot begins and ends its mark once per scope, nested too; unplugged costs nothing");
            Check.That(CoreMarks.BodyUpdate.Name == "HumanoidBody_Update" && CoreMarks.SpawnGraph.Name == "Spawn_Graph", "the slots carry the names the games' perf tools know");
        }
    }
}
