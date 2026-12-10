// Saecula Core pure-logic suite: every static method of a class in Checks/ marked [Area("name")] runs; Check.That counts.
// Output ends with "PURELOGIC: N passed, M failed". Optional argument: one area name to run alone.
using System;
using System.Linq;
using System.Reflection;

namespace Saecula.PureChecks
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class AreaAttribute : Attribute { public readonly string Name; public AreaAttribute(string n) { Name = n; } }

    public static class Check
    {
        public static int Passed, Failed;
        public static void That(bool ok, string what)
        {
            if (ok) { Passed++; return; }
            Failed++;
            Console.WriteLine("FAIL " + what);
        }
    }

    public static class Program
    {
        public static int Main(string[] args)
        {
            string only = args.Length > 0 ? args[0] : null;
            var areas = typeof(Program).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
                .Select(m => (m, a: m.GetCustomAttribute<AreaAttribute>()))
                .Where(x => x.a != null && (only == null || x.a.Name == only))
                .OrderBy(x => x.a.Name);
            foreach (var (m, a) in areas)
            {
                int f0 = Check.Failed, p0 = Check.Passed;
                try { m.Invoke(null, null); }
                catch (Exception e) { Check.Failed++; Console.WriteLine($"FAIL {a.Name}: threw {e.InnerException?.Message ?? e.Message}"); }
                Console.WriteLine($"area {a.Name}: {Check.Passed - p0} passed, {Check.Failed - f0} failed");
            }
            Console.WriteLine($"PURELOGIC: {Check.Passed} passed, {Check.Failed} failed");
            return Check.Failed == 0 ? 0 : 1;
        }
    }
}
