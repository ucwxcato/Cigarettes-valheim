namespace CigarettesWithBuffs.Logic
{
    internal static class Resistance
    {
        // Returns how much to scale a hit before the game applies its own resistance (gameFactor: 0.5 = resistant,
        // 1 = normal, 1.5 = weak). As with vanilla resistances, the stronger of the two counts and they don't stack.
        internal static float ScaleBeforeGame(float percent, float gameFactor)
        {
            // Written this way so NaN means no resistance.
            float keep = percent > 0f ? 1f - (percent < 100f ? percent : 100f) / 100f : 1f;
            if (gameFactor <= 0f) return 1f;
            if (gameFactor >= 1f) return keep;
            return keep < gameFactor ? keep / gameFactor : 1f;
        }
    }
}
