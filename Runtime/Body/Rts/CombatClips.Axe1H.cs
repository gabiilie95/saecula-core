namespace Ancient.Rts
{
    // The legs of the leader's one-handed axe style (Combat/Axe1HStyle.cs, ANCIENT_LEADER_AXE1H, on by default): the axe pack's stance and its ring of four steps (ahead, right, back, left: the loops
    // the two-handed style's axe set plays, Rts/CombatClips.TwoHand.cs) with their lurch given back (CombatClips.Lurch.cs), under a shield on the left arm. No block loop: the board is the guard
    // (HumanoidBody.Guard, placed as the side-on sword set places it: HumanoidBody.SwordSide). Up to 2.2 m/s; above it his own legs take over.
    public static partial class CombatClips
    {
        // (the same four loops as the two-handed style's axe set, in their own fields: the order two files' static fields run in is not fixed)
        static readonly Dir AhFwd = new Dir("Axe_WalkFwd", 1f, 1.05f, 0.25f), AhBack = new Dir("Axe_WalkBack", 178f, 0.95f, 0.23f);
        static readonly Dir AhRight = new Dir("Axe_WalkRight", 89f, 1.11f, 0.22f), AhLeft = new Dir("Axe_WalkLeft", -90f, 1.00f, 0.27f);

        public static readonly LocoSet Axe1H = new LocoSet
        {
            family = CombatFamily.Axe, idle = "Axe_Idle", directional = true, walkPace = 1.0f, maxSpeed = 2.2f, maxCadence = 2.0f, lurch = true,
            walk = new[] { AhFwd, AhRight, AhBack, AhLeft },
        };
        public static bool IsAxe1H(LocoSet s) => s != null && s == Axe1H;
    }
}
