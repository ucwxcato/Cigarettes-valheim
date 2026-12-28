using System;
using System.Collections.Generic;
using CigarettesWithBuffs.Logic;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace CigarettesWithBuffs
{
    // Registers the items, recipes and status effects, and keeps them in step with the settings.
    internal static class CigaretteItems
    {
        private const string BaseItem = "Resin";

        private sealed class Registered
        {
            internal CigaretteDefinition Definition;
            internal SE_Stats Effect;
            internal CustomRecipe Recipe;
        }

        private static readonly List<Registered> Items = new List<Registered>();

        internal static void Register()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Register;
            foreach (CigaretteDefinition cig in CigaretteDefinition.All)
            {
                try
                {
                    Items.Add(Register(cig));
                    Plugin.Log.LogInfo("Registered " + cig.DisplayName + ".");
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError("Could not register " + cig.DisplayName + ": " + e);
                }
            }
            ModConfig.GameplayChanged += ApplySettings;
        }

        internal static void Unregister()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Register;
            ModConfig.GameplayChanged -= ApplySettings;
        }

        private static Registered Register(CigaretteDefinition cig)
        {
            bool headless = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;

            CustomLocalization localization = LocalizationManager.Instance.GetLocalization();
            localization.AddTranslation("English", cig.NameToken, cig.DisplayName);
            localization.AddTranslation("English", cig.DescriptionToken, cig.Description + "\n<i>" + cig.HealthWarning + "</i>");

            GameObject prefab = PrefabManager.Instance.CreateClonedPrefab(cig.PrefabName, BaseItem);
            if (prefab == null) throw new InvalidOperationException("Base item " + BaseItem + " was not found.");
            CigaretteModel.Build(prefab, cig, headless);

            Sprite icon = headless ? null : LoadIcon(cig.Icon);
            SE_Stats effect = CreateEffect(cig, icon);
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(effect, false));
            SetUpItem(prefab.GetComponent<ItemDrop>().m_itemData, cig, effect, icon);
            if (!ItemManager.Instance.AddItem(new CustomItem(prefab, false)))
            {
                throw new InvalidOperationException("Jotunn rejected the item.");
            }

            var recipeConfig = new RecipeConfig
            {
                Name = "Recipe_" + cig.PrefabName,
                Item = cig.PrefabName,
                Amount = 1,
                CraftingStation = cig.Station,
                MinStationLevel = cig.StationLevel
            };
            foreach (KeyValuePair<string, int> ingredient in Ingredients(cig))
            {
                recipeConfig.AddRequirement(ingredient.Key, ingredient.Value);
            }
            var recipe = new CustomRecipe(recipeConfig);
            if (!ItemManager.Instance.AddRecipe(recipe)) throw new InvalidOperationException("Jotunn rejected the recipe.");

            return new Registered { Definition = cig, Effect = effect, Recipe = recipe };
        }

        private static void SetUpItem(ItemDrop.ItemData item, CigaretteDefinition cig, StatusEffect effect, Sprite icon)
        {
            ItemDrop.ItemData.SharedData shared = item.m_shared;
            shared.m_name = cig.NameToken;
            shared.m_description = cig.DescriptionToken;
            shared.m_itemType = ItemDrop.ItemData.ItemType.Trinket;
            if (icon != null) shared.m_icons = new[] { icon };
            shared.m_maxStackSize = 1;
            shared.m_maxQuality = 1;
            shared.m_weight = 0.1f;
            shared.m_value = 0;
            shared.m_teleportable = true;
            shared.m_equipDuration = 0.5f;
            shared.m_equipStatusEffect = effect;
            shared.m_maxAdrenaline = 0f;
            shared.m_fullAdrenalineSE = null;
            shared.m_useDurability = true;
            shared.m_maxDurability = Burn.FullDurability;
            shared.m_durabilityPerLevel = 0f;
            shared.m_canBeReparied = false;
            shared.m_destroyBroken = true;
            // The rate comes from the live setting. See BurnPatch.
            shared.m_durabilityDrain = Burn.DrainPerSecond(cig.BurnSeconds.Value);
            item.m_durability = Burn.FullDurability;
            item.m_stack = 1;
        }

        private static SE_Stats CreateEffect(CigaretteDefinition cig, Sprite icon)
        {
            var effect = ScriptableObject.CreateInstance<SE_Stats>();
            effect.name = cig.EffectName;
            effect.m_name = cig.NameToken;
            effect.m_icon = icon;
            SetBonuses(effect, cig);
            if (cig.Resists != 0)
            {
                // Frost resistance also prevents Cold and Freezing. See Player.UpdateEnvStatusEffects.
                effect.m_mods.Add(new HitData.DamageModPair { m_type = cig.Resists, m_modifier = HitData.DamageModifier.Resistant });
            }
            return effect;
        }

        private static void SetBonuses(SE_Stats effect, CigaretteDefinition cig)
        {
            effect.m_staminaRegenMultiplier = 1f + (cig.StaminaRegenBonus?.Value ?? 0f);
            effect.m_eitrRegenMultiplier = 1f + (cig.EitrRegenBonus?.Value ?? 0f);
        }

        private static Sprite LoadIcon(string name)
        {
            try
            {
                Texture2D texture = CigaretteModel.LoadTexture(name);
                return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Could not load the icon: " + e.Message);
                return null;
            }
        }

        private static List<KeyValuePair<string, int>> Ingredients(CigaretteDefinition cig)
        {
            if (RecipeText.TryParse(cig.Recipe.Value, out List<KeyValuePair<string, int>> ingredients) && AllExist(ingredients))
            {
                return ingredients;
            }
            Plugin.Log.LogWarning("The recipe for " + cig.DisplayName + " is not valid: \"" + cig.Recipe.Value +
                                  "\". Using " + cig.DefaultRecipe + ".");
            RecipeText.TryParse(cig.DefaultRecipe, out ingredients);
            return ingredients;
        }

        private static bool AllExist(List<KeyValuePair<string, int>> ingredients)
        {
            foreach (KeyValuePair<string, int> ingredient in ingredients)
            {
                GameObject prefab = PrefabManager.Instance.GetPrefab(ingredient.Key);
                if (prefab == null || prefab.GetComponent<ItemDrop>() == null) return false;
            }
            return true;
        }

        // Runs when a setting changes, including when the server's settings arrive.
        // A cig that is already lit gets a new regen bonus the next time it is equipped.
        private static void ApplySettings()
        {
            foreach (Registered item in Items)
            {
                SetBonuses(item.Effect, item.Definition);

                var requirements = new List<Piece.Requirement>();
                foreach (KeyValuePair<string, int> ingredient in Ingredients(item.Definition))
                {
                    requirements.Add(new Piece.Requirement
                    {
                        m_resItem = PrefabManager.Instance.GetPrefab(ingredient.Key).GetComponent<ItemDrop>(),
                        m_amount = ingredient.Value
                    });
                }
                item.Recipe.Recipe.m_resources = requirements.ToArray();
            }
        }
    }
}
