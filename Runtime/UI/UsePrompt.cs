using UnityEngine;
using UnityEngine.UIElements;

namespace Ancient.Rts
{
    // The on-foot prompt for either game (Saecula Core 0.25.0): one line low in the middle of the screen, on the host's chrome layer, saying what the use key or Space does here ("E: talk to Opimia",
    // "Space: vault over"). It only shows text: the game picks the line (Interactable.Line, OnFootTraverser.Prompt) and calls Show every frame (null or empty hides it). Element name: use.prompt.
    public static class UsePrompt
    {
        static Label label;
        static int gen = -1;
        public static string Text => IsUp ? label.text : null;
        public static bool IsUp => label != null && label.parent != null && label.style.display == DisplayStyle.Flex;
        public static float Bottom = 90f;          // pixels from the screen's foot (above a conversation plate's place)

        public static void Show(string text)
        {
            bool want = !string.IsNullOrEmpty(text);
            if (!want && label == null) return;
            var host = UitkHost.Instance ?? UitkHost.Ensure(UitkTheme.Faction);
            if (label != null && gen != UitkHost.Generation) label = null;          // (a new host: the old label went with its tree)
            if (label == null || label.parent == null)
            {
                gen = UitkHost.Generation;
                label = El.Title("use.prompt", "");
                label.style.position = Position.Absolute; label.style.bottom = Bottom;
                label.style.left = Length.Percent(50); label.style.translate = new Translate(Length.Percent(-50), 0);
                label.pickingMode = PickingMode.Ignore;
                host.Chrome.Add(label);
            }
            if (want && label.text != text) label.text = text;
            label.style.display = want ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public static void Hide() => Show(null);
    }
}
