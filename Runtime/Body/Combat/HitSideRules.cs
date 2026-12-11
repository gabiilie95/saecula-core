namespace Ancient.Combat
{
    // A wound by the side of the blow (ANCIENT_HIT_SIDE; docs/plans/hit-side.md). The owned packs have one wound clip for a blow from a side (DuelRules.SideHit, and the bought pack's RM_get_hit_02 in its place for
    // a man with his sword out), played the same whichever side the blow came from. The editor tool Editor/HitSideBake.cs writes two copies of each into Resources/HitSides: `<stem>_L` for a blow that came from
    // his left (the body is thrown to his right) and `<stem>_R` for one from his right; one of the two is the clip as it was filmed, the other its mirror image, and the tool says which by where the clip takes
    // the hips (NativeFits). Here are the names and that rule, with no engine in them.
    public static class HitSideRules
    {
        public const string Folder = "HitSides";
        public static readonly string[] Sources = { "Hit_Chest", "RM_get_hit_02" };
        public static readonly string[] Stems = { "HitSide_Chest", "HitSide_Rm02" };
        public static readonly string[] All = { "HitSide_Chest_L", "HitSide_Chest_R", "HitSide_Rm02_L", "HitSide_Rm02_R" };

        public static string Name(int source, bool fromLeft) => Stems[source] + (fromLeft ? "_L" : "_R");
        public static bool Is(string clip) => clip != null && clip.StartsWith("HitSide_");

        // The copy of a wound clip for a blow from this side; null for a clip with no copies and for a blow from the front or from behind (they keep their own clips).
        public static string For(string clip, HitDir d)
        {
            if (clip == null || (d != HitDir.FromLeft && d != HitDir.FromRight)) return null;
            int i = System.Array.IndexOf(Sources, clip);
            return i < 0 ? null : Name(i, d == HitDir.FromLeft);
        }

        // The baker's rule. `lateralPeak` is the furthest the clip takes the hips to the side from where they began (humanoid units, positive to the man's right). A blow from his left throws him to his
        // right, so a clip that goes right fits a blow from the left. Under DecideAt the clip has no side of its own (Front): the tool then keeps the filmed clip for the left and says so.
        public const float DecideAt = 0.01f;
        public static HitDir NativeFits(float lateralPeak) => lateralPeak >= DecideAt ? HitDir.FromLeft : lateralPeak <= -DecideAt ? HitDir.FromRight : HitDir.Front;
        public static bool NativeIsLeftCopy(float lateralPeak) => NativeFits(lateralPeak) != HitDir.FromRight;

        // The mirror image of a humanoid curve, by its name: the name of the curve it takes its values from (null: its own) and whether the values change sign. A muscle of a limb is defined mirrored already
        // (Left Arm Down-Up, Right Arm Down-Up), so the pair swaps as it is; a muscle of the trunk or the head that leans or turns to a side (… Left-Right) changes sign; of the root and the hand and foot
        // goals the sideways place (T.x) and the two turns that leave the mirror plane (Q.y, Q.z) change sign.
        public static string MirrorSource(string curve)
        {
            if (curve == null) return null;
            if (curve.StartsWith("Left")) return "Right" + curve.Substring(4);
            if (curve.StartsWith("Right")) return "Left" + curve.Substring(5);
            return null;
        }

        public static bool IsGoalCurve(string curve)
        {
            int n = curve == null ? 0 : curve.Length;
            return n >= 4 && curve[n - 2] == '.' && (curve[n - 3] == 'T' || curve[n - 3] == 'Q') && "xyzw".IndexOf(curve[n - 1]) >= 0;
        }

        public static int MirrorSign(string curve)
        {
            if (curve == null) return 1;
            if (IsGoalCurve(curve))
            {
                char kind = curve[curve.Length - 3], axis = curve[curve.Length - 1];
                return kind == 'T' ? (axis == 'x' ? -1 : 1) : (axis == 'y' || axis == 'z' ? -1 : 1);
            }
            if (MirrorSource(curve) == null && curve.Contains("Left-Right")) return -1;
            return 1;
        }
    }
}
