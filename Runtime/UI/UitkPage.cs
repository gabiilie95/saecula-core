using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // A page of a UI Toolkit window that changes while it is open (the journal, the town's life): its elements are made into a spare root, `sig` is the names and texts, and the window swaps the page in only
    // when `sig` changed, so a click is never lost to a rebuild. `est` is a rough height of the content so a window can be as tall as its page needs.
    public sealed class UitkPage
    {
        public readonly VisualElement root = new VisualElement();
        public readonly StringBuilder sig = new StringBuilder(512);
        public float est;          // a rough height of the content, so the window can be as tall as its page needs
        public void Add(VisualElement e, string key)
        {
            root.Add(e); sig.Append(e.name).Append('|').Append(key).Append('\n');
            if (e is Label l) est += (e.ClassListContains("ae-section") ? 32f : Mathf.Ceil(Mathf.Max(1, l.text.Length) / 85f) * 18f + 5f);
            else est += 34f;
        }
        public Label Para(string name, string text, bool bold = false, bool warn = false)
        {
            var l = El.Text(name, text, "ae-label"); l.style.whiteSpace = WhiteSpace.Normal; l.style.marginTop = 3;
            if (bold) { l.style.unityFontStyleAndWeight = FontStyle.Bold; l.style.fontSize = 14; l.style.color = new Color(0.93f, 0.8f, 0.45f); }
            if (warn) l.style.color = new Color(0.95f, 0.72f, 0.3f);
            Add(l, text); return l;
        }
        public void Section(string name, string text) { var h = El.Section(name, text); h.style.marginTop = 8; Add(h, text); }
        public Button Btn(string name, string text, System.Action click, bool off = false, bool on = false, float width = 0f)
        {
            var b = El.Btn(name, text, click); if (width > 0f) { b.style.width = width; b.style.marginRight = 4; }
            El.SetOff(b, off); if (on) El.SetOn(b, true);
            Add(b, text + off + on); return b;
        }
    }
}
