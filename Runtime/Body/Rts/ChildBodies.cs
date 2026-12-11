using Ancient.Core;
using Ancient.Data;
using UnityEngine;

namespace Ancient.Rts
{
    // Children with children's bodies (docs/plans/child-bodies-findings.md). Six bodies, a boy's and a girl's at about five, seven and a half and ten years, baked from the game's two adult bodies on the
    // same bones and weights (tools/blender/equipment/child_bodies.py; Child_Male_5 ... Child_Female_10 beside the adults), so every clip, the foot IK and the clothes fit them as they fit an adult. A file is
    // the child's shape at the ADULT's height: the game scales the figure down to the height of its age, as it always scaled its children, so every length the game holds for a full-size body (the foot IK's
    // reaches, a sole's thickness, the cloth's standoff) stays right. A child is not a new build: `HumanoidBody.build` stays the sex (the woman's rules are a girl's where they should be) and
    // `HumanoidBody.childBand` says which body (0 an adult's); the meshes that are kept one for each build are kept under `HumanoidBody.Shape`, which is the build for an adult.
    // Cosmetic: nothing here is saved or sent, and no dice are thrown.
    public static class ChildBodies
    {
        public const int Bands = 3;

        // The body the next figure is made on (1 five years, 2 seven and a half, 3 ten; 0 an adult): set round a spawn and put back, as UnitFactory.ForceBuild is.
        public static int ForceBand;

        static readonly string[] Suffix = { null, "5", "7", "10" };
        // From tools/blender/equipment/child_bodies_report.json: the height a body is authored for (metres as drawn), the files' height (the adults': the man's, the woman's), and how much the pack's hair is
        // enlarged about the head joint to sit on the file's head (`hair_scale`: the child's skull is nearly an adult's, and the file is the child enlarged).
        public static readonly float[] BandHeight = { 0f, 1.08f, 1.25f, 1.38f };
        static readonly float[] FileHeight = { 1.8196f, 1.7751f };
        static readonly float[,] Hair = { { 1f, 1.6127f, 1.4086f, 1.2814f }, { 1f, 1.5720f, 1.3764f, 1.2554f } };
        // The median stature from four to thirteen years, metres (ATTESTED: the WHO and CDC stature-for-age medians, boys and girls within 2 cm of each other at these ages; one table for both).
        static readonly float[] Stature = { 1.02f, 1.08f, 1.15f, 1.21f, 1.27f, 1.33f, 1.38f, 1.44f, 1.50f, 1.56f };

        // Which body a child of this age is drawn on: four to six the five-year body, six to nine the seven-and-a-half, nine and over the ten (eleven to thirteen are the ten-year body drawn larger:
        // the pack has no adolescent, and a scaled adult at that age reads as a small grown man).
        public static int BandOf(float age) => age < 6f ? 1 : age < 9f ? 2 : 3;

        public static float HeightAt(float age)
        {
            float a = Mathf.Clamp(age, 4f, 13f) - 4f;
            int i = Mathf.Min((int)a, Stature.Length - 2);
            return Mathf.Lerp(Stature[i], Stature[i + 1], a - i);
        }

        // The scale of the whole figure for a child of this age on its band's body (the figure's rider is drawn at HumanoidDress.HeightScale of the file besides).
        public static float Scale(BodyBuild b, float age) => HeightAt(age) / (OnFootHost.DressHeightScale * FileHeight[b == BodyBuild.Female ? 1 : 0]);

        public static string PrefabPath(BodyBuild b, int band) => "Characters/Child_" + (b == BodyBuild.Female ? "Female_" : "Male_") + Suffix[band];
        public static string BuildName(BodyBuild b, int band) => band <= 0 ? (b == BodyBuild.Female ? "female" : "male") : "child_" + (b == BodyBuild.Female ? "female_" : "male_") + Suffix[band];
        // The youngest (the five-year body: four to six) go barefoot, in every people: no sandals are drawn, and the foot's own skin is what stands on the ground (HumanoidBody.Sole).
        public static bool Barefoot(int band) => band == 1;
        public static float HairScale(BodyBuild b, int band) => Hair[b == BodyBuild.Female ? 1 : 0, Mathf.Clamp(band, 0, Bands)];
        // The size of the frame a helmet or a head cloth hangs in (HumanoidDress.headScale: 1 is a head 17.5 cm wide 8 cm under the crown): the adult's own (the man's 1.027, the woman's 1.000, as the dress
        // measures them) times the head's enlargement in the file. No child wears a helmet; the Punic girl's earrings and anything a later look puts on a child's head hang by it.
        public static float HeadScale(BodyBuild b, int band) => (b == BodyBuild.Female ? 1.000f : 1.027f) * HairScale(b, band);

        // The key of the meshes that are made once for each build of body: the build for an adult, a value of its own for each child body (never compared with Male or Female: a key only).
        public static BodyBuild Shape(BodyBuild b, int band) => (BodyBuild)((int)(b == BodyBuild.Female ? BodyBuild.Female : BodyBuild.Male) + 2 * Mathf.Clamp(band, 0, Bands));

        // The band of the body about to be made (HumanoidBody.Create): the forced one. Asking takes it: it holds for ONE body, so a spawn that fails half way cannot leave
        // every later figure a child.
        public static int Take()
        {
            int band = ForceBand > 0 && ForceBand <= Bands ? ForceBand : 0;
            ForceBand = 0;
            return band;
        }

        // A part of a clothes pack is for one body: the man's, the woman's, or one child body ("child_male_5").
        public static bool PartFits(string partBuild, HumanoidBody body)
        {
            if (body.childBand <= 0) return (partBuild == "female") == (body.build == BodyBuild.Female) && (partBuild == null || !partBuild.StartsWith("child_"));
            return partBuild == BuildName(body.build, body.childBand);
        }
    }
}
