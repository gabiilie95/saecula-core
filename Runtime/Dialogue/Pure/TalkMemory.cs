// What a game remembers of its conversations: which gated answers were taken, passed or failed with whom, and the stat a failure was
// made at (so RetryOnGain can open it again once the stat has risen). Keyed by "who/gateId". Save() is one plain line per entry for the
// game's save file; Load reads it back (unknown lines are skipped). Engine-free.
using System;
using System.Collections.Generic;
using System.Text;

namespace Saecula.Core.Dialogue
{
    public sealed class TalkMemory
    {
        readonly Dictionary<string, int> failedAt = new Dictionary<string, int>();
        readonly HashSet<string> passed = new HashSet<string>();
        readonly HashSet<string> taken = new HashSet<string>();

        static string K(string who, string id) => (who ?? "") + "/" + (id ?? "");

        public bool Failed(string who, string id) => failedAt.ContainsKey(K(who, id));
        public int FailedAt(string who, string id) => failedAt.TryGetValue(K(who, id), out int v) ? v : -1;
        public bool Passed(string who, string id) => passed.Contains(K(who, id));
        public bool Taken(string who, string id) => taken.Contains(K(who, id));
        public int Count => taken.Count;

        public void RecordPass(string who, string id) { var k = K(who, id); passed.Add(k); taken.Add(k); failedAt.Remove(k); }
        public void RecordFail(string who, string id, int statThen) { var k = K(who, id); failedAt[k] = statThen; taken.Add(k); }
        public void RecordTaken(string who, string id) => taken.Add(K(who, id));

        public void Clear() { failedAt.Clear(); passed.Clear(); taken.Clear(); }

        public string Save()
        {
            var sb = new StringBuilder();
            var keys = new List<string>(taken); keys.Sort(StringComparer.Ordinal);
            foreach (var k in keys)
            {
                if (passed.Contains(k)) sb.Append("pass ").Append(k).Append('\n');
                else if (failedAt.TryGetValue(k, out int v)) sb.Append("fail ").Append(v).Append(' ').Append(k).Append('\n');
                else sb.Append("took ").Append(k).Append('\n');
            }
            return sb.ToString();
        }

        public static TalkMemory Load(string text)
        {
            var m = new TalkMemory();
            if (string.IsNullOrEmpty(text)) return m;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.StartsWith("pass ")) { var k = line.Substring(5); m.passed.Add(k); m.taken.Add(k); }
                else if (line.StartsWith("took ")) m.taken.Add(line.Substring(5));
                else if (line.StartsWith("fail "))
                {
                    var rest = line.Substring(5); int sp = rest.IndexOf(' ');
                    if (sp > 0 && int.TryParse(rest.Substring(0, sp), out int v)) { var k = rest.Substring(sp + 1); m.failedAt[k] = v; m.taken.Add(k); }
                }
            }
            return m;
        }
    }
}
