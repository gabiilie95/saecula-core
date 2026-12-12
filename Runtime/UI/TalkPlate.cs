using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // A conversation plate for either game (shared in Saecula Core since 2026-12-11; drawn like Ancient Empires' StoryTalkView): a framed plate low on the screen in the host's windows layer with the
    // speaker, the words, the answers as buttons (numbered), or one "go on" button, and an optional Skip. It only shows and calls back: the game owns the conversation and its keys, and calls Move / Take
    // for the keyboard and the pad. Element names: talk.plate, talk.who, talk.text, talk.choice.<n>, talk.go, talk.skip.
    public static class TalkPlate
    {
        static VisualElement plate, body;
        static int gen = -1, sel;
        static readonly List<Button> buttons = new List<Button>();
        static readonly List<Action> acts = new List<Action>();
        static Action goAct;
        public static bool IsUp => plate != null && plate.parent != null && plate.style.display == DisplayStyle.Flex;
        public static int Shown;                      // (the tests read it)
        public static int Highlighted => sel;

        static readonly List<bool> live = new List<bool>();

        // Shows one line. `choices` empty: one button `goLabel` calling `onGo`. `onSkip` null: no Skip button. `enabled` (0.17.0, optional): false greys
        // that answer (a failed or unmet dialogue check, Saecula.Core.Dialogue): shown, never highlighted or taken.
        public static void Show(string who, string text, IList<string> choices, Action<int> onChoose, string goLabel, Action onGo, Action onSkip = null, IList<bool> enabled = null)
        {
            var host = UitkHost.Instance ?? UitkHost.Ensure(UitkTheme.Faction);
            if (plate != null && gen != UitkHost.Generation) plate = null;          // (a new host: the old plate went with its tree)
            if (plate == null || plate.parent == null)
            {
                gen = UitkHost.Generation;
                plate = El.Panel("talk.plate");
                plate.style.position = Position.Absolute;
                plate.style.width = 640; plate.style.bottom = 56;
                plate.style.left = Length.Percent(50); plate.style.translate = new Translate(Length.Percent(-50), 0);
                plate.style.paddingLeft = 18; plate.style.paddingRight = 18; plate.style.paddingTop = 12; plate.style.paddingBottom = 12;
                body = El.Box("talk.body");
                plate.Add(body);
                host.Windows.Add(plate);
            }
            if (!IsUp) { UitkHost.PadWanted++; Shown++; }
            plate.style.display = DisplayStyle.Flex; plate.BringToFront();
            Lift(host);

            body.Clear(); buttons.Clear(); acts.Clear(); live.Clear(); goAct = null; sel = 0;
            body.Add(El.Title("talk.who", who ?? ""));
            var t = El.Text("talk.text", text ?? "");
            t.style.whiteSpace = WhiteSpace.Normal; t.style.fontSize = 15; t.style.marginBottom = 10; t.style.marginTop = 4;
            body.Add(t);
            int n = choices != null ? choices.Count : 0;
            for (int k = 0; k < n; k++)
            {
                int index = k;
                Action act = () => onChoose?.Invoke(index);
                bool on = enabled == null || k >= enabled.Count || enabled[k];
                var b = El.Btn("talk.choice." + k, (k + 1) + ".  " + choices[k], act);
                Wrap(b); body.Add(b); buttons.Add(b); acts.Add(act); live.Add(on);
                if (!on) { b.SetEnabled(false); b.style.opacity = 0.55f; }
            }
            var row = El.Row("talk.row"); row.style.justifyContent = Justify.SpaceBetween; row.style.marginTop = 6;
            if (n == 0)
            {
                goAct = onGo;
                var go = El.Btn("talk.go", string.IsNullOrEmpty(goLabel) ? "Continue" : goLabel, () => goAct?.Invoke());
                El.SetOn(go, true); row.Add(go);
            }
            else row.Add(El.Dim("talk.hint", "Choose an answer."));
            if (onSkip != null) row.Add(El.Btn("talk.skip", "Skip", onSkip));
            body.Add(row);
            sel = Math.Max(0, live.IndexOf(true));
            Highlight();
        }

        public static void Hide()
        {
            if (!IsUp) return;
            plate.style.display = DisplayStyle.None;
            UitkHost.PadWanted = Math.Max(0, UitkHost.PadWanted - 1);
            buttons.Clear(); acts.Clear(); live.Clear(); goAct = null;
        }

        // The keyboard or the pad: move the highlight among the answers (+1 down, -1 up), take the highlighted answer (or go on), take answer `k` (0-based).
        public static void Move(int d)
        {
            if (buttons.Count == 0 || !live.Contains(true)) return;
            int n = buttons.Count;
            do sel = ((sel + d) % n + n) % n; while (!live[sel]);
            Highlight();
        }
        public static void Take() { if (buttons.Count > 0) Take(Mathf.Clamp(sel, 0, buttons.Count - 1)); else goAct?.Invoke(); }
        public static void Take(int k) { if (k >= 0 && k < acts.Count && live[k]) acts[k](); }
        public static bool Enabled(int k) => k >= 0 && k < live.Count && live[k];
        public static int Choices => buttons.Count;

        public static void Forget() { plate = null; body = null; buttons.Clear(); acts.Clear(); live.Clear(); goAct = null; }

        static void Highlight() { for (int i = 0; i < buttons.Count; i++) El.SetOn(buttons[i], i == sel); }

        // Stands above a game's dock (UitkHooks.TipFloor), never under it.
        static void Lift(UitkHost host)
        {
            float bottom = 56f;
            if (UitkHooks.TipFloor != null && host != null && host.Root != null && host.Root.panel != null)
            {
                float floor = UitkHooks.TipFloor(host.Root.panel), h = host.Root.panel.visualTree.layout.height;
                if (!float.IsNaN(floor) && h > 0f) bottom = Mathf.Max(56f, h - floor + 12f);
            }
            plate.style.bottom = bottom;
        }

        static void Wrap(Button b)
        {
            b.style.whiteSpace = WhiteSpace.Normal; b.style.unityTextAlign = TextAnchor.MiddleLeft; b.style.height = StyleKeyword.Auto; b.style.minHeight = 30; b.style.marginRight = 0; b.style.fontSize = 13;
        }
    }

}
