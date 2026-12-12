namespace Ancient.Core
{
    // The ground a heel lands on, as the sound layer sees it. A game maps it to its own cue (Ancient Empires: Cue.StepGrass ... StepMud).
    public enum StepGround { Grass, Stone, Wood, Snow, Mud }

    // The footsteps' sums with no engine (Footfalls plays them): which heel counts, how near the middle of the picture a body is, the eight places a
    // company of marchers shares, and which ground the cue is picked for. Moved from Ancient Empires' Audio/Footfalls.cs, the same arithmetic.
    public static class FootfallRules
    {
        public const int Slots = 8;
        public const float HoldSeconds = 0.8f, ConeBase = 16f, ConeGrow = 0.28f;

        static readonly int[] slotId = new int[Slots];
        static readonly float[] slotScore = new float[Slots], slotAt = new float[Slots];

        public static void ResetSlots() { for (int i = 0; i < Slots; i++) { slotId[i] = 0; slotAt[i] = -100f; } }

        // The step phase went from `before` to `now` (both 0..1, going forward): did a heel come down (at 0 or at 0.5)?
        public static bool Crossed(float before, float now) => now < before || (before < 0.5f && now >= 0.5f);

        // `along` is how far in front of the camera (along its line of sight), `perp` how far off that line. Heard when at least a metre in front and within the cone,
        // wider the further along; `score` is how near the middle, 0 (dead centre) to 1 (the edge of the cone).
        public static bool Audible(float along, float perp, out float score)
        {
            score = 1f;
            if (along < 1f) return false;
            float limit = ConeBase + ConeGrow * along;
            if (perp > limit) return false;
            score = perp / limit;
            return true;
        }

        // Gives body `id` a slot, or says no. Returns how many slots are in use (counting this one), or -1. A slot is held for HoldSeconds after the body's last heel; a body that is nearer the middle takes
        // the slot of the one that is furthest from it.
        public static int Claim(int id, float score, float now)
        {
            int free = -1, worst = -1, used = 0;
            float worstScore = -1f;
            for (int i = 0; i < Slots; i++)
            {
                if (slotId[i] == id) { slotScore[i] = score; slotAt[i] = now; return Used(now); }
                bool live = slotId[i] != 0 && now - slotAt[i] < HoldSeconds;
                if (!live) { if (free < 0) free = i; continue; }
                used++;
                if (slotScore[i] > worstScore) { worstScore = slotScore[i]; worst = i; }
            }
            int take = free >= 0 ? free : worst >= 0 && score < worstScore ? worst : -1;
            if (take < 0) return -1;
            slotId[take] = id; slotScore[take] = score; slotAt[take] = now;
            return Used(now);
        }

        public static int Used(float now) { int n = 0; for (int i = 0; i < Slots; i++) if (slotId[i] != 0 && now - slotAt[i] < HoldSeconds) n++; return n; }

        // The choice itself: a bridge's deck is wood, snow covers a road, a road is stone, rain makes mud, otherwise grass.
        public static StepGround PickGround(bool deck, bool snow, bool road, float rain)
        {
            if (deck) return StepGround.Wood;
            if (snow) return StepGround.Snow;
            if (road) return StepGround.Stone;
            return rain > 0.5f ? StepGround.Mud : StepGround.Grass;
        }
    }
}
