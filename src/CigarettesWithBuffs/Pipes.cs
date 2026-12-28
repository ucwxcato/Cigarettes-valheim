using System.Collections.Generic;
using System.Reflection;
using CigarettesWithBuffs.Logic;
using HarmonyLib;
using UnityEngine;

namespace CigarettesWithBuffs
{
    // The empty pipe and each filling are separate items, so saving, tooltips and the smoke that other players see
    // all work the normal way. Filling and going out turn the same inventory item into another one.
    internal static class Pipes
    {
        private static readonly MethodInfo SetupEquipment = AccessTools.Method(typeof(Humanoid), "SetupEquipment");

        // Returns true if this was a herb on a pipe. done is false if the player should keep holding the herb.
        internal static bool TryFill(ItemDrop.ItemData pipe, Inventory from, ItemDrop.ItemData herb, int amount, out bool done)
        {
            done = false;
            CigaretteDefinition current = CigaretteDefinition.Find(pipe);
            if (current == null || !current.IsPipe || herb == null || herb.m_dropPrefab == null) return false;
            CigaretteDefinition filling = FindFilling(herb.m_dropPrefab.name, out int needed);
            if (filling == null) return false;

            string herbName = herb.m_shared.m_name;
            if (current == filling && pipe.m_durability >= Burn.FullDurability)
            {
                Tell("$cigarettes_full");
                return true;
            }
            if (amount < needed || herb.m_stack < needed)
            {
                Tell(Localization.instance.Localize("$cigarettes_needmore", needed.ToString(), herbName));
                return true;
            }
            // Take the herbs first, so a failure can't give a free filling.
            if (!CanTurnInto(filling) || !from.RemoveItem(herb, needed)) return true;
            pipe.m_cheated |= herb.m_cheated;
            TurnInto(pipe, filling);
            Tell(Localization.instance.Localize("$cigarettes_filled", herbName));
            done = true;
            return true;
        }

        internal static void GoOut(Humanoid smoker, ItemDrop.ItemData pipe)
        {
            smoker.Message(MessageHud.MessageType.TopLeft,
                Localization.instance.Localize("$cigarettes_wentout", pipe.m_shared.m_name), 0, pipe.GetIcon());
            if (!CanTurnInto(CigaretteDefinition.EmptyPipe))
            {
                smoker.UnequipItem(pipe, false);
                return;
            }
            // The pipe stays in the mouth. This ends the buff and swaps the lit model for the unlit one.
            TurnInto(pipe, CigaretteDefinition.EmptyPipe);
            SetupEquipment.Invoke(smoker, null);
        }

        private static bool CanTurnInto(CigaretteDefinition definition)
        {
            return ObjectDB.instance.GetItemPrefab(definition.PrefabName) != null;
        }

        private static void TurnInto(ItemDrop.ItemData pipe, CigaretteDefinition definition)
        {
            GameObject prefab = ObjectDB.instance.GetItemPrefab(definition.PrefabName);
            pipe.m_dropPrefab = prefab;
            pipe.m_shared = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
            pipe.m_durability = Burn.FullDurability;
        }

        private static CigaretteDefinition FindFilling(string herb, out int needed)
        {
            foreach (CigaretteDefinition definition in CigaretteDefinition.All)
            {
                if (definition.Herb == null) continue;
                // A bad setting falls back to the default herb.
                if (!RecipeText.TryParseOne(definition.Herb.Value, out KeyValuePair<string, int> wanted))
                {
                    RecipeText.TryParseOne(definition.DefaultHerb, out wanted);
                }
                if (wanted.Key != herb) continue;
                needed = wanted.Value;
                return definition;
            }
            needed = 0;
            return null;
        }

        private static void Tell(string message)
        {
            Player.m_localPlayer?.Message(MessageHud.MessageType.Center, message);
        }
    }
}
