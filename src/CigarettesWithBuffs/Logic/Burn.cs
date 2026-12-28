namespace CigarettesWithBuffs.Logic
{
    // Durability is a percentage, so changing the burn time never changes how much of a cig is left.
    internal static class Burn
    {
        internal const float FullDurability = 100f;
        internal const float MinSeconds = 10f;

        internal static float DrainPerSecond(float burnSeconds)
        {
            // Written this way so NaN also falls back to the minimum.
            return FullDurability / (burnSeconds > MinSeconds ? burnSeconds : MinSeconds);
        }

        internal static float After(float durability, float burnSeconds, float seconds, float worldRate)
        {
            float left = durability - DrainPerSecond(burnSeconds) * seconds * worldRate;
            return left > 0f ? left : 0f;
        }
    }
}
