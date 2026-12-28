using System;
using BepInEx.Configuration;
using UnityEngine;

namespace CigarettesWithBuffs
{
    internal static class ModConfig
    {
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<float> SmokeAmount;
        internal static ConfigEntry<float> HazeAmount;
        internal static ConfigEntry<Vector3> MouthOffset;
        internal static ConfigEntry<Vector3> MouthRotation;

        internal static event Action VisualsChanged;
        internal static event Action GameplayChanged;

        internal static void Bind(ConfigFile config)
        {
            Enabled = config.Bind("General", "Enabled", true, "Turns the mod on or off. Restart after changing it.");

            foreach (CigaretteDefinition cig in CigaretteDefinition.All)
            {
                cig.Recipe = config.Bind(cig.DisplayName, "Recipe", cig.DefaultRecipe,
                    Synced("Ingredients, written as ItemName:Amount and separated by commas."));
                cig.BurnSeconds = config.Bind(cig.DisplayName, "BurnSeconds", cig.DefaultBurnSeconds,
                    Synced("How long one cig burns while worn, in seconds.", new AcceptableValueRange<float>(10f, 7200f)));
                if (cig.DefaultStaminaRegenPercent > 0f)
                {
                    cig.StaminaRegenPercent = Percent(config, cig, "StaminaRegenPercent", cig.DefaultStaminaRegenPercent, 500f,
                        "Extra stamina regeneration while smoking, in percent. 25 means +25%.");
                }
                if (cig.DefaultEitrRegenPercent > 0f)
                {
                    cig.EitrRegenPercent = Percent(config, cig, "EitrRegenPercent", cig.DefaultEitrRegenPercent, 500f,
                        "Extra eitr regeneration while smoking, in percent. 50 means +50%.");
                }
                if (cig.DefaultResistancePercent > 0f)
                {
                    cig.ResistancePercent = Percent(config, cig, cig.Resists + "ResistancePercent", cig.DefaultResistancePercent, 100f,
                        "How much less " + cig.Resists.ToString().ToLowerInvariant() + " damage you take while smoking, in percent. 100 means none at all." +
                        (cig.Resists == HitData.DamageType.Frost ? " The cig keeps off Cold and Freezing at any value." : "") +
                        " Doesn't stack with other resistances: the strongest one counts.");
                }
                cig.Recipe.SettingChanged += OnGameplayChanged;
                cig.BurnSeconds.SettingChanged += OnGameplayChanged;
            }

            var amount = new AcceptableValueRange<float>(0f, 2f);
            SmokeAmount = config.Bind("Visuals", "SmokeAmount", 1f,
                new ConfigDescription("Strength of the smoke trail and exhaled puffs. 0 turns them off. Only affects your own screen.", amount));
            HazeAmount = config.Bind("Visuals", "HazeAmount", 1f,
                new ConfigDescription("Strength of the faint haze around smokers. 0 turns it off. Only affects your own screen.", amount));
            MouthOffset = config.Bind("Visuals", "MouthOffset", new Vector3(0.016f, 0.046f, 0.147f),
                "Position of the filter in meters from the head bone: right, up, forward. Only affects your own screen.");
            MouthRotation = config.Bind("Visuals", "MouthRotation", new Vector3(6f, 14f, 0f),
                "Angle of the cig in degrees: down, right, roll. Only affects your own screen.");
            SmokeAmount.SettingChanged += OnVisualsChanged;
            HazeAmount.SettingChanged += OnVisualsChanged;
            MouthOffset.SettingChanged += OnVisualsChanged;
            MouthRotation.SettingChanged += OnVisualsChanged;
        }

        private static ConfigEntry<float> Percent(ConfigFile config, CigaretteDefinition cig, string key, float value, float max, string text)
        {
            ConfigEntry<float> entry = config.Bind(cig.DisplayName, key, value, Synced(text, new AcceptableValueRange<float>(0f, max)));
            entry.SettingChanged += OnGameplayChanged;
            return entry;
        }

        // Jotunn sends admin-only settings from the server to players who have the mod.
        private static ConfigDescription Synced(string text, AcceptableValueBase range = null)
        {
            return new ConfigDescription(text, range, new ConfigurationManagerAttributes { IsAdminOnly = true });
        }

        private static void OnVisualsChanged(object sender, EventArgs args) => VisualsChanged?.Invoke();

        private static void OnGameplayChanged(object sender, EventArgs args) => GameplayChanged?.Invoke();
    }
}
