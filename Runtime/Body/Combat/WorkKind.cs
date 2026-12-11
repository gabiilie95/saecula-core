namespace Ancient.Combat
{
    // The kind of a work stroke and a villager's trade, out of Combatant so that the body (Rts/HumanoidBody.Work.cs, Rts/TownsfolkClips.cs)
    // reads them without the RTS game's fighter (docs/plans/body-seams.md). Were Combatant.WorkKind and Combatant.Trade; the values are unchanged.
    public enum WorkKind { None, Chop, Mine, Hammer, Forage }

    // (the last four: the work set of Rts/TownsfolkClips.cs, ANCIENT_TF_WORK: a builder on a deck, a digger with the shovel, a quarry mason, an armourer)
    public enum TownTrade : byte { None, Builder, Smith, Kneeler, Digger, Mason, Armourer }
}
