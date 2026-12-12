using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // The smoke sections' (and the pictures') way into a UI Toolkit screen, by the stable element names (docs/plans/ui-toolkit-migration.md, 4.8): find, click, press, read, and `Dump` the tree with
    // sizes (what the runner copies into a findings file so the next author sees the real layout). Events are sent to the real panel, so the handlers that run are the real ones. No Unity editor classes.
    public static class UitkTest
    {
        public static VisualElement Find(string name) => UitkHost.Instance == null ? null : UitkHost.Instance.Root.Q<VisualElement>(name);

        public static bool Exists(string name) => Find(name) != null;

        public static bool Visible(string name)
        {
            for (var e = Find(name); e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None || e.style.display == DisplayStyle.None) return false;
            return Find(name) != null;
        }

        public static string Text(string name) { var e = Find(name); return e is TextElement t ? t.text : null; }

        public static bool Click(string name)
        {
            var e = Find(name);
            if (e == null) return false;
            // A Button's `clicked` is raised by its Clickable manipulator from pointer and navigation-submit events, not from a ClickEvent (that one is its output): a Button gets the submit, anything else the ClickEvent.
            if (e is Button) { using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = e; e.SendEvent(ev); } }
            else { using (var ev = ClickEvent.GetPooled()) { ev.target = e; e.SendEvent(ev); } }
            return true;
        }

        public static bool Submit(string name)
        {
            var e = Find(name);
            if (e == null) return false;
            using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = e; e.SendEvent(ev); }
            return true;
        }

        public static bool HasClass(string name, string cls) { var e = Find(name); return e != null && e.ClassListContains(cls); }

        // The named elements below `from` (default: the host root), indented, with their size when layout has run (it does not in a headless run: worldBound is zero there).
        public static string Dump(string from = null, int maxLines = 400)
        {
            var start = from == null ? UitkHost.Instance?.Root : Find(from);
            var sb = new StringBuilder(2048);
            if (start == null) return "(no host)";
            int lines = 0;
            void Walk(VisualElement e, int depth)
            {
                if (lines++ > maxLines) return;
                if (!string.IsNullOrEmpty(e.name))
                {
                    sb.Append(' ', depth * 2).Append(e.name).Append("  ").Append(e.GetType().Name);
                    var b = e.worldBound; sb.Append("  ").Append(Mathf.Round(b.width)).Append('x').Append(Mathf.Round(b.height)).Append(" @").Append(Mathf.Round(b.x)).Append(',').Append(Mathf.Round(b.y));
                    if (e is TextElement t && !string.IsNullOrEmpty(t.text)) sb.Append("  \"").Append(t.text.Length > 40 ? t.text.Substring(0, 40) : t.text).Append('"');
                    sb.Append('\n');
                    depth++;
                }
                foreach (var c in e.Children()) Walk(c, depth);
            }
            Walk(start, 0);
            return sb.ToString();
        }
    }
}
