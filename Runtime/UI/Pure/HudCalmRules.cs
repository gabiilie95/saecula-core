using System;

namespace Ancient.Rts
{
    // THE CALM ON-FOOT HUD (owner, 2026-12-01: "3rd person UI is super busy"): which parts of the on-foot interface are shown now and how strongly. No engine in it: the glue (Rts/RtsHud.Calm.cs) gathers the facts,
    // this file says which group is wanted and how fast the fade runs. The ideas are the usual ones of third-person action and RPG HUDs: show a thing when it is news or when it is wanted, let it fade a few seconds later,
    // keep the standing state small, and keep the whole HUD one key away (Home, Caps Lock, F1).
    // Moved from Ancient Empires' Rts/HudCalmRules.cs into Saecula Core 0.26.0 (name, namespace and GUID kept) with FootHudView.
    public enum CalmGroup { Keys = 0, Pack = 1, Sheathe = 2, Status = 3, Orders = 4, Advisor = 5, Corner = 6, Slots = 7 }

    public struct CalmFacts
    {
        public float now;                       // seconds (unscaled)
        public float sinceStart;                // seconds since the leader's walk began (a match, or a return from the overview)
        public bool full;                       // Home pressed: the whole HUD, as before
        public bool help;                       // the F1 controls window is open
        public bool fight;                      // the leader was hurt a moment ago, or his army is in an attack
        public bool mouseFree, ringOpen, menuOpen, placing;
        public int army;                        // the men an order reaches
        public float lastOrder, packChange, sheatheChange, statusChange, hintChange;          // when each last happened (-999 never)
        public bool sheathed;
        public float packFill;                  // 0..1 of the backpack's room
    }

    public static class HudCalmRules
    {
        public const float KeysIntro = 25f, StatusIntro = 8f, AdvisorIntro = 12f;      // shown for the first seconds of a walk so a new player sees the way
        public const float PackHold = 5f, SheatheHold = 4f, StatusHold = 6f, OrdersHold = 8f, AdvisorHold = 9f, SlotsHold = 4f;
        public const float PackWarn = 0.9f;                                                   // a nearly full pack stays in view: the next pickup would be lost
        public const float DimCorner = 0.55f, DimSlots = 0.6f;                                  // the standing parts are dimmed, not removed
        public const float FadeSeconds = 0.25f;

        static bool Recent(float now, float at, float hold) => now - at < hold;

        // The strength the group is wanted at: 1 shown, 0 gone, between for the dimmed groups.
        public static float Target(CalmGroup g, in CalmFacts f)
        {
            if (f.full) return 1f;
            switch (g)
            {
                case CalmGroup.Keys: return f.help || f.sinceStart < KeysIntro ? 1f : 0f;
                case CalmGroup.Pack: return Recent(f.now, f.packChange, PackHold) || f.packFill >= PackWarn ? 1f : 0f;
                case CalmGroup.Sheathe: return Recent(f.now, f.sheatheChange, SheatheHold) || (f.sheathed && f.fight) ? 1f : 0f;
                case CalmGroup.Status: return Recent(f.now, f.statusChange, StatusHold) || f.sinceStart < StatusIntro ? 1f : 0f;
                case CalmGroup.Orders:
                    if (f.mouseFree || f.ringOpen || f.menuOpen || f.placing) return 1f;
                    if (f.army <= 0) return 0f;
                    return f.fight || f.sinceStart < KeysIntro || Recent(f.now, f.lastOrder, OrdersHold) ? 1f : 0f;
                case CalmGroup.Advisor: return Recent(f.now, f.hintChange, AdvisorHold) || f.sinceStart < AdvisorIntro ? 1f : 0f;
                case CalmGroup.Corner: return f.fight || Recent(f.now, f.lastOrder, SlotsHold) ? 1f : DimCorner;
                case CalmGroup.Slots: return f.fight || Recent(f.now, f.lastOrder, SlotsHold) ? 1f : DimSlots;
            }
            return 1f;
        }

        // One step of the fade: a full change takes FadeSeconds; a thing coming in is as quick as one going out.
        public static float Step(float cur, float target, float dt)
        {
            float d = dt / FadeSeconds;
            if (cur < target) return Math.Min(target, cur + d);
            return Math.Max(target, cur - d);
        }

        // A group this faint is not drawn at all (nothing to click, no cost).
        public const float Visible_Min = 0.02f;
        public static bool Visible(float alpha) => alpha >= Visible_Min;
    }
}
