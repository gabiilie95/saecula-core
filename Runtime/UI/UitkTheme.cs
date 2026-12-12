using System.Collections.Generic;
using Ancient.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // The people's look for the UI Toolkit screens (Ancient Empires' docs/plans/ui-toolkit-migration.md, 4.3-4.4; shared with Subura in Saecula Core since 2026-12-11). Two parts:
    //  * colours and spacing: ancient-base.uss plus theme-<people>.uss (variables --ae-*; Resources/Uitk/), swapped on the root when the people changes;
    //  * painted frames, plates, slots and buttons: the game's textures (UitkHooks.Art: Ancient Empires gives its IMGUI skin's), put on an element as a sliced background by Art(). Elements that wear art are remembered, so a
    //    change of people (Apply) repaints them.
    public enum ArtKind { Panel, Slot, Button, ButtonHover, ButtonOn, ButtonOff, Card }

    public static class UitkTheme
    {
        public const int Border = 7;          // (UiSkin's own border in texels, `bb`)
        public static FactionId Faction { get; private set; } = FactionId.Rome;

        sealed class Worn { public VisualElement El; public ArtKind Kind; }
        static readonly List<Worn> worn = new List<Worn>(256);
        static StyleSheet baseSheet, themeSheet;

        static string FileOf(FactionId f) => f == FactionId.Celts ? "celts" : f == FactionId.Carthage ? "carthage" : f == FactionId.Dacians ? "dacians" : "rome";          // (a people with no look of its own wears Rome's colours, as UiTheme does with the baseline skin)

        // Puts the people's style sheets on `root` and repaints every element that wears art.
        public static void Apply(VisualElement root, FactionId faction)
        {
            Faction = faction;
            if (baseSheet == null) baseSheet = Resources.Load<StyleSheet>("Uitk/ancient-base");
            if (themeSheet != null) root.styleSheets.Remove(themeSheet);
            themeSheet = Resources.Load<StyleSheet>("Uitk/theme-" + FileOf(faction));
            if (baseSheet != null && !root.styleSheets.Contains(baseSheet)) root.styleSheets.Add(baseSheet);
            if (themeSheet != null) root.styleSheets.Add(themeSheet);
            root.AddToClassList("ae-root");
            for (int i = worn.Count - 1; i >= 0; i--)
            {
                var w = worn[i];
                if (w.El == null || w.El.panel == null && w.El.parent == null) { worn.RemoveAt(i); continue; }
                Paint(w.El, w.Kind);
            }
        }

        // Dresses an element in the current people's art of that kind, and remembers it.
        public static T Art<T>(T el, ArtKind kind) where T : VisualElement
        {
            worn.Add(new Worn { El = el, Kind = kind });
            Paint(el, kind);
            return el;
        }

        public static void Paint(VisualElement el, ArtKind kind)
        {
            var tex = UitkHooks.Art != null ? UitkHooks.Art(Faction, kind) : null;
            if (tex == null) return;
            el.style.backgroundImage = new StyleBackground(Background.FromTexture2D(tex));
            el.style.unitySliceLeft = Border; el.style.unitySliceRight = Border; el.style.unitySliceTop = Border; el.style.unitySliceBottom = Border;
        }

        public static void Forget() { worn.Clear(); baseSheet = null; themeSheet = null; }
    }
}
