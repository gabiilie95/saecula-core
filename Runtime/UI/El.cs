using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // The builders every UI Toolkit screen uses (docs/plans/ui-toolkit-migration.md, 4.3): small functions that make a styled element with a stable `name`. A screen is a C# tree of these;
    // colours and states come from the classes of ancient-base.uss, the painted frames from UitkTheme. Names are the contract with UitkTest and the pictures: "<screen>.<part>[.<index>]".
    public static class El
    {
        public static VisualElement Box(string name, params string[] classes)
        {
            var e = new VisualElement { name = name };
            foreach (var c in classes) e.AddToClassList(c);
            return e;
        }

        public static VisualElement Row(string name) { var e = Box(name, "ae-row"); e.style.flexDirection = FlexDirection.Row; return e; }

        // A framed panel (the people's plate).
        public static VisualElement Panel(string name)
        {
            var e = Box(name, "ae-panel");
            e.pickingMode = PickingMode.Position;          // (a panel takes the mouse: nothing behind it gets the click)
            return UitkTheme.Art(e, ArtKind.Panel);
        }

        public static Label Text(string name, string text, string cls = "ae-label")
        {
            var l = new Label(text) { name = name, pickingMode = PickingMode.Ignore };
            l.AddToClassList(cls);
            return l;
        }

        public static Label Title(string name, string text) => Text(name, text, "ae-title");
        public static Label Section(string name, string text) => Text(name, text, "ae-section");
        public static Label Dim(string name, string text) => Text(name, text, "ae-dim");

        // A button with the people's art; hover swaps the art, `on` / `off` are the lit and disabled looks.
        public static Button Btn(string name, string text, Action onClick)
        {
            var b = new Button { name = name, text = text };
            b.AddToClassList("ae-btn");
            UitkTheme.Art(b, ArtKind.Button);
            b.RegisterCallback<PointerEnterEvent>(e => { if (!b.ClassListContains("ae-btn--off")) UitkTheme.Paint(b, ArtKind.ButtonHover); });
            b.RegisterCallback<PointerLeaveEvent>(e => UitkTheme.Paint(b, b.ClassListContains("ae-btn--on") ? ArtKind.ButtonOn : b.ClassListContains("ae-btn--off") ? ArtKind.ButtonOff : ArtKind.Button));
            if (onClick != null) b.clicked += () => { if (!b.ClassListContains("ae-btn--off")) onClick(); };
            return b;
        }

        public static void SetOn(Button b, bool on) { b.EnableInClassList("ae-btn--on", on); UitkTheme.Paint(b, on ? ArtKind.ButtonOn : ArtKind.Button); }
        public static void SetOff(Button b, bool off) { b.EnableInClassList("ae-btn--off", off); UitkTheme.Paint(b, off ? ArtKind.ButtonOff : ArtKind.Button); }

        // A pill that is lit or not (the bag's filter chips).
        public static Button Chip(string name, string text, Action onClick)
        {
            var c = new Button { name = name, text = text };
            c.AddToClassList("ae-chip");
            if (onClick != null) c.clicked += onClick;
            return c;
        }

        public static void SetChip(Button c, bool on) => c.EnableInClassList("ae-chip--on", on);

        // An item slot (a square of the people's slot art). Focusable, so the pad can stand on it.
        public static VisualElement Slot(string name)
        {
            var s = Box(name, "ae-slot");
            s.focusable = true;
            return UitkTheme.Art(s, ArtKind.Slot);
        }

        // A bar: `Bar(...)` then `SetBar(bar, 0..1)`.
        public static VisualElement Bar(string name)
        {
            var b = Box(name, "ae-bar");
            var f = Box(name + ".fill", "ae-bar__fill"); f.pickingMode = PickingMode.Ignore;
            b.Add(f);
            b.pickingMode = PickingMode.Ignore;
            return b;
        }

        public static void SetBar(VisualElement bar, float frac)
        {
            var f = bar.Q<VisualElement>(bar.name + ".fill");
            if (f != null) f.style.width = Length.Percent(Mathf.Clamp01(frac) * 100f);
        }

        public static ScrollView Scroll(string name)
        {
            var s = new ScrollView(ScrollViewMode.Vertical) { name = name };
            s.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            return s;
        }

        public static void Fill(VisualElement e)
        {
            e.style.position = Position.Absolute; e.style.left = 0; e.style.top = 0; e.style.right = 0; e.style.bottom = 0;
        }

        // Sets a tooltip text (shown by UitkHost beside the pointer while the pointer rests on the element). First line is the title.
        public static T Tip<T>(T e, Func<string> text) where T : VisualElement
        {
            e.RegisterCallback<PointerEnterEvent>(ev => UitkHost.ShowTip(text()));
            e.RegisterCallback<PointerLeaveEvent>(ev => UitkHost.HideTip());
            return e;
        }
    }
}
