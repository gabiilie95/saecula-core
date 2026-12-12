using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // THE COMPASS BAR for either game (Ancient Empires' CompassView made game-free, Saecula Core 0.21.0): a strip at the top centre of the screen showing the half-circle in front of the view, with the
    // cardinals and every fifteen degrees ticked, and the game's marks (CompassMark: followed quest "!", givers "?", places, settlements, finds) as small diamonds at their bearings. The mark in the middle is
    // read out under the strip. The game owns where the marks come from (it fills a list, ten times a second is plenty) and when the strip shows; this draws. Rules: CompassRules (Runtime/Compass/Pure).
    // Element names: compass.root, compass.strip, compass.tick.<i>, compass.mark.<i>, compass.read. One pool of elements, made once; a frame moves them and allocates nothing.
    public sealed class CompassStrip
    {
        public static readonly CompassStrip Shared = new CompassStrip();

        // What a game answers. Heading: the view's yaw in degrees, 0 north (+z), clockwise; unset = the main camera's yaw. Faction: the look of the strip (unset = what the host already wears).
        public static Func<float> Heading;
        public static Func<Data.FactionId> Look;

        const float W = 400f, H = 30f, MarkW = 60f;
        const int Ticks = 24;          // every 15 degrees round
        VisualElement root, strip;
        int gen = -1;
        readonly Label[] tickLabels = new Label[Ticks];
        readonly VisualElement[] marks = new VisualElement[CompassRules.MaxMarks];
        readonly VisualElement[] diamonds = new VisualElement[CompassRules.MaxMarks];
        readonly Label[] letters = new Label[CompassRules.MaxMarks];
        Label read;
        bool built;
        List<CompassMark> shown = new List<CompassMark>(CompassRules.MaxMarks);
        public bool IsShown => built && root.parent != null && root.style.display != DisplayStyle.None;
        public int ShownCount => shown.Count;
        public string Reading => built && read.style.display != DisplayStyle.None ? read.text : "";

        static readonly Color[] Tint =
        {
            new Color(0.95f, 0.78f, 0.25f), new Color(0.55f, 0.82f, 1f), new Color(0.78f, 0.7f, 0.5f), new Color(0.85f, 0.55f, 0.35f), new Color(0.62f, 0.62f, 0.6f), new Color(0.6f, 0.85f, 0.5f),
        };

        void Build()
        {
            var host = UitkHost.Instance ?? UitkHost.Ensure(Look != null ? Look() : UitkTheme.Faction);
            gen = UitkHost.Generation;
            root = El.Box("compass.root"); root.style.position = Position.Absolute; root.style.left = 0; root.style.right = 0; root.style.alignItems = Align.Center; root.pickingMode = PickingMode.Ignore;
            strip = El.Panel("compass.strip"); strip.pickingMode = PickingMode.Ignore;
            strip.style.width = W; strip.style.height = H; strip.style.overflow = Overflow.Hidden; strip.style.paddingLeft = strip.style.paddingRight = strip.style.paddingTop = strip.style.paddingBottom = 0;
            root.Add(strip);
            for (int i = 0; i < Ticks; i++)
            {
                var l = El.Text("compass.tick." + i, "", "ae-label"); l.style.position = Position.Absolute; l.style.width = 40; l.style.top = 2; l.style.unityTextAlign = TextAnchor.UpperCenter; l.style.fontSize = 12;
                tickLabels[i] = l; strip.Add(l);
            }
            for (int i = 0; i < marks.Length; i++)
            {
                var c = El.Box("compass.mark." + i); c.style.position = Position.Absolute; c.style.width = MarkW; c.style.top = 0; c.style.alignItems = Align.Center; c.pickingMode = PickingMode.Ignore;
                var d = El.Box("compass.mark." + i + ".diamond"); d.style.width = 14; d.style.height = 14; d.style.marginTop = 3; d.style.rotate = new Rotate(new Angle(45f)); d.style.justifyContent = Justify.Center; d.style.alignItems = Align.Center;
                var le = El.Text("compass.mark." + i + ".letter", "", "ae-label"); le.style.rotate = new Rotate(new Angle(-45f)); le.style.fontSize = 10; le.style.unityFontStyleAndWeight = FontStyle.Bold; le.style.color = Color.black; le.style.marginLeft = le.style.marginRight = le.style.marginTop = le.style.marginBottom = 0;
                d.Add(le); c.Add(d);
                marks[i] = c; diamonds[i] = d; letters[i] = le; strip.Add(c);
            }
            var notch = El.Box("compass.notch"); notch.style.position = Position.Absolute; notch.style.left = W / 2f - 1f; notch.style.width = 2; notch.style.bottom = 0; notch.style.height = 7; notch.style.backgroundColor = new Color(0.95f, 0.78f, 0.25f, 0.9f); notch.pickingMode = PickingMode.Ignore;
            strip.Add(notch);
            read = El.Text("compass.read", "", "ae-label"); read.style.marginTop = 3; read.style.fontSize = 13; read.style.paddingLeft = read.style.paddingRight = 8; read.style.backgroundColor = new Color(0.08f, 0.06f, 0.04f, 0.7f); read.style.display = DisplayStyle.None;
            root.Add(read);
            host.Chrome.Add(root);
            built = true;
        }

        // Each frame the strip is wanted: `all` the game's marks (any order, any range: the rules choose), `top` the strip's distance from the screen's top in panel pixels. Hidden: Hide().
        public void Tick(List<CompassMark> all, float top)
        {
            if (built && gen != UitkHost.Generation) built = false;          // (a new host: the old strip went with its tree)
            if (!built) Build();
            root.style.display = DisplayStyle.Flex; root.style.top = top;
            Refresh(all, CurrentHeading());
        }

        void Refresh(List<CompassMark> all, float heading)
        {
            for (int i = 0; i < Ticks; i++)
            {
                float b = i * 15f; float off = CompassRules.Offset(heading, b);
                var l = tickLabels[i];
                if (float.IsNaN(off)) { l.style.display = DisplayStyle.None; continue; }
                l.style.display = DisplayStyle.Flex; l.style.left = (0.5f + off * 0.5f) * W - 20f;
                bool card = i % 3 == 0;
                l.text = card ? CompassRules.Cardinals[i / 3] : "|";
                l.style.fontSize = i % 6 == 0 ? 15 : card ? 12 : 9; l.style.unityFontStyleAndWeight = i % 6 == 0 ? FontStyle.Bold : FontStyle.Normal;
                l.style.color = i == 0 ? new Color(0.95f, 0.45f, 0.35f) : new Color(0.9f, 0.86f, 0.74f, card ? 1f : 0.45f);
            }
            shown = CompassRules.Visible(all, heading);
            int near = CompassRules.Focus(shown, heading);          // (only the mark in the middle carries its distance, read out under the strip; the rest would clump)
            for (int i = 0; i < marks.Length; i++)
            {
                if (i >= shown.Count) { marks[i].style.display = DisplayStyle.None; continue; }
                var m = shown[i]; float off = CompassRules.Offset(heading, m.bearing);
                marks[i].style.display = DisplayStyle.Flex; marks[i].style.left = (0.5f + off * 0.5f) * W - MarkW / 2f; marks[i].style.opacity = CompassRules.Strength(m.kind, m.metres);
                diamonds[i].style.backgroundColor = Tint[(int)m.kind];
                letters[i].text = CompassRules.Letter(m.kind);
            }
            if (near >= 0) { read.text = CompassRules.Reading(shown[near]); read.style.display = DisplayStyle.Flex; } else read.style.display = DisplayStyle.None;
        }

        public static float CurrentHeading()
        {
            if (Heading != null) return Heading();
            var cam = Camera.main;
            return cam != null ? cam.transform.eulerAngles.y : 0f;
        }

        public void Hide() { if (built && root.parent != null) root.style.display = DisplayStyle.None; }
    }
}
