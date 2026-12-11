using Ancient.Core;
using Ancient.Data;
using Ancient.Rts;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Combat
{
    // The sword move set of the UAL2 library as an optional second set (docs/plans/ual2-round2-findings.md): three stances the leader cycles through with a key, each a chain of the library's blows with their
    // `_Rec` recoveries: Light A to D (faster, weaker, four blows), Regular A to C (the game's three), Heavy A to D (slower, stronger, four). `Tuned` is the first stop of the cycle and the default:
    // the tuned moves of MoveSet, untouched. Off unless ANCIENT_UAL2_SWORDSET=1 (and ANCIENT_UAL2 is not 0): the key does nothing and every table below is never built, so the game is as it was.
    // The numbers come from the existing sword moves (MoveSet.Chain(Sword): damage, knock, reach, recovery, the show of the contact), scaled by the stance, with the timing from the clips: the anticipation is the
    // clip's own raise from its window's start to its blow (the lab ual2sword and Dev/Ual2SwordProbe measure them, the table below holds the figures, the smoke section ual2c compares), stretched by the stance
    // within the stance's bounds. Hit resolution, the stamina bar, the chain's rhythm and the wire are the game's own (a blow still lands at its contact on the same timer; a stance blow costs the light
    // blow's wind times its damage share).
    public static class Ual2Sword
    {
        public static bool On = Switches.Raw("ANCIENT_UAL2_SWORDSET") == "1";
        public enum Stance { Tuned, Light, Regular, Heavy }
        public static Stance Current = Stance.Tuned;                               // not saved: every game starts on the tuned set
        public static KeyCode CycleKey = KeyCode.Z;                                // with Ctrl held: plain Z is the walk key

        // One blow's clip, its recovery clip (null for the last), and the clip's window measured on a bare body: where the raise begins, the blade's contact, where the follow-through ends (fractions of the clip).
        public struct ClipBlow { public string clip, rec; public float from, contact, to; public ClipBlow(string c, string r, float f, float k, float t) { clip = c; rec = r; from = f; contact = k; to = t; } }

        public static readonly ClipBlow[] LightClips =
        {
            new ClipBlow("Sword_Light_A", "Sword_Light_A_Rec", 0.045f, 0.477f, 1.000f), new ClipBlow("Sword_Light_B", "Sword_Light_B_Rec", 0.346f, 0.558f, 1.000f),
            new ClipBlow("Sword_Light_C", "Sword_Light_C_Rec", 0.423f, 0.529f, 0.779f), new ClipBlow("Sword_Light_D", null, 0.090f, 0.155f, 0.205f),
        };
        public static readonly ClipBlow[] RegularClips =
        {
            new ClipBlow("Sword_Regular_A", "Sword_Regular_A_Rec", 0.346f, 0.558f, 0.750f), new ClipBlow("Sword_Regular_B", "Sword_Regular_B_Rec", 0.313f, 0.484f, 0.672f),
            new ClipBlow("Sword_Regular_C", null, 0.283f, 0.321f, 0.396f),
        };
        public static readonly ClipBlow[] HeavyClips =
        {
            new ClipBlow("Sword_Heavy_A", "Sword_Heavy_A_Rec", 0.455f, 0.534f, 0.830f), new ClipBlow("Sword_Heavy_B", "Sword_Heavy_B_Rec", 0.333f, 0.783f, 1.000f),
            new ClipBlow("Sword_Heavy_C", "Sword_Heavy_C_Rec", 0.524f, 0.750f, 0.940f), new ClipBlow("Sword_Heavy_D", null, 0.207f, 0.261f, 0.289f),
        };

        // What a stance does to the sword's moves (the tuned set is 1 everywhere): the anticipation is the clip's raise times aK within aMin..aMax; the recovery the move's times rK; the damage, the knock, the
        // step and the show of the contact times dmg, knock, lunge, show; the reach adds `reach` metres; the last blow of a chain staggers `stagger` seconds; `lightBlows` of the chain
        // are light blows (their tell is kept short by MeleeFeel.LightAnticipationMax).
        struct StanceTune { public float aK, aMin, aMax, rK, dmg, knock, lunge, show, reach, stagger; public int lightBlows; }
        static readonly StanceTune LightTune = new StanceTune { aK = 0.7f, aMin = 0.10f, aMax = 0.14f, rK = 0.80f, dmg = 0.72f, knock = 0.80f, lunge = 0.9f, show = 0.8f, reach = 0f, stagger = 0f, lightBlows = 4 };
        static readonly StanceTune RegularTune = new StanceTune { aK = 1.4f, aMin = 0.15f, aMax = 0.22f, rK = 1.0f, dmg = 1.0f, knock = 1.0f, lunge = 1.0f, show = 1.0f, reach = 0f, stagger = 0f, lightBlows = 2 };
        static readonly StanceTune HeavyTune = new StanceTune { aK = 2.2f, aMin = 0.30f, aMax = 0.40f, rK = 1.3f, dmg = 1.45f, knock = 1.3f, lunge = 1.2f, show = 1.3f, reach = 0.1f, stagger = 0.5f, lightBlows = 0 };
        public const float MinThrough = 0.30f;                                    // the follow-through of a clip is played over at least this much of it (a blow with a short follow-through and a long tail would crawl)

        static Move[] light, regular, heavy;
        static Vector3[][] windows;                                               // by stance index - 1, then blow

        public static ClipBlow[] ClipsOf(Stance s) => s == Stance.Light ? LightClips : s == Stance.Regular ? RegularClips : s == Stance.Heavy ? HeavyClips : null;
        public static int ChainLengthOf(Stance s) { var c = ClipsOf(s); return c != null ? c.Length : 0; }
        static StanceTune TuneOf(Stance s) => s == Stance.Light ? LightTune : s == Stance.Heavy ? HeavyTune : RegularTune;

        // Every clip of the three chains and their recoveries (listed in every body's action layers when the set is on: HumanoidBody.ActionClips).
        public static string[] AllClips()
        {
            var l = new System.Collections.Generic.List<string>();
            foreach (var set in new[] { LightClips, RegularClips, HeavyClips }) foreach (var b in set) { l.Add(b.clip); if (b.rec != null) l.Add(b.rec); }
            return l.ToArray();
        }

        public static bool IsSwordKind(WeaponKind k) => k == WeaponKind.Gladius || k == WeaponKind.LongSword || k == WeaponKind.CelticSword || k == WeaponKind.Falcata;

        // Is a stance's chain in play for this weapon in hand?
        public static bool Active(WeaponKind weapon) => On && Ual2Clips.On && Current != Stance.Tuned && IsSwordKind(weapon);

        // The chain's length for the weapon (0: the game's own, ComboChain.Count).
        public static int ChainLength(WeaponKind weapon) => Active(weapon) ? ChainLengthOf(Current) : 0;

        // The stamina of a blow of the stance, as a multiple of the light blow's wind: its damage share (a quick weak blow costs less, a slow heavy one more). 1 when not in play.
        public static float CostMult(WeaponKind weapon) => Active(weapon) ? TuneOf(Current).dmg : 1f;

        // The blow `index` of the stance's chain; null when the stance is not in play (the caller keeps the tuned move) or its clip is missing.
        public static Move Blow(WeaponKind weapon, int index)
        {
            if (!Active(weapon)) return null;
            Build();
            var set = Current == Stance.Light ? light : Current == Stance.Regular ? regular : heavy;
            if (set == null) return null;
            return set[Mathf.Clamp(index, 0, set.Length - 1)];
        }

        // The window of a clip of the set (BodyVisuals.BlowWindow), the follow-through given its least length.
        public static bool TryWindow(string clip, out Vector3 w)
        {
            w = default;
            if (!On || !Ual2Clips.On || clip == null || !clip.StartsWith("Sword_L") && !clip.StartsWith("Sword_R") && !clip.StartsWith("Sword_H")) return false;
            foreach (var set in new[] { LightClips, RegularClips, HeavyClips })
                foreach (var b in set)
                    if (b.clip == clip) { w = WindowOf(b); return true; }
            return false;
        }

        public static Vector3 WindowOf(in ClipBlow b)
        {
            var c = HumanoidBody.Clip(b.clip);
            float len = c != null ? c.length : 1f;
            return new Vector3(b.from, b.contact, Mathf.Min(1f, Mathf.Max(b.to, b.contact + MinThrough / len)));
        }

        // The natural seconds of a clip's raise (its window's start to its blow): what the anticipation is made from.
        public static float RaiseSeconds(in ClipBlow b) { var c = HumanoidBody.Clip(b.clip); return c != null ? (b.contact - b.from) * c.length : 0f; }

        // The anticipation of blow `b` in stance `s`, and its recovery for the base move's `r`.
        public static float AnticipationOf(Stance s, in ClipBlow b) { var t = TuneOf(s); return Mathf.Clamp(RaiseSeconds(b) * t.aK, t.aMin, t.aMax); }

        static void Build()
        {
            if (light != null) return;
            light = BuildSet(Stance.Light); regular = BuildSet(Stance.Regular); heavy = BuildSet(Stance.Heavy);
        }

        // The tuned sword's three moves are the base: a chain of three takes them as they are; a chain of four takes the first, the second, the second again a seventh harder, and the finisher.
        static int BaseIndex(int i, int n) => n == 4 ? (i == 0 ? 0 : i <= 2 ? 1 : 2) : i;
        static Move[] BuildSet(Stance s)
        {
            var clips = ClipsOf(s); var t = TuneOf(s);
            var chain = MoveSet.Chain(WeaponClass.Sword);
            var set = new Move[clips.Length];
            for (int i = 0; i < clips.Length; i++)
            {
                if (HumanoidBody.Clip(clips[i].clip) == null) return null;
                var b = chain[BaseIndex(i, clips.Length)];
                var m = b.Copy();
                m.name = "ual2" + s.ToString().ToLowerInvariant() + (char)('a' + i);
                m.clip = clips[i].clip; m.recClip = clips[i].rec; m.keyed = false; m.twoHanded = false; m.thrust = false; m.signature = null; m.second = null; m.flavour = Flavour.None; m.leftArm = false;
                m.a = AnticipationOf(s, clips[i]); m.aMax = Mathf.Max(m.a, t.aMax);
                m.r = Mathf.Max(0.2f, b.r * t.rK);
                m.poseFrom = 0.35f; m.easeIn = -1f; m.easeOut = -1f;
                float mid = clips.Length == 4 && i == 2 ? 1.15f : 1f;
                m.damage = b.damage * t.dmg * mid; m.knock = b.knock * t.knock * mid;
                m.reachAdd += t.reach; m.lunge *= t.lunge;
                m.freeze *= t.show; m.kick *= t.show; m.punch *= t.show; m.shake *= t.show;
                m.stagger = i == clips.Length - 1 ? t.stagger : 0f;
                m.light = i < t.lightBlows;
                set[i] = m;
            }
            return set;
        }

        public static string StanceName(Stance s) => s == Stance.Light ? "Light stance" : s == Stance.Regular ? "Regular stance" : s == Stance.Heavy ? "Heavy stance" : "Tuned blows";

        // The key: the next stop of Tuned, Light, Regular, Heavy and round again (only when the set is on).
        public static Stance Cycle()
        {
            if (!On || !Ual2Clips.On) return Current = Stance.Tuned;
            Current = (Stance)(((int)Current + 1) % 4);
            return Current;
        }

        public static void ResetForTests() { light = regular = heavy = null; Current = Stance.Tuned; }
    }
}
