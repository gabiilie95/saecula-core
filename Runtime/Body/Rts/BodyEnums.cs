namespace Ancient.Rts
{
    // The body's build and hair (drawn by Rts/HumanoidBody.cs; named by the peoples' data files). In a file of their own so that the data layer compiles without the engine (tools/purelogic).
    public enum BodyBuild { Male, Female }
    // The values are saved (the leader's hairStyle) and drawn from the peoples' variety.json by name: new ones only ever go at the end. Balding to PonytailWoman are the Quaternius UBC
    // Source pieces (bought 2026-12-07, CC0; Data/HairStyles2.cs, ANCIENT_HAIR_STYLES2). Dreads, Mohawk, Bob and LongDreads are drawable (the whole catalogue, for the character
    // creator) but no people's variety.json lists them: no ancient people here wore them.
    public enum HairStyle { None, Buzzed, Parted, Long, Buns, BuzzedFemale, Balding, SlickBack, Ponytail, PonytailWoman, Dreads, Mohawk, Bob, LongDreads }

    // The facial hair piece on the chin (HumanoidBody.SetBeardStyle): the full beard (Hair_Beard), the bought kit's moustache mesh (Hair_Moustache) and mutton chops
    // (Hair_MuttonChops). Saved by value: new ones only at the end. The primitive moustache of the dress (HumanoidDress.mustache, UnitLook.mustache) is separate and unchanged.
    public enum BeardStyle { None, Full, Moustache, MuttonChops }

    // The brows: the body's own (Regular on a man, Female on a woman, part of the body file) or the bought kit's thick brows (Eyebrows_Thick, drawn over a hidden body brow).
    public enum BrowStyle { Own, Thick }
}
