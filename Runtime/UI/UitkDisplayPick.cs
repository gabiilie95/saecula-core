using System;

namespace Ancient.Rts
{
    // Which display Unity's relative-mouse answer (x, y, display) names, with no engine in it (UitkDisplaySync asks; the pure-logic area `uitkdisplay` checks).
    public static class UitkDisplayPick
    {
        // The display index in the answer, or the current one when the answer is empty ("not on any display": all zero) or names a display that does not exist.
        public static int Pick(float x, float y, float z, int displayCount, int current)
        {
            if (x == 0f && y == 0f && z == 0f) return current;
            if (float.IsNaN(z)) return current;
            int d = (int)Math.Round(z);
            return d >= 0 && d < displayCount ? d : current;
        }
    }
}
