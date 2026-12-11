using Ancient.Core;
using UnityEngine;

using Saecula.Core.Settings;
namespace Ancient.Data
{
    // Townsfolk who differ (owner 2026-12-08: "and can we have townsfolk randomness?"; docs/plans/townsfolk-variety.md). The variety (Rts/PersonVariety.cs) already gave the working men and the women their hair,
    // beard, height, skin and dye, and the town's life gave each a temper (TownLife.TemperOf); what was the same for all of them: the build (everyone the one girth), the age (no old people, no young ones), the bearing
    // (the same upright back), the pace off duty (one stroll for the whole town) and how often they fidget. Here, from the person's own number (PersonVariety.Id: what the save and the wire already carry, so the host,
    // a joiner and a loaded game agree and nothing new is saved or sent):
    //   age       young (YoungShare), grown, or old (ElderShare): an old person's hair is grey, his back bent and his walk slower; a young man is beardless more often and walks brisker;
    //   girth     the figure's width and depth as a share of its scale (men 0.93 to 1.09, women 0.94 to 1.07; two draws averaged, so most are near the middle);
    //   grey      the old wear the palette's own grey (LeaderProfile.HairColors[GreyIndex]), shaded as any colour of the palette: the hair, brow and beard materials are cached by colour and a town
    //             holds at most the palette's six (the smoke section `variety` counts them), so a grey of its own, or a blend of his colour, would go over that budget;
    //   stoop     degrees the back is bent forward (old 5 to 10, women 4 to 8; grown 0 to 3.5; young -1.5 to 1, a straight back);
    //   pace      the walk off duty as a share of the town's stroll (old 0.84 to 0.92, grown 0.95 to 1.05, young 1.03 to 1.10): street life, a night out, a visit, an errand, the way home. Never a trip of work,
    //             so the economy's numbers do not move;
    //   restless  how often he fidgets (0.6 to 1.6: the gaps between his idle variants are divided by it). From the unit's number, as the idle picks are (Rts/IdleRoles.cs), not from his looks: two figures
    //             given one number fidget alike (HumanoidBody.Folk);
    //   brows     the bought kit's thick brows on 30% of the men (45% of the old).
    // Cosmetic and local. No engine beyond Mathf and Color: the pure area `townsfolkvariety` runs the rules. ANCIENT_TOWNSFOLK_VARIETY=0: as before (the switch is off in a batch run unless a section turns it on).
    public static class TownsfolkTraits
    {
        public static bool On = Switches.Bool("ANCIENT_TOWNSFOLK_VARIETY", true, false);

        public enum Age : byte { Grown, Young, Old }

        public const float YoungShare = 0.24f, OldShare = 0.14f;
        public const float GirthManMin = 0.93f, GirthManMax = 1.09f, GirthWomanMin = 0.94f, GirthWomanMax = 1.07f;
        public const float BrowsMan = 0.30f, BrowsOld = 0.45f;
        public const float YoungBeardKeep = 0.5f;                  // a young man keeps the beard the variety drew for him half the time
        public const float GaulMoustache = 0.5f;                   // a Gaul drawn with a moustache and no beard wears the long moustache of the bought kit this often (the Dying Gaul's)
        public const int GreyIndex = 5;                       // the grey of LeaderProfile.HairColors (0.7, 0.7, 0.7)

        public struct Folk
        {
            public bool valid;
            public Age age;
            public float girth, stoop, pace;
            public bool grey;                                  // his hair is the palette's grey
            public bool thickBrows, keepBeard, gaulMoustache;
        }

        public static readonly Folk None = new Folk { valid = false, age = Age.Grown, girth = 1f, grey = false, stoop = 0f, pace = 1f };

        // A number in [0, 1) from the person's number and what it is for: an integer hash, the same on every machine.
        public static float U(ulong id, uint salt)
        {
            unchecked
            {
                ulong z = id + 0xD1B54A32D192ED03UL * (salt + 0x51UL);
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                z ^= z >> 31;
                return (uint)(z >> 40) * (1f / 16777216f);
            }
        }

        static float Between(float lo, float hi, float u) => lo + (hi - lo) * u;

        // The person drawn from his number.
        public static Folk Of(ulong id, bool woman)
        {
            var f = new Folk { valid = true };
            float a = U(id, 1);
            f.age = a < OldShare ? Age.Old : a < OldShare + YoungShare ? Age.Young : Age.Grown;
            float g = 0.5f * (U(id, 2) + U(id, 3));
            f.girth = woman ? Between(GirthWomanMin, GirthWomanMax, g) : Between(GirthManMin, GirthManMax, g);
            float s = U(id, 4), p = U(id, 5);
            switch (f.age)
            {
                case Age.Old:
                    f.grey = true;
                    f.stoop = woman ? Between(4f, 8f, s) : Between(5f, 10f, s);
                    f.pace = Between(0.84f, 0.92f, p);
                    break;
                case Age.Young:
                    f.stoop = Between(-1.5f, 1f, s);
                    f.pace = Between(1.03f, 1.10f, p);
                    break;
                default:
                    f.stoop = Between(0f, 3.5f, s);
                    f.pace = Between(0.95f, 1.05f, p);
                    break;
            }
            f.thickBrows = !woman && U(id, 9) < (f.age == Age.Old ? BrowsOld : BrowsMan);
            f.keepBeard = f.age != Age.Young || U(id, 10) < YoungBeardKeep;
            f.gaulMoustache = !woman && U(id, 11) < GaulMoustache;
            return f;
        }

        // How often a figure fidgets, from a number in [0, 1) of the unit's own (IdleRoles.Unit): the gaps between his idle variants are divided by it.
        public static float Restless(float u) => 0.6f + 1.0f * u;

        // A figure of the hub's crowd (Rts/CityCrowds.cs) has no number, only its slot's phase (0 to 20, laid once from the place): its girth from that, so the same slot is always the same figure.
        public static float CrowdGirth(float phase, bool woman)
        {
            ulong id = (ulong)(long)(phase * 100000f) * 2654435761UL + (woman ? 7UL : 3UL);
            float g = 0.5f * (U(id, 2) + U(id, 3));
            return woman ? Between(GirthWomanMin, GirthWomanMax, g) : Between(GirthManMin, GirthManMax, g);
        }
    }
}
