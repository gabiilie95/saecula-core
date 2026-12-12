using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // A window of the UI Toolkit HUD: a framed panel with a title and a close X, centred (or placed) in the host's windows layer, open or closed (`display`), and part of the one stack Esc and the pad's B walk
    // (UitkWindows). Subclass it and build the content in `Build(content)`, or use `UitkWindow.Make(id, title, w, h, build)`. docs/plans/ui-toolkit-migration.md, 4.2.
    public class UitkWindow
    {
        public readonly string Id;
        public readonly string Title;
        public readonly float Width, Height;
        public VisualElement Frame { get; private set; }
        public VisualElement Content { get; private set; }
        public bool IsOpen { get; private set; }
        public Action<UitkWindow> OnOpen, OnClose;
        public Func<bool> Veto;          // Esc, X and B ask first: true = the window swallowed the close itself (the gear window puts a carried piece back)
        readonly Action<VisualElement> build;
        bool built;

        public UitkWindow(string id, string title, float width, float height, Action<VisualElement> build = null) { Id = id; Title = title; Width = width; Height = height; this.build = build; UitkWindows.Register(this); }

        public static UitkWindow Make(string id, string title, float w, float h, Action<VisualElement> build) => new UitkWindow(id, title, w, h, build);

        protected virtual void BuildContent(VisualElement content) { if (build != null) build(content); }

        void EnsureBuilt()
        {
            if (built) return;
            var host = UitkHost.Instance;
            if (host == null) host = UitkHost.Ensure(UitkTheme.Faction);
            Frame = El.Panel(Id + ".window");
            Frame.style.position = Position.Absolute;
            Frame.style.width = Width; Frame.style.height = Height;
            Frame.style.left = Length.Percent(50); Frame.style.top = Length.Percent(50);
            Frame.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));          // (centred)
            Frame.Add(El.Title(Id + ".title", Title));
            var x = El.Btn(Id + ".close", "X", () => Close());
            x.AddToClassList("ae-close");
            Frame.Add(x);
            Content = El.Box(Id + ".content");
            Content.style.flexGrow = 1;
            Frame.Add(Content);
            BuildContent(Content);
            Frame.style.display = DisplayStyle.None;
            host.Windows.Add(Frame);
            built = true;
        }

        public void Open()
        {
            EnsureBuilt();
            if (IsOpen) { Frame.BringToFront(); UitkWindows.Raise(this); return; }
            IsOpen = true;
            Frame.style.display = DisplayStyle.Flex;
            Frame.BringToFront();
            UitkWindows.Raise(this);
            OnOpen?.Invoke(this);
        }

        public void Close(bool force = false)
        {
            if (!IsOpen) return;
            if (!force && Veto != null && Veto()) return;
            IsOpen = false;
            Frame.style.display = DisplayStyle.None;
            UitkWindows.Lower(this);
            OnClose?.Invoke(this);
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }
        public void Hide() => Close(true);          // (for the host that owns the open flag: no veto, no callbacks beyond OnClose)

        public Rect Bounds => built && IsOpen ? Frame.worldBound : default;
    }

    // The stack of UI Toolkit windows. It answers for them where the IMGUI HUD asks about windows: how many are open (RtsHud.OpenWindowCount, which the layout-skip shortcut and the menu layer read),
    // Esc (RtsHud.CloseTopWindow takes ours first), and whether the pointer is over one (UitkHost.Over). One per id.
    public static class UitkWindows
    {
        static readonly List<UitkWindow> all = new List<UitkWindow>();
        static readonly List<UitkWindow> openOrder = new List<UitkWindow>();          // (last = on top)

        public static int OpenCount => openOrder.Count;
        public static bool AnyOpen => openOrder.Count > 0;
        public static IReadOnlyList<UitkWindow> Opened => openOrder;          // (bottom to top: the IMGUI world markers keep out from under them, PanelCover)

        public static void Register(UitkWindow w) { for (int i = all.Count - 1; i >= 0; i--) if (all[i].Id == w.Id) all.RemoveAt(i); all.Add(w); }
        public static UitkWindow Find(string id) { foreach (var w in all) if (w.Id == id) return w; return null; }
        public static void Raise(UitkWindow w) { openOrder.Remove(w); openOrder.Add(w); }
        public static void Lower(UitkWindow w) { openOrder.Remove(w); }
        public static void Clear() { all.Clear(); openOrder.Clear(); }

        // Esc / B: closes the topmost UI Toolkit window; true when there was one.
        // Closes the top window that is not one of `skip` (the HUD's own windows, whose place in Esc's order RtsHud.CloseTopWindow keeps).
        public static bool CloseTopExcept(params string[] skip)
        {
            for (int i = openOrder.Count - 1; i >= 0; i--)
            {
                if (System.Array.IndexOf(skip, openOrder[i].Id) >= 0) continue;
                openOrder[i].Close();
                return true;
            }
            return false;
        }

        public static bool CloseTop()
        {
            if (openOrder.Count == 0) return false;
            openOrder[openOrder.Count - 1].Close();
            return true;
        }

        public static void CloseAll() { for (int i = openOrder.Count - 1; i >= 0; i--) openOrder[i].Close(); }

        internal static void Tick() { }          // (room for per-frame window work; none yet)
    }
}
