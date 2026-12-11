using UnityEngine;

namespace Ancient.Rts
{
    // The bought kit's chin and brow pieces (Quaternius UBC Source, CC0, bought 2026-12-07; docs/plans/npc-hair-variety.md), as a catalogue the character creator and the
    // variety can both call. Nothing in the game calls these yet but the smoke section `hairstyles2`: BodyVisuals still draws the beard from UnitLook.beard (SetBeard, Full or None),
    // so a caller that sets a beard style must also keep the look from resetting it (a UnitLook field of its own, the creator's job).
    public partial class HumanoidBody
    {
        BeardStyle beardStyle;
        GameObject thickBrows;
        BrowStyle browStyle;

        public BeardStyle CurrentBeardStyle => beardStyle;
        public BrowStyle CurrentBrowStyle => browStyle;

        public static string BeardFile(BeardStyle s) => s switch
        {
            BeardStyle.Full => "Hair_Beard",
            BeardStyle.Moustache => "Hair_Moustache",
            BeardStyle.MuttonChops => "Hair_MuttonChops",
            _ => null,
        };

        public static string HairFileOf(HairStyle s) => HairFile(s);          // (the piece a style draws, for a catalogue or a check)

        // The chin piece: one of the catalogue, in the hair's colour a shade darker (as SetBeard). Hidden, shown and listed as the beard (ShowBeard, BeardObject, HairRenderers).
        public void SetBeardStyle(BeardStyle style, Color color)
        {
            if (foreign) return;
            if (beard != null) Destroy(beard);
            string file = BeardFile(style);
            beard = file != null ? Attach(file, color) : null;
            beardStyle = beard != null ? style : BeardStyle.None;
        }

        // The brows: the body's own, or the thick pair over the hidden own brows, coloured as SetBrows colours the own (the hair's colour, a shade darker).
        public void SetBrowStyle(BrowStyle style, Color hairColor)
        {
            if (foreign) return;
            if (thickBrows != null) Destroy(thickBrows);
            thickBrows = style == BrowStyle.Thick ? Attach("Eyebrows_Thick", hairColor * 0.9f) : null;
            if (thickBrows != null) thickBrows.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (browRenderer != null) browRenderer.enabled = thickBrows == null;
            browStyle = thickBrows != null ? BrowStyle.Thick : BrowStyle.Own;
        }
    }
}
