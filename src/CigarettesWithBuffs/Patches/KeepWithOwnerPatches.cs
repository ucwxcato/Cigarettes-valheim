using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace CigarettesWithBuffs.Patches
{
    // A game without this mod can't read cigs. If its player changes a chest or tombstone that holds one, the
    // game saves it back without the cig. So cigs never go into containers, and stay with the player on death.
    internal static class Containers
    {
        private static readonly ConditionalWeakTable<Inventory, object> Known = new ConditionalWeakTable<Inventory, object>();
        private static readonly object Marker = new object();

        internal static void Add(Inventory inventory)
        {
            if (inventory != null && !Known.TryGetValue(inventory, out _)) Known.Add(inventory, Marker);
        }

        internal static bool Refuses(Inventory inventory, ItemDrop.ItemData item)
        {
            return inventory != null && CigaretteDefinition.Find(item) != null && Known.TryGetValue(inventory, out _);
        }

        internal static void Explain()
        {
            Player.m_localPlayer?.Message(MessageHud.MessageType.Center, "$cigarettes_nocontainer");
        }
    }

    [HarmonyPatch(typeof(Container), "Awake")]
    internal static class ContainerAwakePatch
    {
        private static void Postfix(Container __instance) => Containers.Add(__instance.GetInventory());
    }

    // Dragging. A herb dropped on a pipe fills it. This also covers dragging a chest item onto a cig, which would swap the two.
    [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.DropItem))]
    internal static class DropOnGridPatch
    {
        private static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, int amount, Vector2i pos, ref bool __result)
        {
            Inventory target = __instance.GetInventory();
            if (Pipes.TryFill(target.GetItemAt(pos.x, pos.y), fromInventory, item, amount, out __result)) return false;
            if (target == fromInventory) return true;
            if (!Containers.Refuses(target, item) && !Containers.Refuses(fromInventory, target.GetItemAt(pos.x, pos.y))) return true;
            Containers.Explain();
            __result = false;
            return false;
        }
    }

    // Quick move, stack all, and most other mods.
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), typeof(ItemDrop.ItemData))]
    internal static class AddItemPatch
    {
        private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (!Containers.Refuses(__instance, item)) return true;
            Containers.Explain();
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), typeof(ItemDrop.ItemData), typeof(Vector2i))]
    internal static class AddItemAtPatch
    {
        private static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (!Containers.Refuses(__instance, item)) return true;
            Containers.Explain();
            __result = false;
            return false;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveInventoryToGrave))]
    internal static class KeepOnDeathPatch
    {
        private static void Prefix(Inventory original, out List<ItemDrop.ItemData> __state)
        {
            List<ItemDrop.ItemData> items = original.GetAllItems();
            __state = items.FindAll(item => CigaretteDefinition.Find(item) != null);
            foreach (ItemDrop.ItemData cig in __state) items.Remove(cig);
        }

        // A finalizer also runs if another mod's patch throws, so the cigs are never lost.
        private static void Finalizer(Inventory original, List<ItemDrop.ItemData> __state)
        {
            if (__state == null || __state.Count == 0) return;
            original.GetAllItems().AddRange(__state);
            AccessTools.Method(typeof(Inventory), "UpdateTotalWeight").Invoke(original, null);
        }
    }
}
