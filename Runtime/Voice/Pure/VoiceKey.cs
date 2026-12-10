// The name of a spoken line's clip, the same in both games: FNV-1a (32 bit) of "who|text" after trimming and folding runs of white
// space to one space, as 8 lower-case hex digits. A line whose words change gets a new key, so it simply has no clip until it is
// voiced again (the subtitle carries it) and no list has to be kept in step. Identical to Ancient Empires' StoryVoiceKey (its story
// clips keep their names); Tools~/voices/voice_gen.py computes it the same way. Engine-free.
using System.Text;

namespace Saecula.Core.Voice
{
    public static class VoiceKey
    {
        public const string Narrator = "narrator";          // the speaker of a line with no "who"

        public static string Fold(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var b = new StringBuilder(s.Length); bool gap = false;
            foreach (char c in s.Trim())
            {
                if (char.IsWhiteSpace(c)) { gap = true; continue; }
                if (gap && b.Length > 0) b.Append(' ');
                gap = false; b.Append(c);
            }
            return b.ToString();
        }

        public static string Key(string who, string text)
        {
            uint h = 2166136261u;
            foreach (byte x in Encoding.UTF8.GetBytes(Fold(who) + "|" + Fold(text))) { h ^= x; h *= 16777619u; }
            return h.ToString("x8");
        }

        public static string Speaker(string who) { string w = Fold(who); return w.Length == 0 ? Narrator : w; }
    }
}
