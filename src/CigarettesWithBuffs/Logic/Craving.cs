namespace CigarettesWithBuffs.Logic
{
    // Cravings: after enough cigs in a row with no sleep, stamina comes back a little slower. Lighting another
    // cig clears it, and so does waking up. "Smokes" counts the cigs lit since the last rest.
    internal static class Craving
    {
        internal const int MinAfterCigs = 1;
        internal const int MaxAfterCigs = 50;
        internal const float MaxPercent = 100f;

        internal static bool Active(int smokes, int afterCigs)
        {
            return afterCigs > 0 && smokes >= afterCigs;
        }

        // Lighting a cig while craving clears it, so the count starts again. Otherwise the count goes up by one.
        internal static int AfterLit(int smokes, int afterCigs)
        {
            return Active(smokes, afterCigs) ? 0 : smokes + 1;
        }

        internal static int AfterRest()
        {
            return 0;
        }

        // Written this way so NaN means no penalty.
        internal static float StaminaRegenMultiplier(int smokes, int afterCigs, float percent)
        {
            if (!Active(smokes, afterCigs)) return 1f;
            float penalty = percent > 0f ? (percent < MaxPercent ? percent : MaxPercent) : 0f;
            return 1f - penalty / MaxPercent;
        }
    }
}
