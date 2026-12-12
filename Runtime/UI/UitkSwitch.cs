using Saecula.Core.Settings;

namespace Ancient.Rts
{
    // The UI Toolkit migration's switches (docs/plans/ui-toolkit-migration.md, section 4.2). `Master` is ANCIENT_UITK; every screen also has its own ANCIENT_UITK_<ID> (a Dev row each, docs/DEBUG_MENU.md).
    // On in play AND in the batch tests since 2026-11-29 (step 1 of docs/plans/imgui-removal.md: the old IMGUI windows are being deleted, so the tests must run the screens that stay).
    // A screen asks `UitkSwitch.On("gear")`: false draws the IMGUI path as before. (Master off: every screen is IMGUI again.)
    public static class UitkSwitch
    {
        public static bool Master = Switches.Bool("ANCIENT_UITK", true, true);          // (the developer menu moves it at once)

        // A test or the developer menu: set a screen's switch by hand (null: back to what the environment says).
        static readonly System.Collections.Generic.Dictionary<string, bool> forced = new System.Collections.Generic.Dictionary<string, bool>();
        public static void Force(string id, bool? on) { if (on.HasValue) forced[id] = on.Value; else forced.Remove(id); }

        public static bool On(string id)
        {
            if (!Master) return false;
            if (forced.TryGetValue(id, out bool f)) return f;
            return Switches.Bool(Key(id), true, false);
        }

        // Each screen's switch by its full name (spelled out so the registry check finds every one read; a new screen adds its line and its Dev row).
        static string Key(string id)
        {
            switch (id)
            {
                case "gear": return "ANCIENT_UITK_GEAR";
                case "skills": return "ANCIENT_UITK_SKILLS";
                case "townlens": return "ANCIENT_UITK_TOWNLENS";
                case "menu": return "ANCIENT_UITK_MENU";
                case "campmap": return "ANCIENT_UITK_CAMPMAP";
                default: return "ANCIENT_UITK_" + id.ToUpperInvariant();
            }
        }
    }
}
