using System.Globalization;
using CigarettesWithBuffs.Logic;

namespace CigarettesWithBuffs
{
    // Counts the cigs lit since the last rest. The game saves m_customData with the character, so the count survives
    // a relog and death. Only the local player is counted, and each player can turn cravings off for themselves.
    internal static class CravingTracker
    {
        private const string Key = "CigarettesWithBuffs.Smokes";

        internal static void OnLit(Player player)
        {
            if (player == null || player != Player.m_localPlayer || !ModConfig.CravingsEnabled.Value) return;

            int afterCigs = ModConfig.CravingAfterCigs.Value;
            int before = Read(player);
            int after = Craving.AfterLit(before, afterCigs);
            Write(player, after);

            bool was = Craving.Active(before, afterCigs);
            bool now = Craving.Active(after, afterCigs);
            if (was != now) player.Message(MessageHud.MessageType.TopLeft, now ? "$cigarettes_craving" : "$cigarettes_satisfied");
        }

        // Also runs with cravings turned off, so an old count doesn't come back when they are turned on again.
        internal static void OnRested(Player player)
        {
            if (player != null && player == Player.m_localPlayer) Write(player, Craving.AfterRest());
        }

        internal static float StaminaMultiplier(Player player)
        {
            if (!ModConfig.CravingsEnabled.Value) return 1f;
            return Craving.StaminaRegenMultiplier(Read(player), ModConfig.CravingAfterCigs.Value, ModConfig.CravingStaminaPercent.Value);
        }

        private static int Read(Player player)
        {
            return player.m_customData.TryGetValue(Key, out string text) &&
                   int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int smokes) && smokes > 0 ? smokes : 0;
        }

        private static void Write(Player player, int smokes)
        {
            if (smokes > 0) player.m_customData[Key] = smokes.ToString(CultureInfo.InvariantCulture);
            else player.m_customData.Remove(Key);
        }
    }
}
