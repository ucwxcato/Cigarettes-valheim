using System;
using BepInEx.Configuration;
using UnityEngine;

namespace CigarettesWithBuffs
{
    internal static class ModConfig
    {
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> CravingsEnabled;
        internal static ConfigEntry<int> CravingAfterCigs;
        internal static ConfigEntry<float> CravingStaminaPercent;
        internal static ConfigEntry<float> SmokeAmount;
        internal static ConfigEntry<float> HazeAmount;
        internal static ConfigEntry<Vector3> MouthOffset;
        internal static ConfigEntry<Vector3> MouthRotation;

        internal static event Action VisualsChanged;
        internal static event Action GameplayChanged;

        internal static void Bind(ConfigFile config)
        {
            Enabled = config.Bind("General", "Enabled", true, "Turns the mod on or off. Restart after changing it.");

            // Cravings only touch your own stamina, so each player sets them for themselves.
            CravingsEnabled = config.Bind("Cravings", "Enabled", true,
                "After smoking a lot without sleeping, stamina comes back a little slower until you smoke again or sleep. Set to false to turn this off.");
            CravingAfterCigs = config.Bind("Cravings", "AfterCigs", 4,
                new ConfigDescription("How many cigs you can light before a craving starts. Sleeping resets the count.",
                    new AcceptableValueRange<int>(Logic.Craving.MinAfterCigs, Logic.Craving.MaxAfterCigs)));
            CravingStaminaPercent = config.Bind("Cravings", "StaminaPercent", 15f,
                new ConfigDescription("How much slower stamina comes back during a craving, in percent.",
                    new AcceptableValueRange<float>(0f, Logic.Craving.MaxPercent)));

            foreach (CigaretteDefinition cig in CigaretteDefinition.All)
            {
                if (cig.IsCrafted)
                {
                    cig.Recipe = config.Bind(cig.DisplayName, "Recipe", cig.DefaultRecipe,
                        Synced("Ingredients, written as ItemName:Amount and separated by commas."));
                    cig.Recipe.SettingChanged += OnGameplayChanged;
                }
                if (!cig.Burns) continue;
                if (cig.IsPipe)
                {
                    cig.Herb = config.Bind(cig.DisplayName, "Herb", cig.DefaultHerb,
                        Synced("The item that fills the bowl and how many it takes, written as ItemName:Amount."));
                    cig.Herb.SettingChanged += OnGameplayChanged;
                }
                cig.BurnSeconds = config.Bind(cig.DisplayName, "BurnSeconds", cig.DefaultBurnSeconds,
                    Synced("How long one cig burns while worn, in seconds.", new AcceptableValueRange<float>(10f, 7200f)));
                if (cig.DefaultStaminaRegenPercent > 0f)
                {
                    cig.StaminaRegenPercent = Amount(config, cig, "StaminaRegenPercent", cig.DefaultStaminaRegenPercent, 500f,
                        "Extra stamina regeneration while smoking, in percent. 25 means +25%.");
                }
                if (cig.DefaultEitrRegenPercent > 0f)
                {
                    cig.EitrRegenPercent = Amount(config, cig, "EitrRegenPercent", cig.DefaultEitrRegenPercent, 500f,
                        "Extra eitr regeneration while smoking, in percent. 50 means +50%.");
                }
                if (cig.DefaultResistancePercent > 0f)
                {
                    cig.ResistancePercent = Amount(config, cig, cig.Resists + "ResistancePercent", cig.DefaultResistancePercent, 100f,
                        "How much less " + cig.Resists.ToString().ToLowerInvariant() + " damage you take while smoking, in percent. 100 means none at all." +
                        (cig.Resists == HitData.DamageType.Frost ? " The cig keeps off Cold and Freezing at any value." : "") +
                        " Doesn't stack with other resistances: the strongest one counts.");
                }
                if (cig.DefaultRunStaminaPercent > 0f)
                {
                    cig.RunStaminaPercent = Amount(config, cig, "RunStaminaPercent", cig.DefaultRunStaminaPercent, 100f,
                        "How much less stamina running costs while smoking, in percent.");
                }
                if (cig.DefaultSneakPercent > 0f)
                {
                    cig.SneakPercent = Amount(config, cig, "SneakPercent", cig.DefaultSneakPercent, 100f,
                        "How much less noise you make, and how much harder you are to see while sneaking, in percent.");
                }
                if (cig.DefaultCarryWeight > 0f)
                {
                    cig.CarryWeight = Amount(config, cig, "CarryWeight", cig.DefaultCarryWeight, 1000f,
                        "Extra carry weight while smoking.");
                }
                if (cig.DefaultSkillPercent > 0f)
                {
                    cig.SkillPercent = Amount(config, cig, "SkillPercent", cig.DefaultSkillPercent, 500f,
                        "How much faster skills go up while smoking, in percent.");
                }
                if (cig.DefaultHealthRegenPercent > 0f)
                {
                    cig.HealthRegenPercent = Amount(config, cig, "HealthRegenPercent", cig.DefaultHealthRegenPercent, 500f,
                        "Extra health regeneration while smoking, in percent. 40 means +40%.");
                }
                if (cig.DefaultSpeedPercent > 0f)
                {
                    cig.SpeedPercent = Amount(config, cig, "SpeedPercent", cig.DefaultSpeedPercent, 100f,
                        "How much faster you move while smoking, in percent.");
                }
                if (cig.DefaultFallDamagePercent > 0f)
                {
                    cig.FallDamagePercent = Amount(config, cig, "FallDamagePercent", cig.DefaultFallDamagePercent, 100f,
                        "How much less fall damage you take while smoking, in percent.");
                }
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

        private static ConfigEntry<float> Amount(ConfigFile config, CigaretteDefinition cig, string key, float value, float max, string text)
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
