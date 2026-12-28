using CigarettesWithBuffs.Logic;
using HarmonyLib;

namespace CigarettesWithBuffs.Patches
{
    // Burns a worn cig at the server's rate, and replaces the "broke" message when it is finished.
    [HarmonyPatch(typeof(Humanoid), "DrainEquipedItemDurability")]
    internal static class BurnPatch
    {
        private static bool Prefix(Humanoid __instance, ItemDrop.ItemData item, float dt)
        {
            CigaretteDefinition cig = CigaretteDefinition.Find(item);
            if (cig == null) return true;

            item.m_durability = Burn.After(item.m_durability, cig.BurnSeconds.Value, dt, Game.m_durabilityRate);
            if (item.m_durability > 0f) return false;

            if (cig.IsPipe)
            {
                Pipes.GoOut(__instance, item);
                return false;
            }

            __instance.Message(MessageHud.MessageType.TopLeft,
                Localization.instance.Localize("$cigarettes_finished", item.m_shared.m_name), 0, item.GetIcon());
            __instance.UnequipItem(item, false);
            __instance.GetInventory().RemoveItem(item);
            return false;
        }
    }
}
