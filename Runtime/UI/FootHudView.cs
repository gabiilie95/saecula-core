using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // THE CALM ON-FOOT HUD'S TEXT GROUPS ON UI TOOLKIT (docs/plans/hud-calm.md, docs/plans/ui-toolkit-migration.md): the status line, the backpack line, the weapon-sheathed banner, the controls line, the collapsed army
    // line and the NEXT box of the leader on foot. The old IMGUI drawing of these is gone. Which group is wanted and how strongly is HudCalmRules' (the strengths arrive in `FootHudData.alpha`, one per CalmGroup);
    // this view only places, fills and fades. Names: foot.status, foot.pack, foot.sheathe, foot.keys, foot.chip, foot.advisor (foot.advisor.head, foot.advisor.line.<i>), foot.advisor.compact.
    // Elements never take the pointer. A tick builds nothing but a changed text.
    // Moved from Ancient Empires' Rts/Uitk/FootHudView.cs into Saecula Core 0.26.0 (name, namespace and GUID kept) with HudCalmRules (Runtime/UI/Pure), so Subura's on-foot HUD is the same view; the only
    // game words, the advisor's heading, are `AdvisorHead` (Ancient Empires' by default).
    public struct FootHudData
    {
        public bool show;                      // the leader is on foot and no window stands over the HUD
        public Rect status, pack, sheathe, chip;
        public float advisorTop;
        public string statusText, packText, sheatheText, keysText, chipText;
        public IList<string> hints;            // the advisor's lines ("!" before a warning)
        public int hintsStamp;                 // changes when the words change
        public float[] alpha;                  // by CalmGroup
        public bool calm;                      // false: every group at full strength
    }

    public sealed class FootHudView
    {
        public const string Id = "foothud";
        const int MaxHints = 8;
        VisualElement root, status, pack, sheathe, keysWrap, keysPlate, chip, advisor, compact;
        Label statusL, packL, sheatheL, keysL, chipL, headL, compactL;
        readonly Label[] lines = new Label[MaxHints];
        bool built; int hintsStamp = int.MinValue;
        string statusT, packT, sheatheT, keysT, chipT;
        public string AdvisorHead = "NEXT  (J: journal)";          // the advisor box's heading (set before the first Tick)
        public bool IsShown => built && root.style.display != DisplayStyle.None;
        public VisualElement Root => root;

        static readonly Color Ink = new Color(0.06f, 0.05f, 0.04f, 0.78f);
        static readonly Color Text = new Color(0.93f, 0.9f, 0.8f);

        VisualElement Plate(string name, out Label label, int size, TextAnchor align, bool wrap = false)
        {
            var p = El.Box(name); p.pickingMode = PickingMode.Ignore; p.style.position = Position.Absolute; p.style.backgroundColor = Ink;
            p.style.borderTopLeftRadius = p.style.borderTopRightRadius = p.style.borderBottomLeftRadius = p.style.borderBottomRightRadius = 3;
            p.style.paddingLeft = p.style.paddingRight = 8; p.style.justifyContent = Justify.Center;
            label = El.Text(name + ".text", "", "ae-label"); label.style.fontSize = size; label.style.color = Text; label.style.unityTextAlign = align; label.style.whiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap; label.style.overflow = Overflow.Hidden; label.style.textOverflow = TextOverflow.Ellipsis;
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0;
            p.Add(label); root.Add(p);
            return p;
        }

        void Build()
        {
            var host = UitkHost.Ensure(UitkTheme.Faction);
            root = El.Box("foot.root"); root.pickingMode = PickingMode.Ignore;
            root.style.position = Position.Absolute; root.style.left = 0; root.style.right = 0; root.style.top = 0; root.style.bottom = 0;
            status = Plate("foot.status", out statusL, 12, TextAnchor.MiddleLeft);
            pack = Plate("foot.pack", out packL, 14, TextAnchor.MiddleLeft); pack.style.backgroundColor = new Color(0, 0, 0, 0);
            sheathe = Plate("foot.sheathe", out sheatheL, 14, TextAnchor.MiddleLeft); sheatheL.style.unityFontStyleAndWeight = FontStyle.Bold;
            chip = Plate("foot.chip", out chipL, 11, TextAnchor.MiddleLeft);
            compact = Plate("foot.advisor.compact", out compactL, 12, TextAnchor.MiddleLeft);
            keysWrap = El.Box("foot.keys.wrap"); keysWrap.pickingMode = PickingMode.Ignore; keysWrap.style.position = Position.Absolute; keysWrap.style.left = 170; keysWrap.style.right = 170; keysWrap.style.bottom = 6; keysWrap.style.alignItems = Align.Center;
            keysPlate = El.Box("foot.keys"); keysPlate.pickingMode = PickingMode.Ignore; keysPlate.style.backgroundColor = Ink; keysPlate.style.paddingLeft = keysPlate.style.paddingRight = 10; keysPlate.style.paddingTop = keysPlate.style.paddingBottom = 3;
            keysPlate.style.borderTopLeftRadius = keysPlate.style.borderTopRightRadius = keysPlate.style.borderBottomLeftRadius = keysPlate.style.borderBottomRightRadius = 3;
            keysL = El.Text("foot.keys.text", "", "ae-label"); keysL.style.fontSize = 11; keysL.style.color = Text; keysL.style.unityTextAlign = TextAnchor.MiddleCenter; keysL.style.whiteSpace = WhiteSpace.Normal;
            keysPlate.Add(keysL); keysWrap.Add(keysPlate); root.Add(keysWrap);
            advisor = El.Box("foot.advisor"); advisor.pickingMode = PickingMode.Ignore; advisor.style.position = Position.Absolute; advisor.style.left = 10; advisor.style.width = 330; advisor.style.backgroundColor = new Color(0.08f, 0.06f, 0.04f, 0.9f);
            advisor.style.paddingLeft = advisor.style.paddingRight = 12; advisor.style.paddingTop = 5; advisor.style.paddingBottom = 6;
            advisor.style.borderTopLeftRadius = advisor.style.borderTopRightRadius = advisor.style.borderBottomLeftRadius = advisor.style.borderBottomRightRadius = 4;
            headL = El.Section("foot.advisor.head", AdvisorHead); headL.style.fontSize = 12; headL.style.marginBottom = 3; advisor.Add(headL);
            for (int i = 0; i < MaxHints; i++)
            {
                var l = El.Text("foot.advisor.line." + i, "", "ae-label"); l.style.fontSize = 12; l.style.whiteSpace = WhiteSpace.Normal; l.style.color = Text; l.style.marginBottom = 3; l.style.display = DisplayStyle.None;
                lines[i] = l; advisor.Add(l);
            }
            root.Add(advisor);
            host.Chrome.Add(root);
            built = true;
        }

        static void Place(VisualElement e, Rect r, float alpha)
        {
            bool on = alpha >= HudCalmRules.Visible_Min;
            e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) return;
            e.style.left = r.x; e.style.top = r.y; e.style.width = r.width; e.style.height = r.height; e.style.opacity = alpha;
        }

        static void Set(Label l, ref string cache, string text) { text = text ?? ""; if (!ReferenceEquals(text, cache) && text != cache) { cache = text; l.text = text; } }

        public void Tick(in FootHudData d)
        {
            if (!d.show) { Hide(); return; }
            if (!built) Build();
            root.style.display = DisplayStyle.Flex;
            bool calmOn = d.calm; float[] calmA = d.alpha;          // (a local function cannot read an `in` parameter)
            float A(CalmGroup g) => calmOn && calmA != null ? calmA[(int)g] : 1f;
            Set(statusL, ref statusT, d.statusText); Place(status, d.status, string.IsNullOrEmpty(d.statusText) ? 0f : A(CalmGroup.Status));
            Set(packL, ref packT, d.packText); Place(pack, d.pack, A(CalmGroup.Pack));
            Set(sheatheL, ref sheatheT, d.sheatheText); Place(sheathe, d.sheathe, string.IsNullOrEmpty(d.sheatheText) ? 0f : A(CalmGroup.Sheathe));
            Set(keysL, ref keysT, d.keysText);
            float ka = A(CalmGroup.Keys); bool kon = ka >= HudCalmRules.Visible_Min && !string.IsNullOrEmpty(d.keysText);
            keysWrap.style.display = kon ? DisplayStyle.Flex : DisplayStyle.None; keysWrap.style.opacity = ka;
            float oa = A(CalmGroup.Orders);
            Set(chipL, ref chipT, d.chipText); Place(chip, d.chip, d.calm && !string.IsNullOrEmpty(d.chipText) ? 1f - oa : 0f);
            TickAdvisor(d);
        }

        void TickAdvisor(in FootHudData d)
        {
            int n = d.hints != null ? System.Math.Min(d.hints.Count, MaxHints) : 0;
            float aa = d.calm && d.alpha != null ? d.alpha[(int)CalmGroup.Advisor] : 1f;
            if (n == 0) { advisor.style.display = DisplayStyle.None; compact.style.display = DisplayStyle.None; return; }
            if (d.hintsStamp != hintsStamp)
            {
                hintsStamp = d.hintsStamp;
                for (int i = 0; i < MaxHints; i++)
                {
                    var l = lines[i];
                    if (i >= n) { l.style.display = DisplayStyle.None; continue; }
                    string h = d.hints[i]; bool warn = h.StartsWith("!");
                    l.text = warn ? h.Substring(1).TrimStart() : "- " + h;
                    l.style.color = warn ? new Color(1f, 0.55f, 0.45f) : Text; l.style.display = DisplayStyle.Flex;
                }
                string first = d.hints[0]; if (first.StartsWith("!")) first = first.Substring(1).TrimStart();
                compactL.text = "NEXT: " + first;
            }
            bool full = aa >= HudCalmRules.Visible_Min;
            advisor.style.display = full ? DisplayStyle.Flex : DisplayStyle.None;
            if (full) { advisor.style.top = d.advisorTop; advisor.style.opacity = aa; }
            float ca = d.calm ? 1f - aa : 0f;
            bool con = ca >= HudCalmRules.Visible_Min;
            compact.style.display = con ? DisplayStyle.Flex : DisplayStyle.None;
            if (con) { compact.style.left = 10; compact.style.top = d.advisorTop; compact.style.width = 330; compact.style.height = 22; compact.style.opacity = ca * 0.9f; }
        }

        public void Hide() { if (built) root.style.display = DisplayStyle.None; }
    }
}
