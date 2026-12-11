using System;

namespace Saecula.Core.Settings
{
    // Per-frame profiler scopes of shared code (`using var _ = CoreMarks.BodyUpdate.Auto();`). Each game plugs in its own marker for each
    // (its perf walk and frame monitor read them by name); unplugged, a scope costs a null check.
    public static class CoreMarks
    {
        public interface IMark { void Begin(); void End(); }

        public sealed class Slot
        {
            public readonly string Name;
            public IMark Mark;
            public Slot(string name) { Name = name; }
            public Scope Auto() => new Scope(Mark);
        }

        public readonly struct Scope : IDisposable
        {
            readonly IMark mark;
            public Scope(IMark m) { mark = m; m?.Begin(); }
            public void Dispose() { mark?.End(); }
        }

        public static readonly Slot BodyUpdate = new Slot("HumanoidBody_Update");
        public static readonly Slot BodyLateUpdate = new Slot("HumanoidBody_LateUpdate");
        public static readonly Slot SpawnGraph = new Slot("Spawn_Graph");
    }
}
