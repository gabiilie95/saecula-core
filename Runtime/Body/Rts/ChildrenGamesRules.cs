using Ancient.Data;
using UnityEngine;

namespace Ancient.Rts
{
    // The children's games and which toy goes with which (docs/plans/town-creatures-findings.md sections 2 and 7; no engine in this file, so tools/purelogic checks it). The clips are Play_Clips.fbx's seven loops, the toys
    // Props/Play.fbx's twelve pieces. A game is picked once for a child, from the people, the age, the sex and the child's own number (never a dice, so a joiner sees the same child at the same game).
    //   hoop, knucklebones, ball: Rome and the Greeks first, the others too · tag and hide everywhere · the doll (girls under nine) and the rattle (the little ones) · a toy cart or horse pulled along (the youngest boys and girls).
    public static class ChildrenGamesRules
    {
        public enum Game { None, Hoop, Knucklebones, Ball, Tag, Hide, Doll, Rattle, Cart, Horse }

        public static readonly string[] Clips = { "Play_Hoop", "Play_Knucklebones", "Play_Ball", "Play_Tag", "Play_Hide", "Play_Doll", "Play_Rattle" };
        public static bool IsClip(string clip) => System.Array.IndexOf(Clips, clip) >= 0;

        // The loop a game plays (null: the game is only a toy pulled along while the child walks).
        public static string ClipOf(Game g)
        {
            switch (g)
            {
                case Game.Hoop: return "Play_Hoop";
                case Game.Knucklebones: return "Play_Knucklebones";
                case Game.Ball: return "Play_Ball";
                case Game.Tag: return "Play_Tag";
                case Game.Hide: return "Play_Hide";
                case Game.Doll: return "Play_Doll";
                case Game.Rattle: return "Play_Rattle";
                default: return null;
            }
        }

        // Does the game run (the hoop, tag) or is it played standing or sitting still?
        public static bool OnTheMove(Game g) => g == Game.Hoop || g == Game.Tag || g == Game.Cart || g == Game.Horse;

        public static string DollOf(FactionId people) => people == FactionId.Rome ? "Doll_Rome" : people == FactionId.Greeks ? "Doll_Greek" : "Doll_Rag";
        public static string RattleOf(FactionId people) => people == FactionId.Celts || people == FactionId.Dacians ? "Rattle_Bird" : "Rattle_Pig";

        // The toys a game shows (EnvArt group "Play"), by name.
        public static string[] ToysOf(Game g, FactionId people)
        {
            switch (g)
            {
                case Game.Hoop: return new[] { "Hoop", "Hoop_Stick" };
                case Game.Knucklebones: return new[] { "Knucklebones", "Knucklebones_Hand" };
                case Game.Ball: return new[] { "Ball" };
                case Game.Doll: return new[] { DollOf(people) };
                case Game.Rattle: return new[] { RattleOf(people) };
                case Game.Cart: return new[] { "ToyCart" };
                case Game.Horse: return new[] { "ToyHorse" };
                default: return new string[0];
            }
        }

        // The game for a child. `h` is the child's own number. Children of four and five have the doll or the rattle, or a toy to pull; from six the hoop, the bones, the ball, tag and hide.
        public static Game Pick(FactionId people, float age, bool female, uint h)
        {
            uint a = h % 100u;
            if (age < 6f)
            {
                if (a < 30) return female ? Game.Doll : Game.Rattle;
                if (a < 55) return Game.Rattle;
                if (a < 80) return female ? Game.Cart : Game.Horse;
                return Game.Hide;
            }
            if (age < 9f && female && a < 22) return Game.Doll;
            if (age < 9f && a >= 90) return female ? Game.Cart : Game.Horse;
            bool classical = people == FactionId.Rome || people == FactionId.Greeks;
            uint b = (h / 100u) % 100u;
            if (classical) return b < 28 ? Game.Hoop : b < 50 ? Game.Knucklebones : b < 68 ? Game.Ball : b < 84 ? Game.Tag : Game.Hide;
            return b < 14 ? Game.Hoop : b < 32 ? Game.Knucklebones : b < 46 ? Game.Ball : b < 76 ? Game.Tag : Game.Hide;
        }

        // The hoop is made for a child of 1.2 m; the smallest bodies take a smaller one (a share of the piece's size).
        public static float HoopScale(float childScale) => Mathf.Clamp(childScale / 0.66f, 0.7f, 1.1f);

        // Seconds a child stays at a game that is played standing or sitting (the hoop and tag go with the running).
        public static float Linger(Game g, uint h)
        {
            if (OnTheMove(g)) return 0f;
            return 7f + (h % 7u);
        }

        // The ball's flight in the clips: thrown at frame 30 of 30 a second, caught at frame 5 of the partner's loop, which runs half a loop (1.5 s) behind: the flight takes 20 frames.
        public const float ThrowAt = 1.0f, FlightFor = 20f / 30f, LoopSeconds = 3f, PartnerLag = 1.5f;

        // Where the ball is on its way from A's hand to B's: a height above the straight line (a hump of 0.5 m).
        public static float Arc(float t01) => 4f * 0.5f * t01 * (1f - t01);
    }
}
