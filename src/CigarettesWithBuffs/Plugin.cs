using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;

namespace CigarettesWithBuffs
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    // Players without the mod can still join. A server without it could delete dropped cigs, so it is required there.
    [NetworkCompatibility(CompatibilityLevel.ServerMustHaveMod, VersionStrictness.Minor)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "catos.cigaretteswithbuffs";
        public const string PluginName = "Cigarettes With Buffs";
        public const string PluginVersion = "0.2.0";

        internal static ManualLogSource Log { get; private set; }

        private readonly Harmony _harmony = new Harmony(PluginGuid);

        private void Awake()
        {
            Log = Logger;
            ModConfig.Bind(Config);
            if (!ModConfig.Enabled.Value)
            {
                Log.LogInfo(PluginName + " is disabled in the config.");
                return;
            }

            CustomTranslations();
            PrefabManager.OnVanillaPrefabsAvailable += CigaretteItems.Register;
            _harmony.PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo(PluginName + " " + PluginVersion + " loaded.");
        }

        private static void CustomTranslations()
        {
            var localization = LocalizationManager.Instance.GetLocalization();
            localization.AddTranslation("English", "$cigarettes_finished", "You finished your $1");
            localization.AddTranslation("English", "$cigarettes_poisondamage", "Poison damage");
            localization.AddTranslation("English", "$cigarettes_frostdamage", "Frost damage");
            localization.AddTranslation("English", "$cigarettes_firedamage", "Fire damage");
            localization.AddTranslation("English", "$cigarettes_wind", "The wind stays behind the ship you are on");
            localization.AddTranslation("English", "$cigarettes_warm", "Keeps off the cold");
            localization.AddTranslation("English", "$cigarettes_nocontainer", "Your smokes stay in your pocket. They would get stale in there.");
            localization.AddTranslation("English", "$cigarettes_wentout", "Your $1 went out");
            localization.AddTranslation("English", "$cigarettes_filled", "You filled your pipe with $1");
            localization.AddTranslation("English", "$cigarettes_needmore", "The bowl needs $1 x $2");
            localization.AddTranslation("English", "$cigarettes_full", "The bowl is already full");
            localization.AddTranslation("English", "$cigarettes_skills", "Skill gain");
            localization.AddTranslation("English", "$cigarettes_craving", "You're craving a smoke. Your stamina comes back slower.");
            localization.AddTranslation("English", "$cigarettes_satisfied", "That hit the spot. The craving is gone.");
        }

        private void OnDestroy()
        {
            CigaretteItems.Unregister();
            _harmony.UnpatchSelf();
        }
    }
}
