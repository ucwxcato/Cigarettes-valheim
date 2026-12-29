using HarmonyLib;

namespace CigarettesWithBuffs.Patches
{
    // Counts a cig when the player equips it. The game also equips worn items when loading the character, and
    // passes triggerEquipEffects: false then, so those are not counted.
    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.EquipItem))]
    internal static class CravingLitPatch
    {
        private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, bool triggerEquipEffects, bool __result)
        {
            if (!__result || !triggerEquipEffects || CigaretteDefinition.Find(item) == null || !item.m_shared.m_useDurability) return;
            CravingTracker.OnLit(__instance as Player);
        }
    }

    // Waking up clears cravings. Only a real wake-up counts, not the call that happens when nothing changed.
    [HarmonyPatch(typeof(Player), nameof(Player.SetSleeping))]
    internal static class CravingRestPatch
    {
        private static void Prefix(Player __instance, out bool __state)
        {
            __state = __instance.IsSleeping();
        }

        private static void Postfix(Player __instance, bool sleep, bool __state)
        {
            if (__state && !sleep) CravingTracker.OnRested(__instance);
        }
    }

    // Stamina regeneration for the local player only. The penalty is on top of every other effect.
    [HarmonyPatch(typeof(SEMan), nameof(SEMan.ModifyStaminaRegen))]
    internal static class CravingStaminaPatch
    {
        private static void Postfix(SEMan __instance, ref float staminaMultiplier)
        {
            Player player = Player.m_localPlayer;
            if (player == null || player.GetSEMan() != __instance) return;
            staminaMultiplier *= CravingTracker.StaminaMultiplier(player);
        }
    }
}
