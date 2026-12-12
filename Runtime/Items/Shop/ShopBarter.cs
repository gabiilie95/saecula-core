namespace Ancient.Items
{
    // The arithmetic of the Diplomat's Barter at a merchant's stall (Rts/HeroClass.Diplomat.cs, Rts/Shops.cs `Total`): the board's price less a share, in whole coins (halves go up), never less than one coin. Plain C#, no engine.
    public static class ShopBarter
    {
        public static int Total(int price, int count, float cut)
        {
            if (cut <= 0f) return price * count;
            if (cut > 1f) cut = 1f;
            // (the share is taken in whole ten-thousandths and the sum done in whole numbers, so that a half is exactly a half: 1f - cut left 9 x 10 at 35% off at 58.4999 in a float, and the coin went down)
            long keep = 10000L - (long)System.Math.Round(cut * 10000.0, System.MidpointRounding.AwayFromZero);
            return (int)System.Math.Max(1L, ((long)price * count * keep + 5000L) / 10000L);
        }
    }
}
